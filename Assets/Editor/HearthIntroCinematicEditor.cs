using UnityEditor;
using UnityEngine;

/// <summary>Shot tools for the opening sequence: scrub the intro camera along the timeline, and set a shot's start or end from the Scene view.</summary>
[CustomEditor(typeof(HearthIntroCinematic))]
public sealed class HearthIntroCinematicEditor : Editor
{
    private float previewSeconds;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        var intro = (HearthIntroCinematic)target;
        if (Application.isPlaying || intro.IntroCamera == null || intro.Shots == null) return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Preview (edit mode)", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Shots " + intro.TotalSeconds.ToString("F1") + " s as authored, narration " + intro.NarrationSeconds.ToString("F1") + " s, played over " + (intro.TotalSeconds * intro.ShotTimeScale).ToString("F1") + " s. Scrubbing moves the intro camera only; select it to see its picture. Nothing is saved until you save the scene.", MessageType.None);
        EditorGUI.BeginChangeCheck();
        previewSeconds = EditorGUILayout.Slider("Time (s)", previewSeconds, 0f, Mathf.Max(0.1f, intro.TotalSeconds * intro.ShotTimeScale));
        if (EditorGUI.EndChangeCheck()) PoseCamera(intro, previewSeconds);

        float start = 0f;
        float scale = intro.ShotTimeScale;
        for (int i = 0; i < intro.Shots.Length; i++)
        {
            HearthIntroCinematic.Shot shot = intro.Shots[i];
            if (shot == null) continue;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField((i + 1) + ". " + shot.label + "  (" + (shot.seconds * scale).ToString("F1") + " s)", GUILayout.MinWidth(120f));
            if (GUILayout.Button("Start", GUILayout.Width(48f))) { previewSeconds = start; PoseCamera(intro, previewSeconds); }
            if (GUILayout.Button("End", GUILayout.Width(40f))) { previewSeconds = start + shot.seconds * scale; PoseCamera(intro, start + shot.seconds * scale - 0.001f); }
            using (new EditorGUI.DisabledScope(shot.from == null))
                if (GUILayout.Button("View → Start", GUILayout.Width(92f))) CopySceneView(shot.from);
            using (new EditorGUI.DisabledScope(shot.to == null))
                if (GUILayout.Button("View → End", GUILayout.Width(84f))) CopySceneView(shot.to);
            EditorGUILayout.EndHorizontal();
            start += shot.seconds * scale;
        }

        if (GUILayout.Button("Select Intro Camera")) Selection.activeObject = intro.IntroCamera.gameObject;
    }

    private static void PoseCamera(HearthIntroCinematic intro, float seconds)
    {
        Undo.RecordObject(intro.IntroCamera.transform, "Preview Intro Camera");
        Undo.RecordObject(intro.IntroCamera, "Preview Intro Camera");
        intro.PoseAtTime(seconds);
        SceneView.RepaintAll();
    }

    private static void CopySceneView(Transform anchor)
    {
        SceneView view = SceneView.lastActiveSceneView;
        if (view == null || view.camera == null) return;
        Undo.RecordObject(anchor, "Set Intro Shot Anchor");
        anchor.SetPositionAndRotation(view.camera.transform.position, view.camera.transform.rotation);
        EditorUtility.SetDirty(anchor);
    }
}
