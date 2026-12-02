// 2026-12-01 atmosphere layer (Virginia / Firewatch direction). Re-runnable: writes absolute values, rebuilds only its own objects.
//   1. Adds HearthAtmosphereFeature to every URP renderer used by the pipeline asset (sky/fog parameters + stylised fog pass).
//   2. Turns Unity's built-in fog off (DuskLighting controller + RenderSettings); the stylised fog replaces it.
//   3. Global look on SampleSceneProfile_Dusk: bloom, vignette, film grain, chromatic aberration, warm/cool shadows-highlights,
//      distance atmosphere (HearthAtmosphereFog) and the painted sky with stars and cloud streaks (HearthAtmosphereSky).
//   4. Per-space air, bloom and shadow tint on the existing Grade_* profiles (HearthSpaceGrade boxes blend them at doorways).
//   5. Machine-vision look for the companion robot camera (Look_MachineVision, HearthCameraAtmosphere).
//   6. Gameplay/Atmosphere_1201 with HearthAtmosphereDirector (one switch per layer).
//   7. Light shaft and glow card materials: soft edges against surfaces, drifting dust density (dust mote particles were removed on 2026-12-01).
// Values are tuned in tools/atmos_1201_values.cs (appended before this file by the runner) so tuning passes do not edit the setup code.
var sb = new System.Text.StringBuilder();
System.Func<UnityEngine.Transform, string> P = null;
P = t => t.parent == null ? t.name : P(t.parent) + "/" + t.name;
System.Func<float, float, float, UnityEngine.Color> C = (r, g, b) => new UnityEngine.Color(r, g, b, 1f);
System.Func<UnityEngine.Rendering.VolumeProfile, System.Type, UnityEngine.Rendering.VolumeComponent> Comp = (p, t) => {
    foreach (var c in p.components) if (c != null && c.GetType() == t) { c.active = true; return c; }
    var nc = p.Add(t, false); UnityEditor.AssetDatabase.AddObjectToAsset(nc, p); return nc;
};

// ---------- 1. renderer feature ----------
var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
var pso = new UnityEditor.SerializedObject(pipeline);
var rdl = pso.FindProperty("m_RendererDataList");
var fogShader = UnityEngine.Shader.Find("Hidden/HEARTH/AtmosphereFog");
for (int i = 0; i < rdl.arraySize; i++) {
    var rd = rdl.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.Rendering.Universal.ScriptableRendererData;
    if (rd == null) continue;
    HearthAtmosphereFeature feat = null;
    foreach (var f in rd.rendererFeatures) if (f is HearthAtmosphereFeature) feat = (HearthAtmosphereFeature)f;
    if (feat == null) {
        feat = UnityEngine.ScriptableObject.CreateInstance<HearthAtmosphereFeature>();
        feat.name = "HearthAtmosphere";
        UnityEditor.AssetDatabase.AddObjectToAsset(feat, rd);
        string guid; long localId;
        UnityEditor.AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out guid, out localId);
        var rso = new UnityEditor.SerializedObject(rd);
        var feats = rso.FindProperty("m_RendererFeatures"); feats.arraySize++; feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = feat;
        var map = rso.FindProperty("m_RendererFeatureMap"); map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = localId;
        rso.ApplyModifiedPropertiesWithoutUndo();
        sb.AppendLine("feature added to " + rd.name);
    }
    var fso = new UnityEditor.SerializedObject(feat);
    fso.FindProperty("fogShader").objectReferenceValue = fogShader;
    fso.ApplyModifiedPropertiesWithoutUndo();
    feat.SetActive(true);
    UnityEditor.EditorUtility.SetDirty(feat); UnityEditor.EditorUtility.SetDirty(rd);
    rd.SetDirty();
}

// ---------- 2. built-in fog off ----------
foreach (var dusk in UnityEngine.Object.FindObjectsOfType<CityDuskLightingPresetController>(true)) {
    var dso = new UnityEditor.SerializedObject(dusk);
    dso.FindProperty("fogEnabled").boolValue = false;
    dso.ApplyModifiedPropertiesWithoutUndo();
}
UnityEngine.RenderSettings.fog = false;

