// 2026-11-15 atmosphere pass, written into the scene (the look approved on the target board). Rebuilds its own groups on every run, so it is safe to run again:
//   <space root>/Atmos_1115  glow cards, light shafts and extra realtime lights for that space
//   OutdoorProps/VisualPass_Street/Shops_1115  low-rise shop rows across the east and south streets, crossings
// Also sets absolute values (never scales) on: the dusk post profile, fog (on the dusk controller and RenderSettings), the sun, city window materials,
// three lobby high lights, the 17F03 blind light, camera anti-aliasing and the companion camera's post-processing. Saves the scene at the end.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
const string Dir = "Assets/Art/Generated/Rooms/shared/atmos";
const string FacDir = "Assets/Art/Generated/Rooms/street/facades";
var glowSh = UnityEngine.Shader.Find("HEARTH/GlowCard"); var shaftSh = UnityEngine.Shader.Find("HEARTH/LightShaft");
if (glowSh == null || shaftSh == null) return "shaders not found (compile error?)";
float F17 = 111.68f, FG = 0.2f;
System.Func<string, UnityEngine.Color> Hex = s => { UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + s, out c); return c; };
System.Func<float, float, float, float, UnityEngine.Vector3> FP = (fy, u, y, v) => new UnityEngine.Vector3(-2312f + 0.93106f * u - 0.36488f * v, fy + y, 595.6f + 0.36488f * u + 0.93106f * v);
var floorRot = UnityEngine.Quaternion.Euler(0f, -21.4f, 0f);
var quadMesh = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Quad.fbx");
System.Func<string, UnityEngine.Shader, string, float, UnityEngine.Material> AMat = (prefix, sh, hex, inten) => {
    var path = Dir + "/M_" + prefix + "_" + hex + "_" + UnityEngine.Mathf.RoundToInt(inten * 100f).ToString("000") + ".mat";
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    if (m == null) { m = new UnityEngine.Material(sh); UnityEditor.AssetDatabase.CreateAsset(m, path); }
    m.shader = sh; m.SetColor("_Color", Hex(hex)); m.SetFloat("_Intensity", inten); if (prefix == "Shaft") m.SetFloat("_EdgeSoftness", 1.3f); UnityEditor.EditorUtility.SetDirty(m); return m; };
