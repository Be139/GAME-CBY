// Read-only comparison: renders views with every HearthAtmosphereDirector layer on, then with one layer off at a time; restores all layers.
// Output: tools/_work/s1201/ab/VIEW_STATE.jpg. Views use floor coordinates (see the shot points doc).
if (UnityEditor.EditorApplication.isPlaying) return "edit mode only";
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/s1201/ab"; System.IO.Directory.CreateDirectory(outDir);
var dir = UnityEngine.Object.FindObjectOfType<HearthAtmosphereDirector>(); if (dir == null) return "no director";
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
var views = "VIEWS".Split(';');
var states = new[] { "all", "nosky", "nofog", "nospace", "nofx", "none" };
var go = new UnityEngine.GameObject("__ab"); go.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var cam = go.AddComponent<UnityEngine.Camera>(); var acd = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
acd.renderPostProcessing = true; acd.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
var rt = new UnityEngine.RenderTexture(960, 540, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 4;
cam.targetTexture = rt; cam.allowHDR = true; cam.nearClipPlane = 0.03f; cam.farClipPlane = 3000f;
var tex = new UnityEngine.Texture2D(960, 540, UnityEngine.TextureFormat.RGB24, false);
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
System.Action<bool, bool, bool, bool> Set = (sky, fog, space, fx) => { dir.SetLayer(HearthAtmosphereLayer.Sky, sky); dir.SetLayer(HearthAtmosphereLayer.Fog, fog); dir.SetLayer(HearthAtmosphereLayer.Space, space); dir.SetLayer(HearthAtmosphereLayer.Effects, fx); };
int n = 0;
try {
  foreach (var st in states) {
    if (st == "all") Set(true, true, true, true); else if (st == "nosky") Set(false, true, true, true); else if (st == "nofog") Set(true, false, true, true);
    else if (st == "nospace") Set(true, true, false, true); else if (st == "nofx") Set(true, true, true, false); else Set(false, false, false, false);
    foreach (var v in views) {
      var f = v.Split('|'); float fy = float.Parse(f[1]); var a = f[2].Split(','); var b = f[3].Split(',');
      System.Func<string[], UnityEngine.Vector3> W = s => { float u = float.Parse(s[0]), y = float.Parse(s[1]), w = float.Parse(s[2]); return new UnityEngine.Vector3(-2312f + ca * u - sa * w, fy + y, 595.6f + sa * u + ca * w); };
      go.transform.position = W(a); go.transform.LookAt(W(b)); cam.fieldOfView = float.Parse(f[4]);
      cam.Render(); var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, 960, 540), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev;
      System.IO.File.WriteAllBytes(outDir + "/" + f[0] + "_" + st + ".jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 88)); n++;
    }
  }
} finally { Set(true, true, true, true); foreach (var r in hidden) r.enabled = true; UnityEngine.Object.DestroyImmediate(go); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); }
return "rendered " + n;
