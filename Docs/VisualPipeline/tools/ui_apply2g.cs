// UI pass 2g, 2026-11-09: where a Reach button's visuals (Reach_Control) are a child of the text object, they draw over that text (17F03 "RECALL TODAY'S EVENT [SPACE]" showed at ~10%).
// The Reach_Control moves up one level to sit just before the text, same place on screen; HearthReachControl keeps its serialized reference to the ButtonManager.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder(); int total = 0;
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" })) {
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g);
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); int n = 0;
    try {
        var fixes = new System.Collections.Generic.List<UnityEngine.Transform>();
        foreach (var tx in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) { var rc = tx.transform.Find("Reach_Control"); if (rc != null && tx.transform.parent != null) fixes.Add(rc); }
        foreach (var rc in fixes) {
            var text = rc.parent; var bakDir = "E:/GAME-CBY_VisualBackup/ui_backup_1109/" + System.IO.Path.GetFileName(path); if (!System.IO.File.Exists(bakDir)) System.IO.File.Copy(path, bakDir);
            rc.SetParent(text.parent, true); rc.SetSiblingIndex(text.GetSiblingIndex()); n++;
        }
        if (n > 0) { UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); sb.Append(System.IO.Path.GetFileNameWithoutExtension(path) + "=" + n + " "); total += n; }
    } finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
}
return "moved=" + total + " " + sb.ToString();