UnityEngine.Transform grp = null; string grpKey = "";
var shaftVerts = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<UnityEngine.Vector3>>();
System.Action FlushShafts = () => {
    foreach (var kv in shaftVerts) {
        var parts = kv.Key.Split('|'); var g = new UnityEngine.GameObject("Shafts_" + parts[0] + "_" + parts[1]); g.transform.SetParent(grp, false);
        var mp = Dir + "/Mesh_" + grpKey + "_" + parts[0] + "_" + parts[1] + ".asset";
        var me = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Mesh>(mp); bool fresh = me == null; if (fresh) me = new UnityEngine.Mesh(); else me.Clear();
        var vs = new UnityEngine.Vector3[kv.Value.Count]; var uv = new UnityEngine.Vector2[vs.Length]; var tri = new int[vs.Length / 4 * 6];
        for (int i = 0; i < vs.Length; i++) vs[i] = grp.InverseTransformPoint(kv.Value[i]);
        for (int q = 0; q < vs.Length / 4; q++) { uv[q * 4] = new UnityEngine.Vector2(0, 0); uv[q * 4 + 1] = new UnityEngine.Vector2(1, 0); uv[q * 4 + 2] = new UnityEngine.Vector2(1, 1); uv[q * 4 + 3] = new UnityEngine.Vector2(0, 1);
            tri[q * 6] = q * 4; tri[q * 6 + 1] = q * 4 + 1; tri[q * 6 + 2] = q * 4 + 2; tri[q * 6 + 3] = q * 4; tri[q * 6 + 4] = q * 4 + 2; tri[q * 6 + 5] = q * 4 + 3; }
        me.vertices = vs; me.uv = uv; me.triangles = tri; me.RecalculateBounds();
        if (fresh) UnityEditor.AssetDatabase.CreateAsset(me, mp); else UnityEditor.EditorUtility.SetDirty(me);
        g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = me; var r = g.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = AMat("Shaft", shaftSh, parts[0], float.Parse(parts[1]) / 100f);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
    shaftVerts.Clear(); };
System.Func<string, string, string, bool> Use = (parentPath, name, key) => {
    if (grp != null) FlushShafts();
    var p = UnityEngine.GameObject.Find(parentPath); if (p == null) { sb.AppendLine("missing " + parentPath); grp = null; return false; }
    var old = p.transform.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var g = new UnityEngine.GameObject(name); g.transform.SetParent(p.transform, false); g.transform.position = UnityEngine.Vector3.zero; g.transform.rotation = UnityEngine.Quaternion.identity; grp = g.transform; grpKey = key; return true; };
System.Action<UnityEngine.Vector3, float, string, float> Card = (pos, size, hex, inten) => {
    var g = new UnityEngine.GameObject("Glow_" + hex); g.transform.SetParent(grp, false); g.transform.position = pos; g.transform.localScale = new UnityEngine.Vector3(size, size, 1f);
    g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = quadMesh; var r = g.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = AMat("Glow", glowSh, hex, inten);
    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; };
System.Action<UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, string, float> Shaft = (a0, a1, b0, b1, hex, inten) => {
    var key = hex + "|" + UnityEngine.Mathf.RoundToInt(inten * 100f).ToString("000"); if (!shaftVerts.ContainsKey(key)) shaftVerts[key] = new System.Collections.Generic.List<UnityEngine.Vector3>();
    shaftVerts[key].Add(a0); shaftVerts[key].Add(a1); shaftVerts[key].Add(b1); shaftVerts[key].Add(b0); };
// a cone is three crossed sheets so it reads round from any side
System.Action<float, float, float, float, float, float, float, string, float> Cone = (fy, u, y, v, r1, yb, r2, hex, inten) => {
    for (int k = 0; k < 3; k++) { float a = k * UnityEngine.Mathf.PI / 3f; float cu = UnityEngine.Mathf.Cos(a), cv = UnityEngine.Mathf.Sin(a);
        Shaft(FP(fy, u - r1 * cu, y, v - r1 * cv), FP(fy, u + r1 * cu, y, v + r1 * cv), FP(fy, u - r2 * cu, yb, v - r2 * cv), FP(fy, u + r2 * cu, yb, v + r2 * cv), hex, inten); } };
System.Func<string, UnityEngine.Vector3, UnityEngine.Vector3, string, float, float, float, bool, UnityEngine.Light> TL = (name, pos, look, hex, inten, range, spot, shadow) => {
    var g = new UnityEngine.GameObject(name); g.transform.SetParent(grp, false); g.transform.position = pos; var l = g.AddComponent<UnityEngine.Light>();
    if (spot > 0f) { l.type = UnityEngine.LightType.Spot; l.spotAngle = spot; l.innerSpotAngle = spot * 0.55f; g.transform.LookAt(look); } else l.type = UnityEngine.LightType.Point;
    l.color = Hex(hex); l.intensity = inten; l.range = range; l.shadows = shadow ? UnityEngine.LightShadows.Soft : UnityEngine.LightShadows.None; l.lightmapBakeType = UnityEngine.LightmapBakeType.Realtime; return l; };
System.Action<string, float> LSet = (name, v) => { int n = 0; foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) if (l.name == name) { l.intensity = v; UnityEditor.EditorUtility.SetDirty(l); n++; } sb.AppendLine("light " + name + " x" + n + " = " + v); };

