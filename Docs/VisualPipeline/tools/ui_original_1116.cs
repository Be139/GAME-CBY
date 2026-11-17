// 2026-11-16: the user compared the play build with the UI as it was and preferred the original dialogue and font. This puts back:
//   - the interface font the project was using (Rajdhani Medium) in the theme, in every V2 UI prefab and on scene-only texts.
//     The two labels that were Oxanium before (V2_RecLabel, V2_FeedLabel) keep Oxanium, as they were.
// The subtitle prefab itself is restored from the backup file before this runs; ui_decor_1115.cs then only adds the voice bars to it.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
var raj = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/UI/HEARTH/V2/ThirdParty/Reach/Rajdhani-Medium SDF.asset"); if (raj == null) return "Rajdhani asset missing";
var ox = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/UI/HEARTH/V2/Fonts/Oxanium/Oxanium_UI SDF.asset");
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>("Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset");
var tso = new UnityEditor.SerializedObject(theme); tso.FindProperty("primaryFontAsset").objectReferenceValue = raj; tso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(theme);
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI/HearthHud/V2", "Assets/Prefabs/UI/HearthSubtitle/V2" })) {
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); int n = 0;
    foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (t.font == null) continue; bool keepOx = t.name == "V2_RecLabel" || t.name == "V2_FeedLabel";
        if (keepOx) { if (ox != null && t.font != ox) { t.font = ox; n++; } } else if (t.font.name.StartsWith("Oxanium")) { t.font = raj; n++; } }
    if (n > 0) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine(System.IO.Path.GetFileName(path) + " " + n); }
int ns = 0; foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>(true)) if (t.font != null && t.font.name.StartsWith("Oxanium") && !UnityEditor.PrefabUtility.IsPartOfPrefabInstance(t)) { t.font = raj; UnityEditor.EditorUtility.SetDirty(t); ns++; }
sb.AppendLine("scene-only texts " + ns);
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
