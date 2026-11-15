// Read-only: doors in 17F04 and 17F03 in floor coordinates, to stage the light under Lily's door and frame Ava's closed door.
var sb = new System.Text.StringBuilder();
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
foreach (var apt in new[] { "Floor17/Apartment_17F04", "Floor17/Apartment_17F03" }) {
    foreach (UnityEngine.Transform t in UnityEngine.GameObject.Find(apt).transform) {
        if (!t.name.StartsWith("Door")) continue;
        var rs = t.GetComponentsInChildren<UnityEngine.MeshRenderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        var d = b.center - new UnityEngine.Vector3(-2312f, 111.68f, 595.6f); float u = d.x * ca + d.z * sa, v = -d.x * sa + d.z * ca;
        sb.Append(apt.Substring(18) + "/" + t.name + " u=" + u.ToString("0.00") + " v=" + v.ToString("0.00") + " y=" + d.y.ToString("0.0") + " size=" + b.size.ToString("0.0") + " rotY=" + t.eulerAngles.y.ToString("0") + "; ");
    }
}
return sb.ToString();
