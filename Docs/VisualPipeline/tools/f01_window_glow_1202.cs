// 2026-12-02: the 17F01 living-room morning window becomes see-through light instead of a painted panel.
// F01_MorningWindow (shown only in the MorningReview stage by the lighting rule "早晨回顾柔光", and in edit mode) is turned
// from an opaque cube into a single-sided quad facing the room, drawn additively with a soft warm gradient
// (T_F01_MorningGlow.png, generated here). The balcony and city stay visible through it, bloom makes it glow,
// and from the balcony side it is invisible. Brightness: K below. Safe to run more than once.
// Previous version: f01_window_1201.cs (painted view T_F01_MorningView.png, now unused).
float K = 1.05f;                                                   // HDR brightness of the glow (bloom starts near 0.85)
var tint = new UnityEngine.Color(1.00f, 0.86f, 0.70f);            // warm morning light, same family as the beams (FFD9A8)
var texPath = "Assets/Art/Generated/Rooms/shared/T_F01_MorningGlow.png";
var matPath = "Assets/Art/Generated/Rooms/shared/M_F01_MorningGlass.mat";
var winPath = "Floor17/Apartment_17F01/VisualPass_17F01Living/Shell/F01_MorningWindow";

// 1. Gradient texture: brighter toward the top (sky), a broad soft bloom at the top centre, soft edges so the frame does not read as a sheet.
int W = 512, H = 256;
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
System.Func<float, float, float, float> smooth = (a, b, x) => { float t = UnityEngine.Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); };
var px = new UnityEngine.Color[W * H];
for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) {
    float u = (x + 0.5f) / W, v = (y + 0.5f) / H;
    float edge = smooth(0f, 0.10f, u) * smooth(0f, 0.10f, 1f - u) * smooth(0f, 0.05f, v) * smooth(0f, 0.04f, 1f - v);
    float vert = UnityEngine.Mathf.Lerp(0.10f, 0.62f, UnityEngine.Mathf.Pow(v, 1.6f));
    float hot = 0.45f * UnityEngine.Mathf.Exp(-((u - 0.47f) * (u - 0.47f) / (2f * 0.18f * 0.18f) + (v - 0.95f) * (v - 0.95f) / (2f * 0.22f * 0.22f)));
    float a = UnityEngine.Mathf.Clamp01((vert + hot) * edge);
    var top = new UnityEngine.Color(1.00f, 0.96f, 0.88f); var bottom = new UnityEngine.Color(1.00f, 0.80f, 0.64f);
    var c = UnityEngine.Color.Lerp(bottom, top, UnityEngine.Mathf.Clamp01(v + hot)); c.a = a;
    px[y * W + x] = c;
}
tex.SetPixels(px); tex.Apply();
System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
UnityEngine.Object.DestroyImmediate(tex);
UnityEditor.AssetDatabase.ImportAsset(texPath, UnityEditor.ImportAssetOptions.ForceUpdate);
var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
ti.sRGBTexture = true; ti.alphaIsTransparency = true; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.mipmapEnabled = true;
ti.maxTextureSize = 512; ti.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
var glow = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);

// 2. Material: URP Unlit, transparent additive, single-sided, HDR warm colour.
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
mat.shader = UnityEngine.Shader.Find("Universal Render Pipeline/Unlit");
mat.SetTexture("_BaseMap", glow); mat.SetTextureScale("_BaseMap", UnityEngine.Vector2.one); mat.SetTextureOffset("_BaseMap", UnityEngine.Vector2.zero);
var col = tint * K; col.a = 1f; mat.SetColor("_BaseColor", col);
mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 2f); mat.SetFloat("_AlphaClip", 0f);
mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
mat.SetFloat("_ZWrite", 0f); mat.SetFloat("_Cull", 2f);
mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.DisableKeyword("_ALPHAPREMULTIPLY_ON"); mat.DisableKeyword("_EMISSION");
mat.SetOverrideTag("RenderType", "Transparent"); mat.renderQueue = 3080;
UnityEditor.EditorUtility.SetDirty(mat); UnityEditor.AssetDatabase.SaveAssets();

// 3. Object: cube (thin along local X, room on its -X side) -> built-in quad whose visible -Z side faces the room.
var win = UnityEngine.GameObject.Find(winPath);
if (win == null) return "missing " + winPath;
var mf = win.GetComponent<UnityEngine.MeshFilter>(); var mr = win.GetComponent<UnityEngine.MeshRenderer>();
string note = "already a quad";
if (mf.sharedMesh == null || mf.sharedMesh.name != "Quad") {
    var s = win.transform.localScale;                                // cube: x = thickness, y = height, z = width
    var e = win.transform.localEulerAngles;
    UnityEditor.Undo.RecordObject(win.transform, "glow window"); UnityEditor.Undo.RecordObject(mf, "glow window");
    mf.sharedMesh = UnityEngine.Resources.GetBuiltinResource<UnityEngine.Mesh>("Quad.fbx");
    win.transform.localEulerAngles = new UnityEngine.Vector3(e.x, e.y + 90f, e.z);
    win.transform.localScale = new UnityEngine.Vector3(s.z, s.y, 1f);
    note = "cube -> quad, yaw " + e.y.ToString("F1") + " -> " + (e.y + 90f).ToString("F1") + ", size " + s.z + " x " + s.y;
}
mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
return "glow window: " + note + "; colour " + col + "; texture " + W + "x" + H;