System.Action<string, string> LCol = (name, hex) => { foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) if (l.name == name) { l.color = Hex(hex); UnityEditor.EditorUtility.SetDirty(l); } };
// ---- post, fog, sun ----
UnityEngine.Rendering.Volume vol = null; foreach (var v in UnityEngine.Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true)) if (v.name == "Global Volume_Dusk") vol = v;
if (vol != null) { var prof = vol.sharedProfile;
    UnityEngine.Rendering.Universal.Bloom bl; if (!prof.TryGet(out bl)) bl = prof.Add<UnityEngine.Rendering.Universal.Bloom>(true); bl.active = true; bl.intensity.Override(0.55f); bl.threshold.Override(0.98f); bl.scatter.Override(0.68f);
    UnityEngine.Rendering.Universal.Vignette vg; if (!prof.TryGet(out vg)) vg = prof.Add<UnityEngine.Rendering.Universal.Vignette>(true); vg.active = true; vg.intensity.Override(0.36f); vg.smoothness.Override(0.45f);
    UnityEngine.Rendering.Universal.ColorAdjustments ca; if (!prof.TryGet(out ca)) ca = prof.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); ca.active = true; ca.postExposure.Override(0.75f); ca.contrast.Override(16f); ca.saturation.Override(8f);
    UnityEditor.EditorUtility.SetDirty(prof); sb.AppendLine("post set on " + prof.name); } else sb.AppendLine("no Global Volume_Dusk");
var fogCol = Hex("55639A"); float fogDen = 0.0030f;
foreach (var c in UnityEngine.Object.FindObjectsOfType<CityDuskLightingPresetController>(true)) { var so = new UnityEditor.SerializedObject(c); so.FindProperty("fogColor").colorValue = fogCol; so.FindProperty("fogDensity").floatValue = fogDen; so.FindProperty("fogMode").enumValueIndex = 2; so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(c); sb.AppendLine("fog set on " + c.name); }
UnityEngine.RenderSettings.fog = true; UnityEngine.RenderSettings.fogMode = UnityEngine.FogMode.ExponentialSquared; UnityEngine.RenderSettings.fogColor = fogCol; UnityEngine.RenderSettings.fogDensity = fogDen;
var sun = UnityEngine.RenderSettings.sun; if (sun != null) { sun.transform.rotation = UnityEngine.Quaternion.Euler(3f, 330f, 0f); sun.color = Hex("FF8A5A"); sun.intensity = 0.40f; UnityEditor.EditorUtility.SetDirty(sun); UnityEditor.EditorUtility.SetDirty(sun.transform); sb.AppendLine("sun " + sun.name); }
// ---- city windows: fewer lit, mostly warm, bright enough to bloom ----
var ratios = new[] { 0.21f, 0.25f, 0.18f, 0.23f }; int nw = 0;
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Material M_WindowNight_", new[] { "Assets/materials/City/WindowNight" })) {
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); if (m == null || !m.HasProperty("_LitRatio")) continue;
    int variant = m.name.EndsWith("_P2") ? 1 : m.name.EndsWith("_P3") ? 2 : m.name.EndsWith("_P4") ? 3 : 0;
    m.SetFloat("_LitRatio", ratios[variant]); m.SetFloat("_Intensity", 2.4f); m.SetVector("_Mix", new UnityEngine.Vector4(0.66f, 0.18f, 0.10f, 0.04f)); UnityEditor.EditorUtility.SetDirty(m); nw++; }
sb.AppendLine("window materials " + nw);
// ---- cameras: anti-aliasing everywhere, post on the companion view ----
int nc = 0; foreach (var acd in UnityEngine.Object.FindObjectsOfType<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(true)) { var cam = acd.GetComponent<UnityEngine.Camera>(); if (cam == null || cam.targetTexture != null) continue;
    acd.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; acd.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High; acd.renderPostProcessing = true; UnityEditor.EditorUtility.SetDirty(acd); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(acd); nc++; }
sb.AppendLine("cameras " + nc);

