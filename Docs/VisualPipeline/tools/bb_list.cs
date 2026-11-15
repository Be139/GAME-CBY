// Read-only: every billboard, what it shows, its size and distance from the building.
var sb = new System.Text.StringBuilder(); var site = new UnityEngine.Vector3(-2306f, 0f, 590f);
foreach (var b in UnityEngine.Object.FindObjectsOfType<CityBillboardContentController>(true)) {
    var r = b.TargetRenderer; var bounds = r != null ? r.bounds : new UnityEngine.Bounds(b.transform.position, UnityEngine.Vector3.zero);
    var tex = b.ImageTexture; var path = tex != null ? UnityEditor.AssetDatabase.GetAssetPath(tex) : "";
    var vc = b.VideoClip; var vpath = vc != null ? UnityEditor.AssetDatabase.GetAssetPath(vc) : "";
    float dist = new UnityEngine.Vector2(bounds.center.x - site.x, bounds.center.z - site.z).magnitude;
    var p = b.transform; var full = p.name; if (p.parent != null) full = p.parent.name + "/" + full;
    sb.Append(full + " kind=" + b.ContentKind + " tex=" + System.IO.Path.GetFileName(path) + (tex != null ? "(" + tex.width + "x" + tex.height + ")" : "") + " video=" + System.IO.Path.GetFileName(vpath) + " size=" + bounds.size.ToString("0") + " y=" + bounds.center.y.ToString("0") + " dist=" + dist.ToString("0") + " active=" + b.gameObject.activeInHierarchy + " | ");
}
return sb.ToString();
