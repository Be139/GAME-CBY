// 2026-11-15 look pass on top of atmos_1115.cs: the choices that give the image a bias rather than a neutral render. Safe to run again (absolute values, groups rebuilt).
//   sky      painted three-band dusk sky with a sunset glow (HEARTH/SkyGradient), set on RenderSettings and on the dusk controller; fog follows the horizon colour
//   grade    blue shadows / amber highlights, more contrast, light grain
//   renderer Forward+ so every lamp in a room counts (Forward dropped lights past eight per object)
//   shapes   <space root>/Shapes_1115: cool shadow-casting lights outside the openings, so window frames, columns and trees draw hard shapes on floors
//   surfaces lobby floor loses its speckle texture; lobby glass stops casting shadows; tree up-lights calmer
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
const string Dir = "Assets/Art/Generated/Rooms/shared/atmos";
float F17 = 111.68f, FG = 0.2f;
System.Func<string, UnityEngine.Color> Hex = s => { UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + s, out c); return c; };
System.Func<float, float, float, float, UnityEngine.Vector3> FP = (fy, u, y, v) => new UnityEngine.Vector3(-2312f + 0.93106f * u - 0.36488f * v, fy + y, 595.6f + 0.36488f * u + 0.93106f * v);
// ---- sky and fog ----
var skySh = UnityEngine.Shader.Find("HEARTH/SkyGradient"); if (skySh == null) return "sky shader not found";
var skyPath = Dir + "/M_Sky_Dusk1115.mat"; var sky = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(skyPath);
if (sky == null) { sky = new UnityEngine.Material(skySh); UnityEditor.AssetDatabase.CreateAsset(sky, skyPath); }
sky.shader = skySh; sky.SetColor("_Top", Hex("0A1030")); sky.SetColor("_Mid", Hex("28306E")); sky.SetColor("_Horizon", Hex("8E6EA6")); var glow = Hex("FF8E52"); glow.a = 0.9f; sky.SetColor("_Glow", glow); sky.SetColor("_Ground", Hex("141423"));
sky.SetFloat("_MidHeight", 0.28f); sky.SetFloat("_HorizonHeight", 0.09f); sky.SetFloat("_GlowWidth", 2.2f); sky.SetFloat("_GlowHeight", 0.16f); sky.SetFloat("_Exposure", 1f);
var sun = UnityEngine.RenderSettings.sun; if (sun != null) { var toSun = -sun.transform.forward; sky.SetVector("_GlowDir", new UnityEngine.Vector4(toSun.x, 0f, toSun.z, 0f)); }
UnityEditor.EditorUtility.SetDirty(sky);
var fogCol = Hex("5C60A0");
foreach (var c in UnityEngine.Object.FindObjectsOfType<CityDuskLightingPresetController>(true)) { var so = new UnityEditor.SerializedObject(c); so.FindProperty("duskSkybox").objectReferenceValue = sky; so.FindProperty("fogColor").colorValue = fogCol; so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(c); }
UnityEngine.RenderSettings.skybox = sky; UnityEngine.RenderSettings.fogColor = fogCol; sb.AppendLine("sky and fog set");
// ---- grade ----
UnityEngine.Rendering.Volume vol = null; foreach (var v in UnityEngine.Object.FindObjectsOfType<UnityEngine.Rendering.Volume>(true)) if (v.name == "Global Volume_Dusk") vol = v;
if (vol != null) { var prof = vol.sharedProfile;
    UnityEngine.Rendering.Universal.ColorAdjustments ca; if (!prof.TryGet(out ca)) ca = prof.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); ca.postExposure.Override(0.62f); ca.contrast.Override(20f); ca.saturation.Override(10f);
    UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights smh; if (!prof.TryGet(out smh)) smh = prof.Add<UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights>(true); smh.active = true;
    smh.shadows.Override(new UnityEngine.Vector4(0.88f, 0.96f, 1.14f, -0.03f)); smh.midtones.Override(new UnityEngine.Vector4(1f, 1f, 1f, 0f)); smh.highlights.Override(new UnityEngine.Vector4(1.10f, 1.0f, 0.88f, 0f));
    UnityEngine.Rendering.Universal.SplitToning st; if (prof.TryGet(out st)) { st.highlights.Override(new UnityEngine.Color(0.60f, 0.52f, 0.44f)); st.balance.Override(-20f); }
    UnityEngine.Rendering.Universal.FilmGrain fg; if (!prof.TryGet(out fg)) fg = prof.Add<UnityEngine.Rendering.Universal.FilmGrain>(true); fg.active = true; fg.type.Override(UnityEngine.Rendering.Universal.FilmGrainLookup.Thin1); fg.intensity.Override(0.16f); fg.response.Override(0.8f);
    UnityEditor.EditorUtility.SetDirty(prof); sb.AppendLine("grade set"); }
