// Read-only: companion units, Noah's room markers and the tower shell, in floor coordinates (17F unless y says otherwise).
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
System.Func<UnityEngine.Vector3, float, string> F = (p, fy) => { var d = p - new UnityEngine.Vector3(-2312f, fy, 595.6f); return "u=" + (d.x * ca + d.z * sa).ToString("0.0") + " v=" + (-d.x * sa + d.z * ca).ToString("0.0") + " y=" + d.y.ToString("0.0"); };
var sb = new System.Text.StringBuilder(); var seen = new System.Collections.Generic.HashSet<string>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.Renderer>()) {
    var t = r.transform; string path = t.name; var p = t.parent; int k = 0; while (p != null && k < 4) { path = p.name + "/" + path; p = p.parent; k++; }
    var low = path.ToLower();
    if (!(low.Contains("unit") && (low.Contains("robot") || low.Contains("companion") || low.Contains("homeunit") || low.Contains("home_unit")) || low.Contains("robot") || low.Contains("noah") || low.Contains("tower") && !low.Contains("city"))) continue;
    var top = path.Split('/'); var key = string.Join("/", top, 0, System.Math.Min(top.Length, 4)); if (!seen.Add(key)) continue;
    float fy = r.bounds.center.y > 60f ? 111.68f : 0.2f;
    sb.Append(key + " " + F(r.bounds.center, fy) + " size=" + r.bounds.size.ToString("0.0") + (r.gameObject.activeInHierarchy ? "" : " (off)") + "\n");
    if (sb.Length > 6000) break;
}
System.IO.File.WriteAllText(@"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/units.txt", sb.ToString());
return sb.Length.ToString();
