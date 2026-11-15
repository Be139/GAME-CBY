// Offscreen render of every panel in HearthHudRoot_V2, one at a time, over one scene frame; nothing is saved. TAG names the output set (before/after).
var tag = "TAG";
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/views/slides";
System.IO.Directory.CreateDirectory(outDir);
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
System.Func<float, float, float, float, UnityEngine.Vector3> W = (u, y, v, fy) => new UnityEngine.Vector3(-2312f + ca * u - sa * v, fy + y, 595.6f + sa * u + ca * v);
var prefab = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab";
int Wd = 1920, Ht = 1080;
var rt = new UnityEngine.RenderTexture(Wd, Ht, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 4;
var tex = new UnityEngine.Texture2D(Wd, Ht, UnityEngine.TextureFormat.RGB24, false);
var g1 = new UnityEngine.GameObject("__ui_scene_cam"); g1.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var g2 = new UnityEngine.GameObject("__ui_overlay_cam"); g2.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var inst = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefab)); inst.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
var sb = new System.Text.StringBuilder();
try {
    System.Action<string> Grab = file => { var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, Wd, Ht), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev; System.IO.File.WriteAllBytes(outDir + "/" + file + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); };
    var cam1 = g1.AddComponent<UnityEngine.Camera>(); var a1 = g1.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a1.renderPostProcessing = true;
    cam1.transform.position = W(-8.1f, 1.6f, 6f, 111.68f); cam1.transform.LookAt(W(-8.1f, 1.2f, -22f, 111.68f)); cam1.fieldOfView = 60f; cam1.nearClipPlane = 0.03f; cam1.farClipPlane = 3000f; cam1.allowHDR = true; cam1.cullingMask = ~(1 << 5); cam1.targetTexture = rt;
    if (!System.IO.File.Exists(outDir + "/scene.png")) { cam1.Render(); Grab("scene"); }
    var cam2 = g2.AddComponent<UnityEngine.Camera>(); var a2 = g2.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a2.renderPostProcessing = false;
    cam2.transform.position = new UnityEngine.Vector3(0, -5000, 0); cam2.cullingMask = 1 << 5; cam2.targetTexture = rt; cam2.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
    foreach (var cv in inst.GetComponentsInChildren<UnityEngine.Canvas>(true)) { if (!cv.isRootCanvas) continue; cv.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; cv.worldCamera = cam2; cv.planeDistance = 1f; }
    foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 5;
    foreach (var cg in inst.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) { bool inReach = false; for (var p = cg.transform; p != null; p = p.parent) if (p.name == "Reach_Control") inReach = true; if (!inReach) cg.alpha = 1f; }
    var stateLog = new System.Text.StringBuilder(); foreach (var cg in inst.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) if (cg.transform.parent != null && cg.transform.parent.name == "Reach_Control" && stateLog.Length < 300) stateLog.Append(cg.name + "=" + cg.alpha.ToString("0.0") + " ");
    var slides = new System.Collections.Generic.List<UnityEngine.Transform>();
    foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.StartsWith("Slide") && t.parent != null && (t.parent.name == "PanelLayer" || t.parent.name == "FullscreenTakeoverLayer")) slides.Add(t);
    foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "PersistentHudLayer" || t.name == "InteractionPromptLayer" || t.name == "FocusLayer" || t.name == "TrustDeltaLayer") t.gameObject.SetActive(false);
    foreach (var s in slides) s.gameObject.SetActive(false);
    foreach (var s in slides) {
        s.gameObject.SetActive(true);
        foreach (var tx in s.GetComponentsInChildren<TMPro.TMP_Text>(true)) { tx.alpha = UnityEngine.Mathf.Max(tx.alpha, 0.01f) > 0.01f ? tx.alpha : 1f; tx.ForceMeshUpdate(true, true); }
        foreach (var lr in s.GetComponentsInChildren<UnityEngine.RectTransform>(true)) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(lr);
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam2.backgroundColor = UnityEngine.Color.black; cam2.Render(); Grab(tag + "_" + s.name + "_uiB");
        cam2.backgroundColor = UnityEngine.Color.white; cam2.Render(); Grab(tag + "_" + s.name + "_uiW");
        s.gameObject.SetActive(false); sb.Append(s.name + " ");
    }
    sb.Append(" | " + stateLog);
} finally {
    foreach (var r in hidden) r.enabled = true;
    UnityEngine.Object.DestroyImmediate(inst); UnityEngine.Object.DestroyImmediate(g1); UnityEngine.Object.DestroyImmediate(g2); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
return sb.ToString();