// ---- lobby ----
LSet("Spot Light (1)", 9.5f);
if (Use("Lobby/VisualPass_Lobby", "Atmos_1115", "Lobby")) {
    int i = 0; foreach (var p in new[] { new[] { 1.9f, 0.6f }, new[] { 17.5f, 20.9f }, new[] { 2.75f, 23.2f }, new[] { 16.3f, 1.2f } }) {
        TL("Light_PendantPool_" + (i++), FP(FG, p[0], 4.0f, p[1]), FP(FG, p[0], 0f, p[1]), "FFB060", 26f, 9f, 80f, false);
        Card(FP(FG, p[0], 4.25f, p[1]), 4.2f, "FFC070", 0.26f); Cone(FG, p[0], 4.2f, p[1], 1.0f, 0.05f, 2.8f, "FFC070", 0.04f); }
    TL("Light_ReceptionWarm", FP(FG, 10.6f, 2.4f, 12.5f), UnityEngine.Vector3.zero, "FFC890", 3.0f, 5f, 0f, false);
    // second round: assignment terminal spill, lift passage lamps, lift call displays
    TL("Light_AssignTerminalSpill", FP(FG, -1.0f, 1.5f, 10.9f), UnityEngine.Vector3.zero, "5FD8FF", 1.1f, 3.6f, 0f, false);
    foreach (var pu in new[] { -17f, -13.2f, -9.4f, -5.6f, -1.8f }) { Card(FP(FG, pu, 3.45f, 6.4f), 1.7f, "FFD2A0", 0.55f); Cone(FG, pu, 3.45f, 6.4f, 0.2f, 0.05f, 1.4f, "FFD2A0", 0.05f); }
    }
// ---- lift interior ----
if (Use("Lobby/VisualPass_Elevator", "Atmos_1115", "Lift")) {
    }
// ---- street: lamp glow and cones, crossings, shop rows ----
if (Use("OutdoorProps/VisualPass_Street", "Atmos_1115", "Street")) {
    foreach (var p in new[] { new[] { 25.7f, -3f }, new[] { 25.7f, 9f }, new[] { 25.7f, 21f }, new[] { 25.7f, 32f }, new[] { 6f, 36f }, new[] { 6f, 46f }, new[] { 18f, 46f }, new[] { 29f, 42f }, new[] { -18f, -8f }, new[] { -6f, -8f }, new[] { 6f, -8f }, new[] { 18f, -8f } }) {
        Card(FP(FG, p[0], 5.0f, p[1]), 2.4f, "FFC48A", 0.9f); Cone(FG, p[0], 5.0f, p[1], 0.15f, 0.05f, 2.4f, "FFC48A", 0.05f); }
    int i = 0; foreach (var sv in new[] { -8f, 16f, 40f }) TL("Light_ShopSpill_E" + (i++), FP(0f, 42.2f, 2.6f, sv), UnityEngine.Vector3.zero, "FFC890", 5f, 9f, 0f, false);
    foreach (var su in new[] { -8f, 16f }) TL("Light_ShopSpill_S" + (i++), FP(0f, su, 2.6f, -23.2f), UnityEngine.Vector3.zero, "FFC890", 5f, 9f, 0f, false); }
