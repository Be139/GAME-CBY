using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Validates the two production typography roles used by HEARTH V2: the theme UI font (Rajdhani-Medium SDF)
/// for interface text and the theme dialogue font (Chakra Petch) for spoken or written story lines.
/// Read-only: layout, text content, story references and active state are never changed.
/// </summary>
public static class HearthTypographyTools
{
    private const string MenuRoot = "Tools/Hearth/Validation/UI/";
    private const string ThemePath =
        "Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset";

    private static readonly string[] ProductionPrefabPaths =
    {
        "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/PhotoArchive/HearthPhotoArchiveWorldView_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F01_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F02_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F03_Alert_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F04_Home_V2.prefab",
        "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_Lobby_Assignment_V2.prefab",
        "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab"
    };

    [MenuItem(MenuRoot + "Validate Production Fonts")]
    public static void ValidateProductionFonts()
    {
        HearthUiThemeProfile theme = AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>(ThemePath);
        if (!HasBothFonts(theme))
        {
            Debug.LogError("[HEARTH Typography] Validation failed: the theme does not contain both font roles.");
            return;
        }

        List<string> errors = new List<string>();
        int checkedTexts = 0;
        foreach (string prefabPath in ProductionPrefabPaths)
        {
            if (!File.Exists(prefabPath))
            {
                errors.Add("Missing production prefab: " + prefabPath);
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                ValidateHierarchy(root, prefabPath, theme, errors, ref checkedTexts);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
        {
            Scene scene = SceneManager.GetSceneAt(sceneIndex);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                continue;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                ValidateHierarchy(root, "Scene: " + scene.name, theme, errors, ref checkedTexts);
            }
        }

        if (errors.Count == 0)
        {
            Debug.Log(
                "[HEARTH Typography] Validation passed. " + checkedTexts + " TMP text components use the expected " +
                theme.UiFontAsset.name + " / " + theme.DialogueFontAsset.name + " role.");
            return;
        }

        Debug.LogError(
            "[HEARTH Typography] Validation found " + errors.Count + " issue(s):\n- " +
            string.Join("\n- ", errors));
    }

    // The expected font follows the rules the game applies at runtime:
    // - a text bound in a HearthUiTypography gets the dialogue font for role Subtitle and the UI font for any
    //   other role (HearthUiTypography.Apply);
    // - otherwise the dialogue bodies of HearthDialogueSurface, HearthSubtitleViewBindings and
    //   MinLoopSubtitlePlayer, and the intro captions of HearthIntroCinematic, are story lines (dialogue font);
    // - every other text is interface text (UI font).
    private static void ValidateHierarchy(
        GameObject root,
        string sourceLabel,
        HearthUiThemeProfile theme,
        List<string> errors,
        ref int checkedTexts)
    {
        HashSet<TMP_Text> dialogueBodies = new HashSet<TMP_Text>();
        foreach (HearthDialogueSurface surface in root.GetComponentsInChildren<HearthDialogueSurface>(true))
        {
            AddText(dialogueBodies, surface.BodyText);
        }

        foreach (HearthSubtitleViewBindings bindings in root.GetComponentsInChildren<HearthSubtitleViewBindings>(true))
        {
            AddText(dialogueBodies, bindings.BodyText);
        }

        foreach (MinLoopSubtitlePlayer player in root.GetComponentsInChildren<MinLoopSubtitlePlayer>(true))
        {
            AddText(dialogueBodies, ReadTextField(player, "bodyText"));
        }

        foreach (HearthIntroCinematic intro in root.GetComponentsInChildren<HearthIntroCinematic>(true))
        {
            AddText(dialogueBodies, ReadTextField(intro, "captionText"));
        }

        Dictionary<TMP_Text, HearthUiTextRole> boundRoles = new Dictionary<TMP_Text, HearthUiTextRole>();
        foreach (HearthUiTypography typography in root.GetComponentsInChildren<HearthUiTypography>(true))
        {
            HearthUiTypography.TextBinding[] bindings = typography.Texts;
            for (int i = 0; bindings != null && i < bindings.Length; i++)
            {
                if (bindings[i].text != null)
                {
                    boundRoles[bindings[i].text] = bindings[i].role;
                }
            }
        }

        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            checkedTexts++;
            bool dialogue;
            HearthUiTextRole role;
            if (boundRoles.TryGetValue(text, out role))
            {
                dialogue = role == HearthUiTextRole.Subtitle;
                if (!dialogue && dialogueBodies.Contains(text))
                {
                    errors.Add(
                        sourceLabel + " / " + GetHierarchyPath(text.transform) + " is a dialogue body but is bound as " +
                        role + " in a HearthUiTypography, so the two would set different fonts at runtime.");
                    continue;
                }
            }
            else
            {
                dialogue = dialogueBodies.Contains(text);
            }

            TMP_FontAsset expected = dialogue ? theme.DialogueFontAsset : theme.UiFontAsset;
            if (text.font != expected)
            {
                errors.Add(
                    sourceLabel + " / " + GetHierarchyPath(text.transform) +
                    " expected " + expected.name + " but uses " +
                    (text.font != null ? text.font.name : "<null>"));
            }
        }
    }

    private static void AddText(HashSet<TMP_Text> set, TMP_Text text)
    {
        if (text != null)
        {
            set.Add(text);
        }
    }

    private static TMP_Text ReadTextField(UnityEngine.Object owner, string fieldName)
    {
        SerializedProperty property = new SerializedObject(owner).FindProperty(fieldName);
        return property != null ? property.objectReferenceValue as TMP_Text : null;
    }

    private static string GetHierarchyPath(Transform target)
    {
        if (target == null)
        {
            return "<missing>";
        }

        string path = target.name;
        Transform parent = target.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }

    private static bool HasBothFonts(HearthUiThemeProfile theme)
    {
        return theme != null &&
            theme.UiFontAsset != null &&
            theme.DialogueFontAsset != null;
    }
}
