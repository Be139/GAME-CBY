// Facade lights for the nearest towers, 2026-11-07, in the direction of Night City but kept sparse: a few floor-level light lines and one tall vertical sign per tower, only on the face that looks at our building.
// Light lines stay within 300 m and dimmer than the windows: on a dark dusk facade a bright line reads as hanging in the sky.
// Every piece is placed by casting rays at the real facade at that height, so setbacks and tapers never leave a light hanging in the air. All of it sits under CityAccents_1106/Facade.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string AccDir = "Assets/Art/Generated/Rooms/city/accents";
var root = UnityEngine.GameObject.Find("CityAccents_1106"); if (root == null) return "run city_accents.cs first";
var oldF = root.transform.Find("Facade"); if (oldF != null) UnityEngine.Object.DestroyImmediate(oldF.gameObject);
var F = new UnityEngine.GameObject("Facade").transform; F.SetParent(root.transform, false);
var site = new UnityEngine.Vector3(-2306f, 0f, 590f);
System.Func<string, UnityEngine.Color> HexC = s => { UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + s, out c); return c; };
System.Func<string, UnityEngine.Color, float, string, UnityEngine.Material> EMat = (name, col, power, texPath) => {
    var path = AccDir + "/M_" + name + ".mat"; var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.SetFloat("_Smoothness", 0.3f); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = UnityEngine.MaterialGlobalIlluminationFlags.None;
    if (texPath != null) { var t = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath); m.SetTexture("_BaseMap", t); m.SetTexture("_EmissionMap", t); m.SetColor("_BaseColor", new UnityEngine.Color(0.3f, 0.3f, 0.3f)); m.SetColor("_EmissionColor", UnityEngine.Color.white * power); }
    else { m.SetColor("_BaseColor", col * 0.3f); m.SetColor("_EmissionColor", col * power); }
    UnityEditor.EditorUtility.SetDirty(m); return m;
};
var leds = new[] { EMat("LED_Cyan", HexC("6FE6FF"), 1.3f, null), EMat("LED_Warm", HexC("FFD9A8"), 1.2f, null), EMat("LED_Cyan", HexC("6FE6FF"), 1.3f, null), EMat("LED_Pink", HexC("FF6FC8"), 1.2f, null) };
var words = new[] { "HOTEL", "CAFE", "NOODLES", "CLINIC", "BOOKS", "24H", "RAMEN", "PHARMA" };
var cube = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Cube.fbx");
System.Func<string, UnityEngine.Vector3, UnityEngine.Quaternion, UnityEngine.Vector3, UnityEngine.Material, UnityEngine.GameObject> Block = (name, pos, rot, size, mat) => {
    var g = new UnityEngine.GameObject(name); g.transform.SetParent(F, false); g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = size;
    g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = cube; var r = g.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = mat;
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
    return g;
};
// candidate towers: nearest mid and high blocks
var cands = new System.Collections.Generic.List<object[]>();
foreach (var rootName in new[] { "CityBuildings_Manual", "CityBuildings_Generated" }) {
    var top = UnityEngine.GameObject.Find(rootName).transform; var slots = new System.Collections.Generic.List<UnityEngine.Transform>();
    if (rootName == "CityBuildings_Manual") foreach (UnityEngine.Transform c in top) slots.Add(c); else foreach (UnityEngine.Transform band in top) foreach (UnityEngine.Transform s in band) slots.Add(s);
    foreach (var slot in slots) {
        if (slot.GetComponentInChildren<CityBillboardContentController>(true) != null) continue;
        var rs = slot.GetComponentsInChildren<UnityEngine.MeshRenderer>(false); if (rs.Length == 0) continue;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float H = b.size.y, dist = new UnityEngine.Vector2(b.center.x - site.x, b.center.z - site.z).magnitude;
        if (H < 40f || dist < 60f || dist > 300f) continue;
        cands.Add(new object[] { dist, slot, b });
    }
}
cands.Sort((x, y) => ((float)x[0]).CompareTo((float)y[0]));
int towers = 0, bands = 0, signs = 0; var log = new System.Text.StringBuilder();
for (int ci = 0; ci < cands.Count && towers < 16; ci++) {
    var slot = (UnityEngine.Transform)cands[ci][1]; var b = (UnityEngine.Bounds)cands[ci][2];
    var temp = new System.Collections.Generic.List<UnityEngine.MeshCollider>();
    foreach (var r in slot.GetComponentsInChildren<UnityEngine.MeshRenderer>(false)) { var mf = r.GetComponent<UnityEngine.MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue; var c = r.gameObject.AddComponent<UnityEngine.MeshCollider>(); c.sharedMesh = mf.sharedMesh; temp.Add(c); }
    UnityEngine.Physics.SyncTransforms();
    System.Func<UnityEngine.Ray, float, UnityEngine.RaycastHit?> Cast = (ray, len) => { UnityEngine.RaycastHit best = default(UnityEngine.RaycastHit); bool any = false; foreach (var c in temp) { UnityEngine.RaycastHit h; if (c.Raycast(ray, out h, len) && (!any || h.distance < best.distance)) { best = h; any = true; } } if (any) return best; return null; };
    var toSite = site - b.center; toSite.y = 0; toSite.Normalize();
    float reach = b.extents.magnitude + 30f;
    // the face looking at us, measured at mid height
    var midHit = Cast(new UnityEngine.Ray(new UnityEngine.Vector3(b.center.x, b.min.y + b.size.y * 0.5f, b.center.z) + toSite * reach, -toSite), reach * 2f);
    if (midHit == null) { foreach (var c in temp) UnityEngine.Object.DestroyImmediate(c); continue; }
    var n = midHit.Value.normal; n.y = 0; if (n.sqrMagnitude < 0.5f) { foreach (var c in temp) UnityEngine.Object.DestroyImmediate(c); continue; } n.Normalize();
    var t = UnityEngine.Vector3.Cross(UnityEngine.Vector3.up, n); var rot = UnityEngine.Quaternion.LookRotation(n, UnityEngine.Vector3.up);
    int hash = 17; foreach (var ch in slot.name) hash = hash * 31 + ch; hash = System.Math.Abs(hash + ci * 7);
    var led = leds[hash % leds.Length]; towers++;
    // light lines at a few floor heights, as wide as the facade really is at that height; only on facades the dusk sun lights, since on a shaded facade they read as lines in the sky
    var sunDir = UnityEngine.RenderSettings.sun != null ? -UnityEngine.RenderSettings.sun.transform.forward : UnityEngine.Vector3.up; sunDir.y = 0; sunDir.Normalize();
    int nb = UnityEngine.Vector3.Dot(n, sunDir) < 0.15f ? 0 : (b.size.y > 120f ? 3 : 2);
    for (int k = 1; k <= nb; k++) {
        float y = b.min.y + b.size.y * (k / (float)(nb + 1)); var o = midHit.Value.point; o.y = y;
        var center = Cast(new UnityEngine.Ray(o + n * 30f, -n), 60f); if (center == null) continue;
        float left = 0f, right = 0f;
        for (float s = 1f; s < 80f; s += 1f) { var h = Cast(new UnityEngine.Ray(center.Value.point + n * 2f + t * s, -n), 4f); if (h == null || UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(h.Value.point - center.Value.point, n)) > 0.6f) break; right = s; }
        for (float s = 1f; s < 80f; s += 1f) { var h = Cast(new UnityEngine.Ray(center.Value.point + n * 2f - t * s, -n), 4f); if (h == null || UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(h.Value.point - center.Value.point, n)) > 0.6f) break; left = s; }
        float w = left + right; if (w < 6f) continue;
        var p = center.Value.point + t * ((right - left) * 0.5f) + n * 0.15f;
        Block("LED_Band", p, rot, new UnityEngine.Vector3(w, 0.35f, 0.2f), led); bands++;
    }
    // one tall sign at a facade corner on half of the towers, checked top and bottom against the facade
    if (hash % 2 == 0) {
        float hSign = UnityEngine.Mathf.Clamp(b.size.y * 0.22f, 12f, 30f); float y0 = b.min.y + 10f, y1 = y0 + hSign;
        var o = midHit.Value.point; float side = (hash % 4 < 2 ? 1f : -1f);
        UnityEngine.Vector3? placed = null;
        for (float s = 18f; s >= 2f; s -= 2f) {
            var lo = o + t * side * s; lo.y = y0; var hi = lo; hi.y = y1;
            var h0 = Cast(new UnityEngine.Ray(lo + n * 20f, -n), 40f); var h1 = Cast(new UnityEngine.Ray(hi + n * 20f, -n), 40f);
            if (h0 != null && h1 != null && UnityEngine.Mathf.Abs(UnityEngine.Vector3.Dot(h0.Value.point - h1.Value.point, n)) < 0.5f) { var pp = (h0.Value.point + h1.Value.point) * 0.5f; placed = pp + n * 0.35f; break; }
        }
        if (placed != null) { var word = words[hash % words.Length]; Block("Sign_" + word, placed.Value, rot, new UnityEngine.Vector3(2.4f, hSign, 0.3f), EMat("Sign_" + word, UnityEngine.Color.white, 1.6f, AccDir + "/T_Sign_" + word + ".png")); signs++; }
    }
    foreach (var c in temp) UnityEngine.Object.DestroyImmediate(c);
}
UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "towers=" + towers + " bands=" + bands + " tallSigns=" + signs;