// ---- renderer: Forward+ ----
var rd = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/URP-HighFidelity-Renderer.asset");
if (rd != null) { rd.renderingMode = UnityEngine.Rendering.Universal.RenderingMode.ForwardPlus; UnityEditor.EditorUtility.SetDirty(rd); sb.AppendLine("renderer " + rd.renderingMode); }
// ---- surfaces ----
var terr = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(UnityEditor.AssetDatabase.GUIDToAssetPath(UnityEditor.AssetDatabase.FindAssets("M_Lobby_Terrazzo t:Material")[0]));
if (terr != null) { terr.SetTexture("_BaseMap", null); terr.SetColor("_BaseColor", Hex("8E8C90")); terr.SetFloat("_Smoothness", 0.62f); UnityEditor.EditorUtility.SetDirty(terr); sb.AppendLine("lobby floor flat"); }
int ng = 0; foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.MeshRenderer>()) { var m = r.sharedMaterial; if (m == null || !m.name.Contains("Translucent_Glass")) continue; var d = r.bounds.center - new UnityEngine.Vector3(-2312f, 0f, 595.6f); if (new UnityEngine.Vector2(d.x, d.z).magnitude > 70f || r.bounds.center.y > 30f) continue;
    if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; UnityEditor.EditorUtility.SetDirty(r); ng++; } }
sb.AppendLine("lobby glass shadow off x" + ng);
int nt = 0; foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) if (l.name.StartsWith("Light_Tree_")) { l.intensity = 14f; UnityEditor.EditorUtility.SetDirty(l); nt++; } sb.AppendLine("tree lights " + nt);
// ---- shapes: shadow-casting lights outside the openings ----
System.Func<string, UnityEngine.Transform> Grp = parentPath => { var p = UnityEngine.GameObject.Find(parentPath); if (p == null) { sb.AppendLine("missing " + parentPath); return null; }
    var old = p.transform.Find("Shapes_1115"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); var g = new UnityEngine.GameObject("Shapes_1115"); g.transform.SetParent(p.transform, false); g.transform.position = UnityEngine.Vector3.zero; g.transform.rotation = UnityEngine.Quaternion.identity; return g.transform; };
System.Action<UnityEngine.Transform, string, UnityEngine.Vector3, UnityEngine.Vector3, string, float, float, float> Spot = (g, name, pos, look, hex, inten, range, angle) => { if (g == null) return;
    var o = new UnityEngine.GameObject(name); o.transform.SetParent(g, false); o.transform.position = pos; o.transform.LookAt(look); var l = o.AddComponent<UnityEngine.Light>(); l.type = UnityEngine.LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.8f;
    l.color = Hex(hex); l.intensity = inten; l.range = range; l.shadows = UnityEngine.LightShadows.Hard; l.shadowStrength = 1f; l.shadowBias = 0.02f; l.shadowNormalBias = 0.2f; l.shadowNearPlane = 0.5f; l.lightmapBakeType = UnityEngine.LightmapBakeType.Realtime;
    var ad = o.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>(); };
