// One-off: records which kit sprite every frame/panel Image used before the 2026-11-15 swap, from the backup prefabs copied to Assets/_ReviewOrig.
// Output: Docs/VisualPipeline/tools/ui_frame_map.tsv  (prefab path under HearthHud/V2 \t object path \t sprite name \t image alpha). ui_decor_1115.cs reads it to tint the thin line by meaning.
var sb = new System.Text.StringBuilder(); int n = 0;
System.Func<UnityEngine.Transform, UnityEngine.Transform, string> PathOf = (t, root) => { var s = t.name; var p = t.parent; while (p != null && p != root) { s = p.name + "/" + s; p = p.parent; } return s; };
foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_ReviewOrig" })) {
    var pth = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); var go = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(pth); var rel = pth.Substring("Assets/_ReviewOrig/".Length);
    foreach (var im in go.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { if (im.sprite == null) continue; var sn = im.sprite.name; if (!sn.StartsWith("UI_Frame_") && !sn.StartsWith("UI_Panel_")) continue;
        sb.Append(rel).Append('\t').Append(PathOf(im.transform, go.transform)).Append('\t').Append(sn).Append('\t').Append(im.color.a.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append('\n'); n++; } }
System.IO.File.WriteAllText("Docs/VisualPipeline/tools/ui_frame_map.tsv", sb.ToString());
return "rows " + n;
