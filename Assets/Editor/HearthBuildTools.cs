using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds the Windows game package from the scenes enabled in Build Settings.
/// - Release: Builds/HEARTH_Windows/HEARTH.exe, data compressed with LZ4HC. Run In Background is forced off for the
///   build (the game pauses when it loses focus) and restored afterwards, so editor Play tests may keep it on.
/// - Development: Builds/HEARTH_Windows_Dev/HEARTH.exe, a development build that includes HearthSmokeRunner. It is built
///   under the product name "HEARTH Dev", so its saved settings and tutorial flag (PlayerPrefs) and its log folder stay
///   apart from the release game's.
/// Each build writes Builds/&lt;folder&gt;.build.txt (result, size, time, errors) and moves Burst's
/// *_BurstDebugInformation_DoNotShip folder out of the game folder. Product name and Run In Background are restored
/// after every build, so the project settings are unchanged.
/// </summary>
public static class HearthBuildTools
{
    private const string MenuRoot = "Tools/Hearth/Build/";
    private const string ReleaseMenu = MenuRoot + "Build Windows Release";
    private const string DevelopmentMenu = MenuRoot + "Build Windows Development (Smoke Test)";
    public const string ReleaseFolder = "Builds/HEARTH_Windows";
    public const string DevelopmentFolder = "Builds/HEARTH_Windows_Dev";
    public const string ExecutableName = "HEARTH.exe";
    private const string DevelopmentProductSuffix = " Dev";

    [MenuItem(ReleaseMenu)]
    private static void BuildReleaseMenu()
    {
        BuildFromMenu(false);
    }

    [MenuItem(DevelopmentMenu)]
    private static void BuildDevelopmentMenu()
    {
        BuildFromMenu(true);
    }

    [MenuItem(ReleaseMenu, true)]
    [MenuItem(DevelopmentMenu, true)]
    private static bool CanBuild()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode && !BuildPipeline.isBuildingPlayer;
    }

    /// <summary>
    /// For scripts and the MCP snippet runner: starts the build on the next editor update so the caller returns first.
    /// No save dialog is shown; unsaved scene changes are not in the build and the report lists those scenes.
    /// </summary>
    public static void ScheduleBuild(bool development)
    {
        EditorApplication.delayCall += () => Build(development);
    }

    public static string ReportPath(bool development)
    {
        return (development ? DevelopmentFolder : ReleaseFolder) + ".build.txt";
    }

    private static void BuildFromMenu(bool development)
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        BuildReport report = Build(development);
        if (report != null && report.summary.result == BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(report.summary.outputPath);
        }
    }

    public static BuildReport Build(bool development)
    {
        string folder = development ? DevelopmentFolder : ReleaseFolder;
        string reportPath = ReportPath(development);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(reportPath)));
        if (File.Exists(reportPath))
        {
            File.Delete(reportPath);
        }

        if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
        {
            return Fail(reportPath, "Not started: the editor is in Play mode or already building.");
        }

        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
            {
                scenes.Add(scene.path);
            }
        }

        if (scenes.Count == 0)
        {
            return Fail(reportPath, "Not started: no scene is enabled in Build Settings.");
        }

        List<string> unsaved = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded && scene.isDirty)
            {
                unsaved.Add(scene.path);
            }
        }

        string productName = PlayerSettings.productName;
        bool runInBackground = PlayerSettings.runInBackground;
        BuildReport report;
        try
        {
            if (development)
            {
                PlayerSettings.productName = productName + DevelopmentProductSuffix;
            }
            else
            {
                PlayerSettings.runInBackground = false;
            }

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = Path.Combine(folder, ExecutableName),
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                // Release data is LZ4HC-compressed (smaller package, fast to load); development builds skip it.
                options = development ? BuildOptions.Development : BuildOptions.CompressWithLz4HC
            };
            report = BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            PlayerSettings.productName = productName;
            PlayerSettings.runInBackground = runInBackground;
        }

        string movedDebugFolder = report.summary.result == BuildResult.Succeeded ? MoveDoNotShipFolders(folder) : null;
        WriteReport(reportPath, report, development, scenes, unsaved, movedDebugFolder);
        return report;
    }

    // Burst writes "<product>_BurstDebugInformation_DoNotShip" next to the executable. It must not be shipped, so it is
    // moved beside the build folder (Builds/<folder>_BurstDebugInformation_DoNotShip, replacing the previous one).
    private static string MoveDoNotShipFolders(string folder)
    {
        string moved = null;
        foreach (string directory in Directory.GetDirectories(folder, "*_DoNotShip"))
        {
            string target = folder + "_" + Path.GetFileName(directory).Replace(' ', '_');
            if (Directory.Exists(target))
            {
                Directory.Delete(target, true);
            }

            Directory.Move(directory, target);
            moved = target;
        }

        return moved;
    }

    private static BuildReport Fail(string reportPath, string message)
    {
        File.WriteAllText(reportPath, "result=NotStarted\n" + message + "\n");
        Debug.LogError("[HEARTH Build] " + message);
        return null;
    }

    private static void WriteReport(
        string reportPath,
        BuildReport report,
        bool development,
        List<string> scenes,
        List<string> unsaved,
        string movedDebugFolder)
    {
        BuildSummary summary = report.summary;
        StringBuilder text = new StringBuilder();
        text.AppendLine("result=" + summary.result);
        text.AppendLine("kind=" + (development ? "Development" : "Release"));
        text.AppendLine("output=" + summary.outputPath);
        text.AppendLine("version=" + PlayerSettings.bundleVersion + " product=" + PlayerSettings.productName +
            (development ? DevelopmentProductSuffix : string.Empty) +
            " runInBackground=" + (development && PlayerSettings.runInBackground));
        text.AppendLine("scenes=" + string.Join(", ", scenes));
        text.AppendLine("folderSizeMB=" + FolderSizeMegabytes(Path.GetDirectoryName(summary.outputPath)).ToString("F1"));
        text.AppendLine("time=" + summary.totalTime.ToString(@"hh\:mm\:ss"));
        text.AppendLine("errors=" + summary.totalErrors + " warnings=" + summary.totalWarnings);
        if (!string.IsNullOrEmpty(movedDebugFolder))
        {
            text.AppendLine("burst debug information (not part of the game) moved to " + movedDebugFolder);
        }

        if (unsaved.Count > 0)
        {
            text.AppendLine("unsaved scene changes NOT in this build: " + string.Join(", ", unsaved));
        }

        int warnings = 0;
        foreach (BuildStep step in report.steps)
        {
            foreach (BuildStepMessage message in step.messages)
            {
                bool error = message.type == LogType.Error || message.type == LogType.Exception ||
                    message.type == LogType.Assert;
                if (!error && (message.type != LogType.Warning || ++warnings > 20))
                {
                    continue;
                }

                string content = message.content.Length > 400 ? message.content.Substring(0, 400) : message.content;
                text.AppendLine("[" + message.type + "] " + step.name + ": " + content.Replace("\n", " / "));
            }
        }

        File.WriteAllText(reportPath, text.ToString());
        string line = "[HEARTH Build] " + (development ? "Development" : "Release") + " build " + summary.result +
            ": " + summary.outputPath + " (" + summary.totalErrors + " errors). Report: " + reportPath;
        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log(line);
        }
        else
        {
            Debug.LogError(line);
        }
    }

    private static double FolderSizeMegabytes(string folder)
    {
        if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
        {
            return 0d;
        }

        long bytes = 0;
        foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
        {
            bytes += new FileInfo(file).Length;
        }

        return bytes / (1024d * 1024d);
    }
}