var gl = Grp("Lobby/VisualPass_Lobby");
Spot(gl, "Shape_EastGlass", FP(FG, 35f, 10f, 4f), FP(FG, 8f, 0f, 13f), "8FA8FF", 210f, 60f, 62f);
Spot(gl, "Shape_NorthGlass", FP(FG, 16f, 10f, 42f), FP(FG, 8f, 0f, 18f), "8FA8FF", 170f, 55f, 62f);
var gc = Grp("Floor17/VisualPass_Corridor");
Spot(gc, "Shape_SouthHall", FP(F17, -13f, 2.9f, -24.2f), FP(F17, -8f, 0f, -18.5f), "9AA2FF", 42f, 14f, 86f);
var g2 = Grp("Floor17/Apartment_17F02/VisualPass_17F02");
Spot(g2, "Shape_LivingWindow", FP(F17, 1.6f, 2.6f, -13.6f), FP(F17, -4f, 0f, -13.2f), "8FA6FF", 30f, 10f, 82f);
var g4 = Grp("Floor17/Apartment_17F04/VisualPass_17F04");
Spot(g4, "Shape_BalconyBillboard", FP(F17, -6.6f, 2.3f, -35.2f), FP(F17, -5.6f, 0f, -30.5f), "D878CC", 10f, 10f, 80f);
// ---- one grade per space (colour script): global volumes weighted by camera position, see HearthSpaceGrade ----
{ var gp = UnityEngine.GameObject.Find("Gameplay"); var oldG = gp.transform.Find("SpaceGrades_1115"); if (oldG != null) UnityEngine.Object.DestroyImmediate(oldG.gameObject);
  var gr = new UnityEngine.GameObject("SpaceGrades_1115"); gr.transform.SetParent(gp.transform, false); System.IO.Directory.CreateDirectory("Assets/Settings/SpaceGrades_1115"); UnityEditor.AssetDatabase.Refresh();
  // name, floorY, centre u,y,v, size u,y,v, filter, saturation, contrast, exposure, temperature (the last four are offsets from the base grade)
  var zones = new object[][] {
    new object[] { "Lobby", FG, 3f, 8f, 12f, 52f, 20f, 48f, "FFEBD6", 0f, 0f, -0.12f, 8f },
    new object[] { "Halls17F", F17, -8.5f, 1.5f, -8f, 22f, 3.4f, 36f, "D6E6FF", 0f, 4f, 0.1f, -4f },
    new object[] { "NoahRoom", F17, 0f, 1.5f, 0f, 5.6f, 3.2f, 5.4f, "D6CEFF", 12f, 0f, 0f, -4f },
    new object[] { "F01Living", F17, -3.6f, 1.5f, 3.9f, 6.6f, 3.2f, 5.2f, "FFF1DE", -6f, -6f, 0.25f, 14f },
    new object[] { "F02", F17, -2.2f, 1.5f, -11.3f, 9.2f, 3.2f, 11.6f, "C8DDEC", -18f, 4f, 0f, -12f },
    new object[] { "F03", F17, -14.2f, 1.5f, -7.6f, 9.4f, 3.2f, 12.6f, "D2E8DC", -4f, 8f, 0f, -2f },
    new object[] { "F04", F17, -3.4f, 1.5f, -30.6f, 13f, 3.2f, 11.4f, "F4D6F2", 8f, 2f, 0f, 2f } };
  foreach (var z in zones) { var g = new UnityEngine.GameObject("Grade_" + (string)z[0]); g.transform.SetParent(gr.transform, false); g.transform.position = FP((float)z[1], (float)z[2], (float)z[3], (float)z[4]); g.transform.rotation = UnityEngine.Quaternion.Euler(0f, -21.4f, 0f);
    var pp = "Assets/Settings/SpaceGrades_1115/Grade_" + (string)z[0] + ".asset"; var prof = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(pp); if (prof == null) { prof = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); UnityEditor.AssetDatabase.CreateAsset(prof, pp); }
    UnityEngine.Rendering.Universal.ColorAdjustments ca; if (!prof.TryGet(out ca)) { ca = prof.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); UnityEditor.AssetDatabase.AddObjectToAsset(ca, prof); }
    ca.colorFilter.Override(Hex((string)z[8])); ca.saturation.Override(10f + (float)z[9]); ca.contrast.Override(20f + (float)z[10]); ca.postExposure.Override(0.62f + (float)z[11]);
    UnityEngine.Rendering.Universal.WhiteBalance wb; if (!prof.TryGet(out wb)) { wb = prof.Add<UnityEngine.Rendering.Universal.WhiteBalance>(true); UnityEditor.AssetDatabase.AddObjectToAsset(wb, prof); } wb.temperature.Override((float)z[12]); wb.tint.Override(0f);
    UnityEditor.EditorUtility.SetDirty(prof);
    var v = g.AddComponent<UnityEngine.Rendering.Volume>(); v.isGlobal = true; v.priority = 20f; v.weight = 0f; v.sharedProfile = prof;
    g.AddComponent<HearthSpaceGrade>().Configure(new UnityEngine.Vector3((float)z[5], (float)z[6], (float)z[7]), 1.4f, 1f); }
  sb.AppendLine("space grades " + zones.Length); }
