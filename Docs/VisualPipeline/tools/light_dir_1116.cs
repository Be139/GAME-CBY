// 2026-11-16: stronger light direction before the rebake. Flat fill lights go down, window and sky lights (the key in every blue-hour room) go up, ceiling pools a little up.
// Only Baked lights inside the baked spaces are touched; Mixed lights (realtime direct) stay. Original intensities are written once to light_dir_1116.tsv and every run
// starts from them, so running twice does not compound. MODE_TOKEN = "apply" or "revert".
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
string mode = "MODE_TOKEN"; string file = "Docs/VisualPipeline/tools/light_dir_1116.tsv"; var inv = System.Globalization.CultureInfo.InvariantCulture;
var orig = new System.Collections.Generic.Dictionary<string, float>();
if (System.IO.File.Exists(file)) foreach (var row in System.IO.File.ReadAllLines(file)) { var c = row.Split('\t'); if (c.Length >= 3) orig[c[0]] = float.Parse(c[2], inv); }
var sb = new System.Text.StringBuilder(); var rec = new System.Text.StringBuilder(); int fills = 0, keys = 0, pools = 0, same = 0;
foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) {
    if (l.lightmapBakeType != UnityEngine.LightmapBakeType.Baked) continue;
    bool inRoom = false; for (var p = l.transform; p != null; p = p.parent) if (p.name.StartsWith("Apartment_") || p.name == "VisualPass_Corridor" || p.name == "Lobby") inRoom = true; if (!inRoom) continue;
    string id = UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(l).ToString(); float o; if (!orig.TryGetValue(id, out o)) { o = l.intensity; orig[id] = o; }
    rec.Append(id).Append('\t').Append(l.name).Append('\t').Append(o.ToString("0.####", inv)).Append('\n');
    float f = 1f; string n = l.name;
    if (mode == "apply") {
        if (n.Contains("Fill")) { f = 0.7f; fills++; }
        else if (l.type == UnityEngine.LightType.Rectangle && (n.Contains("Window") || n.Contains("Win_") || n.Contains("Sky") || n.Contains("Door") || n.Contains("Glass"))) { f = 1.35f; keys++; }
        else if (n.Contains("Pool") || n.Contains("Ceil") || n == "Light_Down") { f = 1.1f; pools++; }
        else same++;
    }
    float target = o * f; if (UnityEngine.Mathf.Abs(l.intensity - target) > 0.0001f) { l.intensity = target; UnityEditor.EditorUtility.SetDirty(l); }
}
System.IO.File.WriteAllText(file, rec.ToString());
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
return mode + ": fills x0.7 " + fills + ", window/sky x1.35 " + keys + ", pools x1.1 " + pools + ", unchanged " + same + ", saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
