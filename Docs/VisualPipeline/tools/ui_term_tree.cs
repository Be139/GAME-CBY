// Read-only: tree of the terminal prefabs to depth 3 plus one terminal page in full, and where terminals sit in the scene.
var sb = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, int, int> Dump = null;
Dump = (t, depth, max) => {
    var rt = t as UnityEngine.RectTransform; var line = new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)");
    if (rt != null) line += " " + rt.rect.width.ToString("0") + "x" + rt.rect.height.ToString("0");
    var im = t.GetComponent<UnityEngine.UI.Image>(); if (im != null) line += " [img " + (im.sprite ? im.sprite.name : "-") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(im.color) + "]";
    var raw = t.GetComponent<UnityEngine.UI.RawImage>(); if (raw != null) line += " [raw " + (raw.texture ? raw.texture.name : "-") + "]";
    var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) line += " [txt '" + tx.text.Replace("\n", "|").Substring(0, System.Math.Min(36, tx.text.Length)) + "' " + tx.fontSize.ToString("0") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(tx.color) + "]";
    var cv = t.GetComponent<UnityEngine.Canvas>(); if (cv != null) line += " {Canvas " + cv.renderMode + "}";
    foreach (var mb in t.GetComponents<UnityEngine.MonoBehaviour>()) { var n = mb.GetType().Name; if (n.StartsWith("Hearth") || n.StartsWith("Terminal")) line += " {" + n + "}"; }
    var kids = t.childCount; if (depth >= max && kids > 0) { line += " {+" + kids + "}"; sb.Append(line + "\n"); return; }
    sb.Append(line + "\n");
    foreach (UnityEngine.Transform c in t) Dump(c, depth + 1, max);
};
foreach (var pair in new[] { "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F01_V2.prefab|3", "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_Lobby_Assignment_V2.prefab|3", "Assets/Prefabs/UI/HearthHud/TerminalPages/TerminalSlide01_17F01_ResidentSummary.prefab|9" }) {
    var parts = pair.Split('|'); var path = parts[0];
    if (!System.IO.File.Exists(path)) { foreach (var g in UnityEditor.AssetDatabase.FindAssets(System.IO.Path.GetFileNameWithoutExtension(path) + " t:Prefab")) path = UnityEditor.AssetDatabase.GUIDToAssetPath(g); }
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    try { sb.Append("== " + path + "\n"); Dump(root.transform, 0, int.Parse(parts[1])); } finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
}
sb.Append("== scene terminals\n");
foreach (var cv in UnityEngine.Object.FindObjectsOfType<UnityEngine.Canvas>(true)) {
    if (cv.renderMode != UnityEngine.RenderMode.WorldSpace || !cv.isRootCanvas) continue;
    var p = cv.transform; var path2 = p.name; while (p.parent != null) { p = p.parent; path2 = p.name + "/" + path2; }
    sb.Append(path2 + " pos=" + cv.transform.position.ToString("0.0") + " active=" + cv.gameObject.activeInHierarchy + "\n");
}
System.IO.File.WriteAllText(@"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/tree_term.txt", sb.ToString());
return "lines=" + sb.ToString().Split('\n').Length;