// ---------- 3. global look ----------
var baseP = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>("Assets/Settings/SampleSceneProfile_Dusk.asset");
{
    var tm = (UnityEngine.Rendering.Universal.Tonemapping)Comp(baseP, typeof(UnityEngine.Rendering.Universal.Tonemapping));
    tm.mode.Override(UnityEngine.Rendering.Universal.TonemappingMode.Neutral);
    var ca = (UnityEngine.Rendering.Universal.ColorAdjustments)Comp(baseP, typeof(UnityEngine.Rendering.Universal.ColorAdjustments));
    ca.postExposure.Override(V_BaseExposure); ca.contrast.Override(V_BaseContrast); ca.saturation.Override(V_BaseSaturation);
    var st = (UnityEngine.Rendering.Universal.SplitToning)Comp(baseP, typeof(UnityEngine.Rendering.Universal.SplitToning));
    st.shadows.Override(V_SplitShadows); st.highlights.Override(V_SplitHighlights); st.balance.Override(V_SplitBalance);
    var smh = (UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights)Comp(baseP, typeof(UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights));
    smh.shadows.Override(V_SmhShadows); smh.midtones.Override(new UnityEngine.Vector4(1f, 1f, 1f, 0f)); smh.highlights.Override(V_SmhHighlights);
    var bl = (UnityEngine.Rendering.Universal.Bloom)Comp(baseP, typeof(UnityEngine.Rendering.Universal.Bloom));
    bl.threshold.Override(V_BloomThreshold); bl.intensity.Override(V_BloomIntensity); bl.scatter.Override(V_BloomScatter); bl.tint.Override(V_BloomTint); bl.highQualityFiltering.Override(true);
    var vg = (UnityEngine.Rendering.Universal.Vignette)Comp(baseP, typeof(UnityEngine.Rendering.Universal.Vignette));
    vg.intensity.Override(V_VignetteIntensity); vg.smoothness.Override(0.45f); vg.color.Override(V_VignetteColor);
    var gr = (UnityEngine.Rendering.Universal.FilmGrain)Comp(baseP, typeof(UnityEngine.Rendering.Universal.FilmGrain));
    gr.type.Override(UnityEngine.Rendering.Universal.FilmGrainLookup.Thin2); gr.intensity.Override(V_GrainIntensity); gr.response.Override(0.8f);
    var cab = (UnityEngine.Rendering.Universal.ChromaticAberration)Comp(baseP, typeof(UnityEngine.Rendering.Universal.ChromaticAberration));
    cab.intensity.Override(V_ChromaticAberration);
    var fog = (HearthAtmosphereFog)Comp(baseP, typeof(HearthAtmosphereFog));
    fog.airOpacity.Override(0f);
    fog.nearColor.Override(V_FogNear); fog.farColor.Override(V_FogFar); fog.farOpacity.Override(V_FogOpacity);
    fog.farStart.Override(V_FogStart); fog.farEnd.Override(V_FogEnd); fog.curve.Override(V_FogCurve);
    fog.heightBase.Override(0f); fog.heightFalloff.Override(V_FogHeightFalloff); fog.heightFloor.Override(V_FogHeightFloor); fog.skyBlend.Override(V_FogSkyBlend);
    fog.skyHaze.Override(V_SkyHaze); fog.hazeHeight.Override(V_HazeHeight);
    fog.glowColor.Override(V_GlowColor); fog.glowStrength.Override(V_GlowStrength); fog.glowPower.Override(V_GlowPower);
    var sky = (HearthAtmosphereSky)Comp(baseP, typeof(HearthAtmosphereSky));
    sky.zenith.Override(C(0.039f, 0.063f, 0.188f)); sky.mid.Override(C(0.157f, 0.188f, 0.431f)); sky.horizon.Override(C(0.557f, 0.431f, 0.651f)); sky.ground.Override(C(0.078f, 0.078f, 0.137f));
    sky.midHeight.Override(0.28f); sky.horizonHeight.Override(0.09f);
    sky.glow.Override(C(1f, 0.557f, 0.322f)); sky.glowAmount.Override(0.9f); sky.glowWidth.Override(2.2f); sky.glowHeight.Override(0.16f);
    sky.exposure.Override(1f); sky.stars.Override(V_SkyStars); sky.clouds.Override(V_SkyClouds); sky.cloudHeight.Override(V_CloudHeight);
    sky.cloudLit.Override(C(1f, 0.6f, 0.42f)); sky.cloudShade.Override(C(0.14f, 0.12f, 0.26f));
    UnityEditor.EditorUtility.SetDirty(baseP);
}

