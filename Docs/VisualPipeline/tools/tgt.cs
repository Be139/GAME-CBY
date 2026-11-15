// Target-look preview, 2026-11-15: renders views with temporary changes (post volume, fog, lights, glow cards, light shafts) and restores everything. Nothing is saved.
// __VIEWS__ = name|x,y,z|lx,ly,lz|fov|post ; world coordinates, filled in by tgt.sh. Per-run changes go where the MODS marker is.
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/target/out";
System.IO.Directory.CreateDirectory(outDir);
int W = __W__, H = __H__; string tag = "__TAG__";
var list = "__VIEWS__".Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
var temps = new System.Collections.Generic.List<UnityEngine.Object>();
var undo = new System.Collections.Generic.List<System.Action>();
var cards = new System.Collections.Generic.List<UnityEngine.Transform>();
var log = new System.Text.StringBuilder();
System.Func<string, UnityEngine.Color> Hex = s => { UnityEngine.Color c; UnityEngine.ColorUtility.TryParseHtmlString("#" + s, out c); return c; };
System.Func<float, float, float, float, UnityEngine.Vector3> FP = (fy, u, y, v) => new UnityEngine.Vector3(-2312f + 0.93106f * u - 0.36488f * v, fy + y, 595.6f + 0.36488f * u + 0.93106f * v);
System.Func<string, UnityEngine.GameObject> NewGO = n => { var g = new UnityEngine.GameObject("__tgt_" + n); g.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(g); return g; };
// temporary lights: point (spot = 0) or spot aimed at a point
System.Func<UnityEngine.Vector3, UnityEngine.Vector3, string, float, float, float, bool, UnityEngine.Light> TL = (pos, look, hex, inten, range, spot, shadow) => {
    var g = NewGO("light"); g.transform.position = pos; var l = g.AddComponent<UnityEngine.Light>();
    if (spot > 0f) { l.type = UnityEngine.LightType.Spot; l.spotAngle = spot; l.innerSpotAngle = spot * 0.55f; g.transform.LookAt(look); } else l.type = UnityEngine.LightType.Point;
    l.color = Hex(hex); l.intensity = inten; l.range = range; l.shadows = shadow ? UnityEngine.LightShadows.Soft : UnityEngine.LightShadows.None; l.lightmapBakeType = UnityEngine.LightmapBakeType.Realtime; return l; };
// additive textures: a round glow and a shaft that fades along its length
var glowTex = new UnityEngine.Texture2D(64, 64, UnityEngine.TextureFormat.RGBA32, false); temps.Add(glowTex);
for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float d = UnityEngine.Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f)) / 31.5f; float a = UnityEngine.Mathf.Clamp01(1f - d); a = a * a * a; glowTex.SetPixel(x, y, new UnityEngine.Color(1f, 1f, 1f, a)); }
glowTex.Apply(); glowTex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
var shaftTex = new UnityEngine.Texture2D(64, 64, UnityEngine.TextureFormat.RGBA32, false); temps.Add(shaftTex);
for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float ex = 1f - UnityEngine.Mathf.Abs(x - 31.5f) / 31.5f; ex = UnityEngine.Mathf.SmoothStep(0f, 1f, ex * 2.2f); float fy2 = 1f - y / 63f; float a = ex * fy2 * fy2 * UnityEngine.Mathf.SmoothStep(0f, 1f, y / 6f); shaftTex.SetPixel(x, y, new UnityEngine.Color(1f, 1f, 1f, a)); }
shaftTex.Apply(); shaftTex.wrapMode = UnityEngine.TextureWrapMode.Clamp;
System.Func<UnityEngine.Texture2D, string, float, UnityEngine.Material> AddMat = (t, hex, inten) => {
    var m = new UnityEngine.Material(UnityEngine.Shader.Find("Universal Render Pipeline/Unlit")); temps.Add(m);
    m.SetTexture("_BaseMap", t); var c = Hex(hex) * inten; c.a = 1f; m.SetColor("_BaseColor", c);
    m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3100; return m; };
System.Func<UnityEngine.Vector3[], UnityEngine.Mesh> QuadMesh = p => { var me = new UnityEngine.Mesh(); temps.Add(me); me.vertices = p; me.uv = new[] { new UnityEngine.Vector2(0, 0), new UnityEngine.Vector2(1, 0), new UnityEngine.Vector2(1, 1), new UnityEngine.Vector2(0, 1) }; me.triangles = new[] { 0, 1, 2, 0, 2, 3 }; me.RecalculateBounds(); return me; };
// glow card: a camera-facing soft disc at a lamp
System.Action<UnityEngine.Vector3, float, string, float> Card = (pos, size, hex, inten) => {
    var g = NewGO("card"); g.transform.position = pos; float s = size * 0.5f;
    g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = QuadMesh(new[] { new UnityEngine.Vector3(-s, -s, 0), new UnityEngine.Vector3(s, -s, 0), new UnityEngine.Vector3(s, s, 0), new UnityEngine.Vector3(-s, s, 0) });
    var r = g.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = AddMat(glowTex, hex, inten); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cards.Add(g.transform); };
// light shaft: a quad from the opening edge (a0,a1) to where it lands (b0,b1), bright at the opening
System.Action<UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, UnityEngine.Vector3, string, float> Shaft = (a0, a1, b0, b1, hex, inten) => {
    var g = NewGO("shaft"); g.AddComponent<UnityEngine.MeshFilter>().sharedMesh = QuadMesh(new[] { a0, a1, b1, b0 });
    var r = g.AddComponent<UnityEngine.MeshRenderer>(); r.sharedMaterial = AddMat(shaftTex, hex, inten); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; };
