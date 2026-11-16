// 2026-11-15: UI font back to the project's own choice (Oxanium for interface text, Chakra Petch for spoken lines; recorded 2026-08-13).
// The theme had pointed at Rajdhani since the Reach migration of 2026-10-29. Sets the theme field and swaps Rajdhani for Oxanium on every TMP text in the V2 UI prefabs.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
var ox = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/UI/HEARTH/V2/Fonts/Oxanium/Oxanium_UI SDF.asset"); if (ox == null) return "Oxanium asset missing";
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>("Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset");
var tso = new UnityEditor.SerializedObject(theme); sb.AppendLine("theme font was " + (tso.FindProperty("primaryFontAsset").objectReferenceValue != null ? tso.FindProperty("primaryFontAsset").objectReferenceValue.name : "null"));
tso.FindProperty("primaryFontAsset").objectReferenceValue = ox; tso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(theme);
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI/HearthHud/V2", "Assets/Prefabs/UI/HearthSubtitle/V2" })) {
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); int n = 0;
    foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.font != null && t.font.name.StartsWith("Rajdhani")) { t.font = ox; n++; }
    if (n > 0) UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine(System.IO.Path.GetFileName(path) + " " + n); }
int ns = 0; foreach (var t in UnityEngine.Object.FindObjectsOfType<TMPro.TMP_Text>(true)) if (t.font != null && t.font.name.StartsWith("Rajdhani") && !UnityEditor.PrefabUtility.IsPartOfPrefabInstance(t)) { t.font = ox; UnityEditor.EditorUtility.SetDirty(t); ns++; }
sb.AppendLine("scene-only texts " + ns);
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