// ---------- 4. per-space air, bloom and shadow tint ----------
var spaceTable = V_Spaces; // name|air r,g,b|opacity|start|end|bloom intensity|bloom threshold|smh shadows x,y,z,w
foreach (var row in spaceTable.Split(';')) {
    if (string.IsNullOrWhiteSpace(row)) continue;
    var f = row.Split('|');
    UnityEngine.GameObject go = null;
    foreach (var g in UnityEngine.Object.FindObjectsOfType<HearthSpaceGrade>(true)) if (g.name == f[0]) go = g.gameObject;
    if (go == null) { sb.AppendLine("missing space " + f[0]); continue; }
    var prof = go.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile;
    System.Func<string, float[]> N = s => { var a = s.Split(','); var o = new float[a.Length]; for (int k = 0; k < a.Length; k++) o[k] = float.Parse(a[k], System.Globalization.CultureInfo.InvariantCulture); return o; };
    var air = N(f[1]); var sh = N(f[7]);
    var fog = (HearthAtmosphereFog)Comp(prof, typeof(HearthAtmosphereFog));
    fog.airColor.Override(C(air[0], air[1], air[2])); fog.airOpacity.Override(N(f[2])[0]); fog.airStart.Override(N(f[3])[0]); fog.airEnd.Override(N(f[4])[0]);
    var bl = (UnityEngine.Rendering.Universal.Bloom)Comp(prof, typeof(UnityEngine.Rendering.Universal.Bloom));
    bl.intensity.Override(N(f[5])[0]); bl.threshold.Override(N(f[6])[0]);
    var smh = (UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights)Comp(prof, typeof(UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights));
    smh.shadows.Override(new UnityEngine.Vector4(sh[0], sh[1], sh[2], sh[3]));
    UnityEditor.EditorUtility.SetDirty(prof);
    sb.AppendLine("space " + f[0] + " -> " + UnityEditor.AssetDatabase.GetAssetPath(prof));
}

foreach (var row in V_SpaceGrades.Split(';')) {
    if (string.IsNullOrWhiteSpace(row)) continue;
    var f = row.Split('|'); UnityEngine.GameObject go = null;
    foreach (var g in UnityEngine.Object.FindObjectsOfType<HearthSpaceGrade>(true)) if (g.name == f[0]) go = g.gameObject;
    if (go == null) continue;
    var prof = go.GetComponent<UnityEngine.Rendering.Volume>().sharedProfile; var inv = System.Globalization.CultureInfo.InvariantCulture;
    var c = f[1].Split(',');
    var ca = (UnityEngine.Rendering.Universal.ColorAdjustments)Comp(prof, typeof(UnityEngine.Rendering.Universal.ColorAdjustments));
    ca.colorFilter.Override(C(float.Parse(c[0], inv), float.Parse(c[1], inv), float.Parse(c[2], inv))); ca.saturation.Override(float.Parse(f[2], inv)); ca.contrast.Override(float.Parse(f[3], inv));
    UnityEditor.EditorUtility.SetDirty(prof); sb.AppendLine("grade " + f[0]);
}