if (Use("OutdoorProps/VisualPass_Street", "Shops_1115", "Shops")) {
    System.Func<string, string, float, UnityEngine.Material> LitMat = (name, hex, smooth) => { var path = Dir + "/M_" + name + ".mat"; var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
        if (m == null) { m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Lit")); UnityEditor.AssetDatabase.CreateAsset(m, path); } m.SetColor("_BaseColor", Hex(hex)); m.SetFloat("_Smoothness", smooth); UnityEditor.EditorUtility.SetDirty(m); return m; };
    var body = LitMat("ShopBody", "20242F", 0.2f); var paint = LitMat("RoadPaint", "B8BCC8", 0.3f); var roof = LitMat("ShopRoofKit", "343846", 0.25f);
    System.Func<string, UnityEngine.PrimitiveType, UnityEngine.Material, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Quaternion, UnityEngine.GameObject> Prim = (name, type, mat, pos, scale, rot) => {
        var g = UnityEngine.GameObject.CreatePrimitive(type); g.name = name; UnityEngine.Object.DestroyImmediate(g.GetComponent<UnityEngine.Collider>()); g.transform.SetParent(grp, false);
        g.transform.position = pos; g.transform.rotation = rot; g.transform.localScale = scale; var r = g.GetComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = mat; return g; };
    System.Action<string, float, float, float, float, float, bool, string> Shop = (name, u, v, w, h, depth, east, accent) => {
        Prim("Shop_" + name, UnityEngine.PrimitiveType.Cube, body, east ? FP(0f, u + depth * 0.5f, h * 0.5f, v) : FP(0f, u, h * 0.5f, v - depth * 0.5f), east ? new UnityEngine.Vector3(depth, h, w) : new UnityEngine.Vector3(w, h, depth), floorRot);
        var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(FacDir + "/facade_" + name + ".png"); if (tex == null) { sb.AppendLine("no facade " + name); return; }
        var mp = FacDir + "/M_Facade_" + name + ".mat"; var fm = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(mp);
        if (fm == null) { fm = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); UnityEditor.AssetDatabase.CreateAsset(fm, mp); }
        fm.SetTexture("_BaseMap", tex); fm.SetColor("_BaseColor", new UnityEngine.Color(1.15f, 1.15f, 1.15f, 1f)); UnityEditor.EditorUtility.SetDirty(fm);
        var q = Prim("Facade_" + name, UnityEngine.PrimitiveType.Quad, fm, east ? FP(0f, u - 0.03f, h * 0.5f, v) : FP(0f, u, h * 0.5f, v + 0.03f), new UnityEngine.Vector3(w, h, 1f), floorRot * UnityEngine.Quaternion.Euler(0f, east ? 90f : 180f, 0f));
        q.GetComponent<UnityEngine.MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        // real depth in front of the painted facade: awning and sign band, so the row does not read as a flat picture when the camera moves
        var am = LitMat("ShopAwning_" + accent, accent, 0.15f); am.SetColor("_BaseColor", Hex(accent) * 0.32f);
        var aw = Prim("Awning_" + name, UnityEngine.PrimitiveType.Cube, am, east ? FP(0f, u - 0.7f, 3.02f, v) : FP(0f, u, 3.02f, v + 0.7f), east ? new UnityEngine.Vector3(1.5f, 0.07f, w - 1.2f) : new UnityEngine.Vector3(w - 1.2f, 0.07f, 1.5f), floorRot * UnityEngine.Quaternion.Euler(east ? 0f : 14f, 0f, east ? 14f : 0f));
        Prim("Parapet_" + name, UnityEngine.PrimitiveType.Cube, roof, east ? FP(0f, u + 0.1f, h + 0.2f, v) : FP(0f, u, h + 0.2f, v - 0.1f), east ? new UnityEngine.Vector3(0.3f, 0.4f, w) : new UnityEngine.Vector3(w, 0.4f, 0.3f), floorRot);
        // rooftop kit: a tank and two condensers, placed from the shop's own seed
        var rnd = new System.Random(name.GetHashCode()); float ru = (float)rnd.NextDouble() * 6f + 3f, rv = (float)rnd.NextDouble() * 6f - 3f;
        Prim("RoofTank_" + name, UnityEngine.PrimitiveType.Cylinder, roof, east ? FP(0f, u + ru, h + 1.1f, v + rv) : FP(0f, u + rv, h + 1.1f, v - ru), new UnityEngine.Vector3(1.6f, 1.1f, 1.6f), floorRot);
        Prim("RoofUnitA_" + name, UnityEngine.PrimitiveType.Cube, roof, east ? FP(0f, u + ru + 2.4f, h + 0.45f, v - rv) : FP(0f, u - rv, h + 0.45f, v - ru - 2.4f), new UnityEngine.Vector3(1.1f, 0.9f, 0.9f), floorRot);
        Prim("RoofUnitB_" + name, UnityEngine.PrimitiveType.Cube, roof, east ? FP(0f, u + 1.6f, h + 0.45f, v + rv * 0.5f) : FP(0f, u + rv * 0.5f, h + 0.45f, v - 1.6f), new UnityEngine.Vector3(0.9f, 0.9f, 1.3f), floorRot); };
    var hE = new[] { 12f, 16f, 10f, 14f, 18f, 11f, 15f }; var aE = new[] { "ffb05a", "9df0d0", "ffd9a8", "8fc8ff", "7dffa0", "5fe0ff", "ff9ac0" };
    for (int i = 0; i < 7; i++) Shop("E" + i, 44f, -14f + i * 12f, 12f, hE[i], 14f, true, aE[i]);
    var hS = new[] { 14f, 10f, 16f, 12f, 18f, 11f }; var aS = new[] { "ffc880", "ffb070", "e8d8ff", "ffd9a8", "ffbe78", "a8e0ff" };
    for (int i = 0; i < 6; i++) Shop("S" + i, -26f + i * 12f, -25f, 12f, hS[i], 14f, false, aS[i]);
    for (int i = 0; i < 11; i++) Prim("Crossing_E_" + i, UnityEngine.PrimitiveType.Cube, paint, FP(0f, 27f + i * 1.0f, 0.03f, 21f), new UnityEngine.Vector3(0.5f, 0.02f, 3.2f), floorRot);
    for (int i = 0; i < 11; i++) Prim("Crossing_S_" + i, UnityEngine.PrimitiveType.Cube, paint, FP(0f, 8f, 0.03f, -9.4f - i * 1.0f), new UnityEngine.Vector3(3.2f, 0.02f, 0.5f), floorRot);
    foreach (var r in grp.GetComponentsInChildren<UnityEngine.MeshRenderer>()) { r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.receiveShadows = !r.name.StartsWith("Facade"); } }
// ---- 17F01 living room (seen the next morning): low warm sun across the room, cool shadows ----
if (Use("Floor17/Apartment_17F01/VisualPass_17F01Living", "Atmos_1115", "F01Living")) {
    TL("Light_MorningShape", FP(F17, 1.5f, 2.5f, 4.4f), FP(F17, -4.5f, 0f, 3.2f), "FFD2A0", 55f, 12f, 78f, true);
    for (int i = 0; i < 7; i++) { float y = 0.9f + i * 0.21f; Shaft(FP(F17, 1.85f, y, 2.9f), FP(F17, 1.85f, y, 5.5f), FP(F17, -1.6f, y - 1.3f, 2.5f), FP(F17, -1.6f, y - 1.3f, 5.1f), "FFD9A8", 0.14f); } }
// ---- 17F02: lamps as the warm points in a cold flat ----
if (Use("Floor17/Apartment_17F02/VisualPass_17F02", "Atmos_1115", "F02")) {
    Card(FP(F17, 0.75f, 1.05f, -6.0f), 1.4f, "FFB060", 0.7f); TL("Light_BedLampWarm", FP(F17, 0.75f, 1.0f, -6.0f), UnityEngine.Vector3.zero, "FFB070", 0.4f, 2.2f, 0f, false);
    Card(FP(F17, -1.25f, 1.45f, -16.0f), 1.5f, "FFB060", 0.7f); Card(FP(F17, -2.9f, 2.25f, -11.5f), 2.2f, "FFC48A", 0.5f); Cone(F17, -2.9f, 2.2f, -11.5f, 0.25f, 0.8f, 1.0f, "FFC48A", 0.08f);
    for (int i = 0; i < 6; i++) { float y = 1.0f + i * 0.22f; Shaft(FP(F17, 1.85f, y, -8.6f), FP(F17, 1.85f, y, -6.4f), FP(F17, -1.2f, y - 1.2f, -8.9f), FP(F17, -1.2f, y - 1.2f, -6.7f), "7F9BFF", 0.14f);
        Shaft(FP(F17, 1.95f, y, -15.6f), FP(F17, 1.95f, y, -13.5f), FP(F17, -1.4f, y - 1.2f, -15.9f), FP(F17, -1.4f, y - 1.2f, -13.8f), "7F9BFF", 0.12f); } }
// ---- 17F corridor ----
if (Use("Floor17/VisualPass_Corridor", "Atmos_1115", "Corridor")) {
    foreach (var p in new[] { new[] { -7.12f, 0.9f }, new[] { -9.12f, -1.6f }, new[] { -7.02f, -17f }, new[] { -2f, -24.32f } }) Card(FP(F17, p[0], 1.85f, p[1]), 1.6f, "FFC080", 0.9f);
    foreach (var cv in new[] { 8f, 4.5f, 0f, -5f, -10f, -14.5f }) { Card(FP(F17, -8.1f, 2.8f, cv), 1.3f, "FFE0C0", 0.5f); Cone(F17, -8.1f, 2.82f, cv, 0.25f, 0.05f, 1.1f, "FFE0C0", 0.05f); }
    TL("Light_TerminalSpill_F01", FP(F17, -7.5f, 1.5f, 3.39f), UnityEngine.Vector3.zero, "5FD8FF", 0.55f, 2.6f, 0f, false);
    var fixMat = AMat("Glow", glowSh, "FFE0C0", 0.5f);
    foreach (var ap in new[] { new[] { -11.4f, 6.3f }, new[] { -10.2f, 9.6f } }) {
        TL("Light_ArrivalDown", FP(F17, ap[0], 2.74f, ap[1]), FP(F17, ap[0], 0f, ap[1]), "FFD9B0", 16f, 6.5f, 100f, false); Card(FP(F17, ap[0], 2.78f, ap[1]), 1.3f, "FFE0C0", 0.5f); Cone(F17, ap[0], 2.8f, ap[1], 0.25f, 0.05f, 1.2f, "FFE0C0", 0.05f);
        var fx = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube); fx.name = "Fixture_ArrivalDown"; UnityEngine.Object.DestroyImmediate(fx.GetComponent<UnityEngine.Collider>()); fx.transform.SetParent(grp, false); fx.transform.position = FP(F17, ap[0], 2.83f, ap[1]); fx.transform.rotation = floorRot; fx.transform.localScale = new UnityEngine.Vector3(0.6f, 0.03f, 0.6f);
        var fr = fx.GetComponent<UnityEngine.MeshRenderer>(); fr.sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("M_Lift_Light t:Material")[0])); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; } }
