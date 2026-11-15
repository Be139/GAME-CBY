// Read-only: renderers above 17F over the floor plate (what blocks a top-down cutaway), and the 17F01 ChoiceA page's children.
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
var sb = new System.Text.StringBuilder(); var seen = new System.Collections.Generic.HashSet<string>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.Renderer>()) {
    if (!r.enabled || !r.gameObject.activeInHierarchy) continue; var b = r.bounds; if (b.max.y < 114.5f) continue;
    var c = b.center - new UnityEngine.Vector3(-2312f, 0f, 595.6f); float u = c.x * ca + c.z * sa, v = -c.x * sa + c.z * ca;
    if (u < -30f || u > 10f || v < -45f || v > 15f || b.min.y > 200f) continue;
    var path = r.name; var p = r.transform.parent; int k = 0; while (p != null && k < 3) { path = p.name + "/" + path; p = p.parent; k++; }
    if (!seen.Add(path)) continue; sb.Append(path + " y=" + b.min.y.ToString("0") + ".." + b.max.y.ToString("0") + " size=" + b.size.ToString("0") + "\n"); if (sb.Length > 3000) break;
}
var page = UnityEngine.GameObject.Find("Floor17/Apartment_17F01/InspectionTerminal_17F01/MonitorCanvas/Terminal_17F01/TerminalVisualRoot/TerminalContentRoot");
if (page != null) foreach (UnityEngine.Transform t in page.transform) { sb.Append("page " + t.name + " active=" + t.gameObject.activeSelf); foreach (UnityEngine.Transform c2 in t) sb.Append(" [" + c2.name + " " + c2.gameObject.activeSelf + "]"); sb.Append("\n"); }
System.IO.File.WriteAllText(@"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/above17.txt", sb.ToString());
return "ok";
