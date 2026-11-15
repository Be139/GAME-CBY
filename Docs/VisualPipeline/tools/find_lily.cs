// Read-only: objects in 17F04 that mark Lily's room or the listening spot, plus lights, in floor coordinates.
var sb = new System.Text.StringBuilder();
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
System.Func<UnityEngine.Vector3, string> F = p => { var d = p - new UnityEngine.Vector3(-2312f, 111.68f, 595.6f); return "u=" + (d.x * ca + d.z * sa).ToString("0.00") + " v=" + (-d.x * sa + d.z * ca).ToString("0.00") + " y=" + d.y.ToString("0.00"); };
foreach (var t in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) {
    var n = t.name.ToLower();
    if (!(n.Contains("lily") || n.Contains("daughter") || n.Contains("hearing") || n.Contains("ava") && !n.Contains("avatar") || n.Contains("17f04") && (n.Contains("anchor") || n.Contains("trigger") || n.Contains("room")))) continue;
    if (t.position.y < 100f) continue;
    var path = t.name; var p = t.parent; int k = 0; while (p != null && k < 3) { path = p.name + "/" + path; p = p.parent; k++; }
    sb.Append(path + " " + F(t.position) + (t.gameObject.activeInHierarchy ? "" : " (off)") + "\n");
}
sb.Append("-- lights in 17F04\n");
var apt = UnityEngine.GameObject.Find("Floor17/Apartment_17F04");
foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) {
    var d = l.transform.position - new UnityEngine.Vector3(-2312f, 111.68f, 595.6f); float v = -d.x * sa + d.z * ca;
    if (l.transform.position.y < 100f || v > -18f) continue;
    sb.Append(l.name + " " + l.type + " " + l.lightmapBakeType + " i=" + l.intensity.ToString("0.00") + " r=" + l.range.ToString("0.0") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGB(l.color) + " " + F(l.transform.position) + (l.gameObject.activeInHierarchy ? "" : " (off)") + "\n");
}
System.IO.File.WriteAllText(@"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/lily.txt", sb.ToString());
return sb.ToString().Length.ToString();