// ---- Noah's room ----
if (Use("Floor17/Apartment_17F01/VisualPass_NoahRoom", "Atmos_1115", "Noah")) {
    for (int i = 0; i < 7; i++) { float y = 1.0f + i * 0.2f; Shaft(FP(F17, 1.9f, y, -1.9f), FP(F17, 1.9f, y, 1.4f), FP(F17, -1.4f, y - 1.6f, -1.9f), FP(F17, -1.4f, y - 1.6f, 1.4f), "7F9BFF", 0.16f); }
    Card(FP(F17, 0.67f, 1.0f, 1.53f), 1.6f, "FFB060", 0.6f); }
// ---- 17F03 ----
LSet("Light_BlindStripes", 75f);
if (Use("Floor17/Apartment_17F03/VisualPass_17F03", "Atmos_1115", "F03")) {
    TL("Light_UnitScreen", FP(F17, -14.6f, 1.05f, -3.3f), UnityEngine.Vector3.zero, "CFEFFF", 1.2f, 3.2f, 0f, false); Card(FP(F17, -14.68f, 1.0f, -3.29f), 0.9f, "BFE8FF", 0.35f);
    Card(FP(F17, -17.7f, 1.25f, -9.6f), 1.2f, "FFCF9C", 0.6f); Card(FP(F17, -15.2f, 0.95f, -12.5f), 1.2f, "FFC890", 0.6f);
    for (int i = 0; i < 7; i++) { float y = 1.1f + i * 0.2f; Shaft(FP(F17, -18.15f, y, -5.4f), FP(F17, -18.15f, y, -2.7f), FP(F17, -15.6f, y - 0.8f, -4.7f), FP(F17, -15.6f, y - 0.8f, -2.0f), "8FA8FF", 0.08f); } }
// ---- 17F04 ----
// the orange desk lamp on the teal wall read as olive; a pinker lamp keeps the wall neutral
LCol("Light_LilyDeskWarm", "FF9C8C"); LCol("Light_LilyDesk", "FFB8A0");
if (Use("Floor17/Apartment_17F04/VisualPass_17F04", "Atmos_1115", "F04")) {
    Card(FP(F17, -3.10f, 1.05f, -32.30f), 1.1f, "FFB060", 0.5f); }
if (grp != null) FlushShafts();
UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
bool saved = UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.AppendLine("saved=" + saved);
return sb.ToString();