// post: one global volume above the scene's own
var volGo = NewGO("volume"); var vol = volGo.AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.priority = 100f;
var prof = UnityEngine.ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); temps.Add(prof); vol.sharedProfile = prof;
System.Action<float, float, float> Bloom = (inten, thr, scatter) => { var b = prof.Add<UnityEngine.Rendering.Universal.Bloom>(true); b.intensity.Override(inten); b.threshold.Override(thr); b.scatter.Override(scatter); };
System.Action<float, float> Vig = (inten, smooth) => { var b = prof.Add<UnityEngine.Rendering.Universal.Vignette>(true); b.intensity.Override(inten); b.smoothness.Override(smooth); };
System.Action<float, float, float> Grade = (exp, con, sat) => { var b = prof.Add<UnityEngine.Rendering.Universal.ColorAdjustments>(true); b.postExposure.Override(exp); b.contrast.Override(con); b.saturation.Override(sat); };
System.Action<int> Tone = m => { var b = prof.Add<UnityEngine.Rendering.Universal.Tonemapping>(true); b.mode.Override((UnityEngine.Rendering.Universal.TonemappingMode)m); };
System.Action<string, string, float> Split = (sh, hi, bal) => { var b = prof.Add<UnityEngine.Rendering.Universal.SplitToning>(true); b.shadows.Override(Hex(sh)); b.highlights.Override(Hex(hi)); b.balance.Override(bal); };
System.Action<float, float> Wb = (temp, tint) => { var b = prof.Add<UnityEngine.Rendering.Universal.WhiteBalance>(true); b.temperature.Override(temp); b.tint.Override(tint); };
System.Action<float> Grain = v => { var b = prof.Add<UnityEngine.Rendering.Universal.FilmGrain>(true); b.intensity.Override(v); b.response.Override(0.8f); };
System.Action<float, float, float> Dof = (focus, focal, aperture) => { var b = prof.Add<UnityEngine.Rendering.Universal.DepthOfField>(true); b.mode.Override(UnityEngine.Rendering.Universal.DepthOfFieldMode.Bokeh); b.focusDistance.Override(focus); b.focalLength.Override(focal); b.aperture.Override(aperture); };
System.Action<string, float> Fog = (hex, density) => { bool f0 = UnityEngine.RenderSettings.fog; var c0 = UnityEngine.RenderSettings.fogColor; float d0 = UnityEngine.RenderSettings.fogDensity; var m0 = UnityEngine.RenderSettings.fogMode;
    undo.Add(() => { UnityEngine.RenderSettings.fog = f0; UnityEngine.RenderSettings.fogColor = c0; UnityEngine.RenderSettings.fogDensity = d0; UnityEngine.RenderSettings.fogMode = m0; });
    UnityEngine.RenderSettings.fog = true; UnityEngine.RenderSettings.fogMode = UnityEngine.FogMode.ExponentialSquared; UnityEngine.RenderSettings.fogColor = Hex(hex); UnityEngine.RenderSettings.fogDensity = density; };
System.Action<float, float, string, float> Sun = (pitch, yaw, hex, inten) => { var s = UnityEngine.RenderSettings.sun; if (s == null) return; var r0 = s.transform.rotation; var c0 = s.color; float i0 = s.intensity;
    undo.Add(() => { s.transform.rotation = r0; s.color = c0; s.intensity = i0; }); s.transform.rotation = UnityEngine.Quaternion.Euler(pitch, yaw, 0f); s.color = Hex(hex); s.intensity = inten; };
// existing lights and objects by name: scale intensity, or switch off
System.Action<string, float> LScale = (name, k) => { int n = 0; foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>()) if (l.name.Contains(name)) { var ll = l; float i0 = l.intensity; undo.Add(() => { ll.intensity = i0; }); l.intensity = i0 * k; n++; } log.Append(name + "x" + n + " "); };
System.Action<string, bool> Show = (path, on) => { var go = UnityEngine.GameObject.Find(path); if (go == null) { log.Append("missing " + path + " "); return; } bool a0 = go.activeSelf; undo.Add(() => { go.SetActive(a0); }); go.SetActive(on); };
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
if (!tag.Contains("actors")) foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 8;
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGB24, false);
var camGo = NewGO("cam");
try {
//MODS
    var cam = camGo.AddComponent<UnityEngine.Camera>();
    var acd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
    acd.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; acd.volumeLayerMask = 1;
    cam.nearClipPlane = 0.03f; cam.farClipPlane = 3000f; cam.allowHDR = true; cam.targetTexture = rt;
    if (prof.components.Count == 0) vol.enabled = false;
    foreach (var e in list) {
        var f = e.Split('|'); var a = f[1].Split(','); var b = f[2].Split(',');
        System.Func<string[], UnityEngine.Vector3> v3 = s => new UnityEngine.Vector3(float.Parse(s[0]), float.Parse(s[1]), float.Parse(s[2]));
        camGo.transform.position = v3(a); camGo.transform.LookAt(v3(b)); cam.fieldOfView = float.Parse(f[3]); acd.renderPostProcessing = f[4] == "1";
        foreach (var c in cards) c.rotation = camGo.transform.rotation;
        cam.Render();
        var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev;
        System.IO.File.WriteAllBytes(outDir + "/" + f[0] + "_" + tag + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 92));
    }
} finally {
    for (int i = undo.Count - 1; i >= 0; i--) undo[i]();
    foreach (var r in hidden) r.enabled = true;
    rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
    foreach (var o in temps) if (o != null) UnityEngine.Object.DestroyImmediate(o);
}
return "rendered " + list.Length + " " + tag + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty + " " + log;