// ---------- 5. machine vision for the companion robot camera ----------
var lookDir = "Assets/Settings/Atmosphere_1201";
if (!UnityEditor.AssetDatabase.IsValidFolder(lookDir)) UnityEditor.AssetDatabase.CreateFolder("Assets/Settings", "Atmosphere_1201");
var lookPath = lookDir + "/Look_MachineVision.asset";
var lookP = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(lookPath);
if (lookP == null) { lookP = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); UnityEditor.AssetDatabase.CreateAsset(lookP, lookPath); }
{
    var wb = (UnityEngine.Rendering.Universal.WhiteBalance)Comp(lookP, typeof(UnityEngine.Rendering.Universal.WhiteBalance));
    wb.temperature.Override(V_MvTemperature); wb.tint.Override(4f);
    var ca = (UnityEngine.Rendering.Universal.ColorAdjustments)Comp(lookP, typeof(UnityEngine.Rendering.Universal.ColorAdjustments));
    ca.saturation.Override(V_MvSaturation); ca.colorFilter.Override(C(0.9f, 0.96f, 1f));
    var smh = (UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights)Comp(lookP, typeof(UnityEngine.Rendering.Universal.ShadowsMidtonesHighlights));
    smh.shadows.Override(new UnityEngine.Vector4(0.93f, 1.02f, 1.14f, 0.02f));
    var gr = (UnityEngine.Rendering.Universal.FilmGrain)Comp(lookP, typeof(UnityEngine.Rendering.Universal.FilmGrain));
    gr.type.Override(UnityEngine.Rendering.Universal.FilmGrainLookup.Thin1); gr.intensity.Override(V_MvGrain); gr.response.Override(0.6f);
    var cab = (UnityEngine.Rendering.Universal.ChromaticAberration)Comp(lookP, typeof(UnityEngine.Rendering.Universal.ChromaticAberration));
    cab.intensity.Override(V_MvAberration);
    var vg = (UnityEngine.Rendering.Universal.Vignette)Comp(lookP, typeof(UnityEngine.Rendering.Universal.Vignette));
    vg.intensity.Override(0.4f); vg.color.Override(C(0f, 0.035f, 0.06f));
    var bl = (UnityEngine.Rendering.Universal.Bloom)Comp(lookP, typeof(UnityEngine.Rendering.Universal.Bloom));
    bl.scatter.Override(0.55f); bl.tint.Override(C(0.85f, 0.95f, 1f));
    UnityEditor.EditorUtility.SetDirty(lookP);
}

// ---------- 6. director and camera look in the scene ----------
var gameplay = UnityEngine.GameObject.Find("Gameplay");
var rootT = gameplay.transform.Find("Atmosphere_1201");
if (rootT == null) { var rg = new UnityEngine.GameObject("Atmosphere_1201"); rg.transform.SetParent(gameplay.transform, false); rootT = rg.transform; }
var director = rootT.GetComponent<HearthAtmosphereDirector>(); if (director == null) director = rootT.gameObject.AddComponent<HearthAtmosphereDirector>();
var mvT = rootT.Find("Look_MachineVision");
if (mvT == null) { var mg = new UnityEngine.GameObject("Look_MachineVision"); mg.transform.SetParent(rootT, false); mvT = mg.transform; }
var mvVol = mvT.GetComponent<UnityEngine.Rendering.Volume>(); if (mvVol == null) mvVol = mvT.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
mvVol.isGlobal = true; mvVol.priority = 30f; mvVol.sharedProfile = lookP;
var mvLook = mvT.GetComponent<HearthCameraAtmosphere>(); if (mvLook == null) mvLook = mvT.gameObject.AddComponent<HearthCameraAtmosphere>();
var robotCams = new System.Collections.Generic.List<UnityEngine.Camera>();
foreach (var cam in UnityEngine.Object.FindObjectsOfType<UnityEngine.Camera>(true)) if (P(cam.transform) == "Player/CompanionRig/ViewCamera") robotCams.Add(cam);
mvLook.Configure(robotCams.ToArray(), V_MvWeight);
sb.AppendLine("machine vision cameras=" + robotCams.Count);

