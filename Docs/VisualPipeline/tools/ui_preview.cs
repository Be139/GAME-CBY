// Offscreen UI preview: renders a scene frame with post-processing, then a UI prefab on top without it (as the overlay canvas looks in game), with sample texts filled in.
// MODE picks which prefab and sample state; OUT is the file name. Nothing is saved to the scene: the instance is temporary.
var mode = "MODE"; var outName = "OUT";
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/views";
float ca = UnityEngine.Mathf.Cos(21.4f * UnityEngine.Mathf.Deg2Rad), sa = UnityEngine.Mathf.Sin(21.4f * UnityEngine.Mathf.Deg2Rad);
System.Func<float, float, float, float, UnityEngine.Vector3> W = (u, y, v, fy) => new UnityEngine.Vector3(-2312f + ca * u - sa * v, fy + y, 595.6f + sa * u + ca * v);
string prefab; UnityEngine.Vector3 camPos, look;
if (mode == "companion") { prefab = "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab"; camPos = W(-1.63f, 1.03f, -1.27f, 111.68f); look = W(0f, 0.6f, 1.2f, 111.68f); }
else if (mode == "subtitle") { prefab = "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab"; camPos = W(15f, 1.7f, -2f, 0.2f); look = W(2f, 2.5f, 16f, 0.2f); }
else { prefab = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab"; camPos = W(-8.1f, 1.6f, 6f, 111.68f); look = W(-8.1f, 1.2f, -22f, 111.68f); }
int Wd = 1920, Ht = 1080;
var rt = new UnityEngine.RenderTexture(Wd, Ht, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 4;
var tex = new UnityEngine.Texture2D(Wd, Ht, UnityEngine.TextureFormat.RGB24, false);
var g1 = new UnityEngine.GameObject("__ui_scene_cam"); g1.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var g2 = new UnityEngine.GameObject("__ui_overlay_cam"); g2.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(prefab);
var inst = UnityEngine.Object.Instantiate(asset); inst.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
string result = "";
try {
    System.Func<string, UnityEngine.Transform> Find = n => { foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n) return t; return null; };
    System.Action<string, bool> On = (n, v) => { var t = Find(n); if (t != null) t.gameObject.SetActive(v); };
    System.Action<string, string> Txt = (n, s) => { var t = Find(n); if (t != null) { t.gameObject.SetActive(true); var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) { tx.enabled = true; tx.text = s; tx.alpha = 1f; tx.canvasRenderer.SetAlpha(1f); tx.ForceMeshUpdate(true, true); } } };
    if (mode == "companion") {
        Txt("V2_IdentityValue", "UNIT 17F-01"); Txt("V2_TaskBody", "Observe the hallway and follow the parents");
        On("V2_StatusPanel", true); Txt("V2_StatusTitleText", "STATUS CHANGE"); Txt("V2_StatusRowsText", "Subject   Noah, 8\nEmotion   Fear · anxiety\nHeart     89 → 71 bpm"); Txt("V2_StatusFooterText", "SOOTHING EFFECTIVE");
        On("TriggerCardView", true); Txt("TriggerCardTitleText", "17F-01 Synth Voice"); Txt("TriggerCardBodyText", "Event archived.");
        Txt("ModeLabelText", "COMPANION UNIT · FIRST PERSON · MONITORING MODE");
        On("HoldPrompt", true); Txt("HoldPromptText", "HOLD E · OFFER REASSURANCE TO NOAH"); var fill = Find("HoldProgressFill"); if (fill != null) fill.GetComponent<UnityEngine.UI.Image>().fillAmount = 0.4f;
        Txt("CenterMessageText", "");
    } else if (mode == "subtitle") {
        Txt("Speaker", "Lily"); Txt("Body", "Mom, are you getting home late tonight? I wanted to tell you something. I'll wait for you."); On("AdvanceHint", true);
    } else {
        Txt("V2_CurrentTaskBody", "Inspect the three households on 17F"); Txt("LocationValueText", "17F CORRIDOR");
        On("PlayerInteractionPrompt", true); Txt("InteractionText", "E  INSPECT TERMINAL");
        On("Slot_WASD", true); On("Slot_MOUSE", true); On("Slot_E", true); On("Slot_TAB", true);
    }
    var cam1 = g1.AddComponent<UnityEngine.Camera>(); var a1 = g1.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a1.renderPostProcessing = true; a1.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    cam1.transform.position = camPos; cam1.transform.LookAt(look); cam1.fieldOfView = 60f; cam1.nearClipPlane = 0.03f; cam1.farClipPlane = 3000f; cam1.allowHDR = true; cam1.cullingMask = ~(1 << 5); cam1.targetTexture = rt; cam1.Render();
    var cam2 = g2.AddComponent<UnityEngine.Camera>(); var a2 = g2.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a2.renderPostProcessing = false;
    cam2.transform.position = new UnityEngine.Vector3(0, -5000, 0); cam2.clearFlags = UnityEngine.CameraClearFlags.Nothing; cam2.cullingMask = 1 << 5; cam2.orthographic = false; cam2.targetTexture = rt;
    foreach (var cv in inst.GetComponentsInChildren<UnityEngine.Canvas>(true)) { if (!cv.isRootCanvas) continue; cv.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; cv.worldCamera = cam2; cv.planeDistance = 1f; }
    foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 5;
    // the scene frame, then the UI alone over black and over white: the difference gives the UI's exact coverage for compositing (overlay UI is not post-processed in game)
    System.Action<string> Grab = file => { var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, Wd, Ht), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev; System.IO.File.WriteAllBytes(outDir + "/" + file + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); };
    Grab(outName + "_scene");
    foreach (var cg in inst.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) cg.alpha = 1f;
    UnityEngine.Canvas.ForceUpdateCanvases();
    cam2.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam2.backgroundColor = UnityEngine.Color.black; cam2.Render(); Grab(outName + "_uiB");
    cam2.backgroundColor = UnityEngine.Color.white; cam2.Render(); Grab(outName + "_uiW");
    result = "saved " + outName;
} finally {
    foreach (var r in hidden) r.enabled = true;
    UnityEngine.Object.DestroyImmediate(inst); UnityEngine.Object.DestroyImmediate(g1); UnityEngine.Object.DestroyImmediate(g2); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
return result;
