// Read-only: floor coordinates of chosen lights, to aim check views at them.
var sb = new System.Text.StringBuilder();
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) {
    var n = l.name; if (!(n.StartsWith("Bake_Cafe") || n.StartsWith("Bake_Reception") || n.StartsWith("Bake_Pool") || n.StartsWith("Bake_HallNeon") || n.StartsWith("Bake_HallWin") || n.StartsWith("Bake_TerminalWash") || n.StartsWith("Bake_LiftWall") || n == "Sun_Dusk" || n.StartsWith("Bake_GlassEast") || n.StartsWith("Bake_GlassNorth"))) continue;
    var p = l.transform.position; bool lobby = p.y < 50f; var d = p - new UnityEngine.Vector3(-2312f, lobby ? 0.2f : 111.68f, 595.6f);
    float u = d.x * ca + d.z * sa, v = -d.x * sa + d.z * ca;
    sb.Append(n + " u=" + u.ToString("0.0") + " y=" + d.y.ToString("0.0") + " v=" + v.ToString("0.0") + " i=" + l.intensity + " sr=" + l.shadowRadius + " " + l.type + "; ");
}
var sun = UnityEngine.RenderSettings.sun; if (sun != null) sb.Append("SUN fwd=" + sun.transform.forward.ToString("0.00") + " shadows=" + sun.shadows + " cullingMask=" + sun.cullingMask);
return sb.ToString();
