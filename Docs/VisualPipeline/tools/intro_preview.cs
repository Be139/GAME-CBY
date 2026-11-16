// Edit-mode preview of the opening sequence: renders the intro camera along its timeline into an mp4 (letterbox and fades drawn in), without entering Play mode.
// Characters are hidden as in the other preview renders (they stand in a default pose outside Play mode). Nothing in the scene is saved.
HearthIntroCinematic intro = null; foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthIntroCinematic>(true)) intro = c;
if (intro == null) return "no intro";
int W = 960, H = 540, fps = 24;
var outPath = "D:/UGit/GAME-CBY/Captures/Intro/intro_preview_1115.mp4"; System.IO.Directory.CreateDirectory("D:/UGit/GAME-CBY/Captures/Intro");
var cam = intro.IntroCamera; var t0 = cam.transform.position; var r0 = cam.transform.rotation; float f0 = cam.fieldOfView; bool e0 = cam.enabled; var tt0 = cam.targetTexture;
var rt = new UnityEngine.RenderTexture(W, H, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 4;
var tex = new UnityEngine.Texture2D(W, H, UnityEngine.TextureFormat.RGBA32, false);
var mat = new UnityEngine.Material(UnityEngine.Shader.Find("Hidden/Internal-Colored")); mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); mat.SetInt("_Cull", 0); mat.SetInt("_ZWrite", 0); mat.SetInt("_ZTest", (int)UnityEngine.Rendering.CompareFunction.Always);
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
System.Action<float, float, float, float, float> Quad = (x0, y0, x1, y1, a) => { UnityEngine.GL.Begin(UnityEngine.GL.QUADS); UnityEngine.GL.Color(new UnityEngine.Color(0f, 0f, 0f, a)); UnityEngine.GL.Vertex3(x0, y0, 0); UnityEngine.GL.Vertex3(x1, y0, 0); UnityEngine.GL.Vertex3(x1, y1, 0); UnityEngine.GL.Vertex3(x0, y1, 0); UnityEngine.GL.End(); };
int frames = 0; var shots = intro.Shots; float bar = 0.128f;
var va = new UnityEditor.Media.VideoTrackAttributes(); va.frameRate = new UnityEditor.Media.MediaRational(fps); va.width = (uint)W; va.height = (uint)H; va.includeAlpha = false; va.bitRateMode = UnityEditor.VideoBitrateMode.High;
try {
    using (var enc = new UnityEditor.Media.MediaEncoder(outPath, va)) {
        cam.targetTexture = rt;
        float start = 0f;
        for (int s = 0; s < shots.Length; s++) {
            var shot = shots[s]; int n = UnityEngine.Mathf.RoundToInt(shot.seconds * fps);
            for (int i = 0; i < n; i++) {
                float t = i / (float)fps; intro.PoseAtTime(start + t); cam.Render();
                float fade = 0f; if (shot.fadeInSeconds > 0f) fade = UnityEngine.Mathf.Max(fade, 1f - t / shot.fadeInSeconds); if (shot.fadeOutSeconds > 0f) fade = UnityEngine.Mathf.Max(fade, 1f - (shot.seconds - t) / shot.fadeOutSeconds);
                float bars = s == shots.Length - 1 ? UnityEngine.Mathf.Clamp01((shot.seconds - t) / 1.2f) : 1f;
                var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt;
                UnityEngine.GL.PushMatrix(); UnityEngine.GL.LoadOrtho(); mat.SetPass(0);
                Quad(0f, 1f - bar * bars, 1f, 1f, 1f); Quad(0f, 0f, 1f, bar * bars, 1f); if (fade > 0f) Quad(0f, 0f, 1f, 1f, UnityEngine.Mathf.Clamp01(fade));
                UnityEngine.GL.PopMatrix();
                tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply(false); UnityEngine.RenderTexture.active = prev;
                enc.AddFrame(tex); frames++;
                if (i == n / 2) System.IO.File.WriteAllBytes("D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/target/out/intro_mid_" + (s + 1) + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 88));
            }
            start += shot.seconds;
        }
    }
} finally {
    foreach (var r in hidden) r.enabled = true;
    cam.targetTexture = tt0; cam.transform.SetPositionAndRotation(t0, r0); cam.fieldOfView = f0; cam.enabled = e0;
    rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(mat);
}
return "frames " + frames + " -> " + outPath + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
