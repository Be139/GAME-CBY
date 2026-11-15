// Read-only: how the night window materials sit on the buildings: per renderer, mesh size, UV range, how many slots, how many renderers per building.
var sb = new System.Text.StringBuilder(); int shown = 0; var perMat = new System.Collections.Generic.Dictionary<string, int>();
foreach (var n in new[] { "CityBuildings_Manual", "CityBuildings_Generated" }) foreach (var r in UnityEngine.GameObject.Find(n).GetComponentsInChildren<UnityEngine.MeshRenderer>()) {
    var mats = r.sharedMaterials; int slot = -1; for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.StartsWith("M_WindowNight")) { slot = i; var k = mats[i].name.Substring(0, mats[i].name.Length - 3); int c; perMat.TryGetValue(k, out c); perMat[k] = c + 1; }
    if (slot < 0 || shown >= 6) continue;
    var mf = r.GetComponent<UnityEngine.MeshFilter>(); var m = mf.sharedMesh; if (!m.isReadable) { sb.Append(r.name + " (mesh not readable) "); shown++; continue; }
    var sm = m.GetSubMesh(slot); var uv = m.uv; float u0 = 1e9f, u1 = -1e9f, v0 = 1e9f, v1 = -1e9f; var tris = m.GetTriangles(slot);
    foreach (var t in tris) { var p = uv[t]; u0 = UnityEngine.Mathf.Min(u0, p.x); u1 = UnityEngine.Mathf.Max(u1, p.x); v0 = UnityEngine.Mathf.Min(v0, p.y); v1 = UnityEngine.Mathf.Max(v1, p.y); }
    sb.Append(r.transform.parent.name + "/" + r.name + " mesh=" + m.name + " slots=" + mats.Length + " winSlot=" + slot + " tris=" + tris.Length / 3 + " uv u[" + u0.ToString("0.00") + "," + u1.ToString("0.00") + "] v[" + v0.ToString("0.00") + "," + v1.ToString("0.00") + "] size=" + r.bounds.size.ToString("0") + " | ");
    shown++;
}
foreach (var kv in perMat) sb.Append(kv.Key + " renderers=" + kv.Value + "; ");
return sb.ToString();