// ---- matte pass: generated room materials lose their normal maps and gloss, so surfaces read as flat colour under the light shapes ----
{ int nm = 0; foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Generated/Rooms", "Assets/Art/Generated/NoahRoom" })) { var mp = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); if (mp.Contains("/atmos/") || mp.Contains("/street/") || mp.Contains("/city/")) continue;
    var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(mp); if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit") continue; var low = m.name.ToLower();
    if (low.Contains("glass") || low.Contains("mirror") || low.Contains("screen") || low.Contains("metal") || low.Contains("brass") || low.Contains("steel") || low.Contains("terrazzo") || low.Contains("light") || low.Contains("lamp") || (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) || m.IsKeywordEnabled("_EMISSION")) continue;
    bool changed = false; if (m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null) { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); changed = true; }
    if (m.HasProperty("_Smoothness") && m.GetFloat("_Smoothness") > 0.18f) { m.SetFloat("_Smoothness", 0.18f); changed = true; }
    if (m.HasProperty("_MetallicGlossMap") && m.GetTexture("_MetallicGlossMap") != null) { m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); changed = true; }
    if (changed) { UnityEditor.EditorUtility.SetDirty(m); nm++; } }
  sb.AppendLine("matte materials " + nm); }
// ---- lift: the blank mirror becomes a HEARTH screen ----
{ var mir = UnityEngine.GameObject.Find("Lobby/VisualPass_Elevator/Shell/Lift_Mirror"); var adTex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>("Assets/Art/Environment/Billboards/HEARTH_1107/bb_quiet.png");
  if (mir != null && adTex != null) { var ap = Dir + "/M_Lift_AdScreen.mat"; var am = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(ap); if (am == null) { am = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); UnityEditor.AssetDatabase.CreateAsset(am, ap); }
    am.SetTexture("_BaseMap", adTex); am.SetTextureScale("_BaseMap", new UnityEngine.Vector2(-1f, -1f)); am.SetTextureOffset("_BaseMap", new UnityEngine.Vector2(1f, 1f)); am.SetColor("_BaseColor", new UnityEngine.Color(0.8f, 0.8f, 0.8f, 1f)); UnityEditor.EditorUtility.SetDirty(am); var mr = mir.GetComponent<UnityEngine.MeshRenderer>(); mr.sharedMaterial = am; UnityEditor.EditorUtility.SetDirty(mr); sb.AppendLine("lift screen set"); } else sb.AppendLine("lift mirror or ad texture missing"); }
// ---- lobby advertising screen: its HDR brightness (2.6) burned out under bloom when the video plays ----
foreach (var c in UnityEngine.Object.FindObjectsOfType<CityBillboardContentController>(true)) { if (c.name != "AdvertisingScreen_HDR") continue; var cso = new UnityEditor.SerializedObject(c); cso.FindProperty("imageBrightness").floatValue = 1.0f; cso.FindProperty("videoBrightness").floatValue = 1.0f; cso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(c); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(c); sb.AppendLine("lobby screen brightness 1.0"); }
// ---- lift cabin 14% taller (2.57 m ceiling felt low from Mia's eye height); done once, marked by a child object ----
{ var lift = UnityEngine.GameObject.Find("Lobby/VisualPass_Elevator"); if (lift != null && lift.transform.Find("__LiftRaised_114") == null) { int n = 0; float baseY = 0.2f;
    foreach (var r in lift.GetComponentsInChildren<UnityEngine.MeshRenderer>(true)) { if (!r.name.StartsWith("Lift_")) continue; var t = r.transform; var p = t.position; p.y = baseY + (p.y - baseY) * 1.14f; t.position = p; var sc = t.localScale; sc.y *= 1.14f; t.localScale = sc; UnityEditor.EditorUtility.SetDirty(t); n++; }
    foreach (var l in lift.GetComponentsInChildren<UnityEngine.Light>(true)) if (l.name.StartsWith("Bake_Lift")) { var p = l.transform.position; p.y = baseY + (p.y - baseY) * 1.14f; l.transform.position = p; }
    var mark = new UnityEngine.GameObject("__LiftRaised_114"); mark.transform.SetParent(lift.transform, false); sb.AppendLine("lift raised, parts " + n); } }
UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