// terminal pages stay crisp: no grain, no chromatic aberration, no fog on the terminal cameras
var termPath = lookDir + "/Look_TerminalScreen.asset";
var termP = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(termPath);
if (termP == null) { termP = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); UnityEditor.AssetDatabase.CreateAsset(termP, termPath); }
{
    var gr = (UnityEngine.Rendering.Universal.FilmGrain)Comp(termP, typeof(UnityEngine.Rendering.Universal.FilmGrain)); gr.intensity.Override(0f);
    var cab = (UnityEngine.Rendering.Universal.ChromaticAberration)Comp(termP, typeof(UnityEngine.Rendering.Universal.ChromaticAberration)); cab.intensity.Override(0f);
    var tfog = (HearthAtmosphereFog)Comp(termP, typeof(HearthAtmosphereFog)); tfog.airOpacity.Override(0f); tfog.farOpacity.Override(0f); tfog.skyHaze.Override(0f);
    UnityEditor.EditorUtility.SetDirty(termP);
}
var tT = rootT.Find("Look_TerminalScreen");
if (tT == null) { var tg = new UnityEngine.GameObject("Look_TerminalScreen"); tg.transform.SetParent(rootT, false); tT = tg.transform; }
var tVol = tT.GetComponent<UnityEngine.Rendering.Volume>(); if (tVol == null) tVol = tT.gameObject.AddComponent<UnityEngine.Rendering.Volume>();
tVol.isGlobal = true; tVol.priority = 40f; tVol.sharedProfile = termP;
var tLook = tT.GetComponent<HearthCameraAtmosphere>(); if (tLook == null) tLook = tT.gameObject.AddComponent<HearthCameraAtmosphere>();
var termCams = new System.Collections.Generic.List<UnityEngine.Camera>();
foreach (var term in UnityEngine.Object.FindObjectsOfType<HearthTvTerminalController>(true)) if (term.TerminalCamera != null && !termCams.Contains(term.TerminalCamera)) termCams.Add(term.TerminalCamera);
tLook.Configure(termCams.ToArray(), 1f);
sb.AppendLine("terminal cameras=" + termCams.Count);

// ---------- 7. effects: shaft and glow materials ----------
int shaftMats = 0, glowMats = 0;
var seen = new System.Collections.Generic.HashSet<UnityEngine.Material>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.Renderer>(true)) foreach (var m in r.sharedMaterials) {
    if (m == null || m.shader == null || !seen.Add(m)) continue;
    if (m.shader.name == "HEARTH/LightShaft") { m.SetFloat("_DepthFade", 0.35f); m.SetFloat("_Dust", V_ShaftDust); m.SetFloat("_DustScale", 2.2f); m.SetFloat("_DustSpeed", 0.12f); m.SetFloat("_Intensity", m.GetFloat("_Intensity")); UnityEditor.EditorUtility.SetDirty(m); shaftMats++; }
    else if (m.shader.name == "HEARTH/GlowCard") { m.SetFloat("_DepthFade", 0.15f); UnityEditor.EditorUtility.SetDirty(m); glowMats++; }
}
// Dust motes were tried on 2026-12-01 and removed at the user's request (the specks read as noise in the dark rooms).
// Re-running this script deletes any left-over Dust_* objects and empty Atmos_1201 groups.
int dustRemoved = 0;
foreach (var t in UnityEngine.Object.FindObjectsOfType<UnityEngine.Transform>(true)) {
    if (t == null || t.name != "Atmos_1201" || t.parent == null || t.parent.name == "Gameplay") continue;
    for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i); if (c.name.StartsWith("Dust_")) { UnityEngine.Object.DestroyImmediate(c.gameObject); dustRemoved++; } }
    if (t.childCount == 0) UnityEngine.Object.DestroyImmediate(t.gameObject);
}
sb.AppendLine("dust objects removed=" + dustRemoved);

UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.AppendLine("shaft materials=" + shaftMats + " glow materials=" + glowMats + " builtInFog=" + UnityEngine.RenderSettings.fog);
return sb.ToString();
