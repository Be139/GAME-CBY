// Portfolio shot with UI, 2026-11-09: renders the scene frame with post-processing, then the real UI prefabs alone over black and over white (overlay UI is not post-processed in game),
// for linear compositing. Texts are the game's own strings (task router, companion scene 17F01_01, final script). Nothing is saved; the UI instances are temporary.
// MODE, OUT, CAM, LOOK, FOV are filled in per shot. Characters are hidden like in the other view renders unless MODE contains "+actors".
var mode = "MODE"; var outName = "OUT";
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/shots";
System.IO.Directory.CreateDirectory(outDir);
System.Func<string, UnityEngine.Vector3> V = s => { var p = s.Split(','); return new UnityEngine.Vector3(float.Parse(p[0]), float.Parse(p[1]), float.Parse(p[2])); };
var camPos = V("CAM"); var look = V("LOOK"); float fov = FOV;
int Wd = 2560, Ht = 1440;
var prefabs = new System.Collections.Generic.List<string>();
if (mode.Contains("hud")) prefabs.Add("Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab");
if (mode.Contains("companion")) prefabs.Add("Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab");
if (mode.Contains("inspection")) prefabs.Add("Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab");
if (mode.Contains("subtitle")) prefabs.Add("Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab");
var rt = new UnityEngine.RenderTexture(Wd, Ht, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 8;
var tex = new UnityEngine.Texture2D(Wd, Ht, UnityEngine.TextureFormat.RGB24, false);
var g1 = new UnityEngine.GameObject("__shot_scene_cam"); g1.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var g2 = new UnityEngine.GameObject("__shot_overlay_cam"); g2.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var insts = new System.Collections.Generic.List<UnityEngine.GameObject>();
foreach (var p in prefabs) { var i = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(p)); i.hideFlags = UnityEngine.HideFlags.HideAndDontSave; insts.Add(i); }
// as at runtime: TMP adds these canvas channels when it enables (SDF text is invisible without TexCoord1), and HearthUiTypography applies theme fonts and sizes
foreach (var i in insts) {
    foreach (var cv in i.GetComponentsInChildren<UnityEngine.Canvas>(true)) cv.additionalShaderChannels |= UnityEngine.AdditionalCanvasShaderChannels.TexCoord1 | UnityEngine.AdditionalCanvasShaderChannels.Normal | UnityEngine.AdditionalCanvasShaderChannels.Tangent;
    foreach (var typ in i.GetComponentsInChildren<HearthUiTypography>(true)) typ.Apply();
}
var hidden = new System.Collections.Generic.List<UnityEngine.Renderer>();
// scene toggles "path|0/1;..." (a terminal page, say) and the 17F cutaway (ceilings, roof caps and sun off); all reverted below
var toggled = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<UnityEngine.GameObject, bool>>();
foreach (var tg in "TOGGLES".Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)) {
    var parts = tg.Split('|'); var go = UnityEngine.GameObject.Find(parts[0]);
    if (go == null) { var cut = parts[0].LastIndexOf('/'); var par = UnityEngine.GameObject.Find(parts[0].Substring(0, cut)); if (par != null) { var ch = par.transform.Find(parts[0].Substring(cut + 1)); if (ch != null) go = ch.gameObject; } }
    if (go != null) { toggled.Add(new System.Collections.Generic.KeyValuePair<UnityEngine.GameObject, bool>(go, go.activeSelf)); go.SetActive(parts[1] == "1"); }
}
UnityEngine.Light sunOff = null;
if (mode.Contains("cutaway")) {
    var f17 = UnityEngine.GameObject.Find("Floor17");
    foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.Renderer>()) {
        if (!r.enabled) continue; var low = r.name.ToLower(); bool inF17 = f17 != null && r.transform.IsChildOf(f17.transform);
        bool cap = false; for (var q = r.transform; q != null; q = q.parent) if (q.name.StartsWith("BakeRoof") || q.name.StartsWith("Cor_SunBlock")) cap = true;
        // also the tower shell and slabs above 17F over the floor plate: anything starting above the 17F ceiling, or a tall mass reaching past it
        var bb = r.bounds; var dc = bb.center - new UnityEngine.Vector3(-2312f, 0f, 595.6f); float cu = dc.x * 0.9311f + dc.z * 0.3649f, cv = -dc.x * 0.3649f + dc.z * 0.9311f;
        bool overPlate = cu > -30f && cu < 10f && cv > -45f && cv < 15f;
        bool above = overPlate && (bb.min.y > 114.4f && bb.min.y < 200f || bb.max.y > 114.6f && bb.size.y > 20f);
        if (cap || above || inF17 && (low.Contains("ceil") || low.Contains("roof"))) { r.enabled = false; hidden.Add(r); }
    }
    if (UnityEngine.RenderSettings.sun != null && UnityEngine.RenderSettings.sun.enabled) { sunOff = UnityEngine.RenderSettings.sun; sunOff.enabled = false; }
}
if (!mode.Contains("+actors")) foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.SkinnedMeshRenderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
string result = "";
try {
    System.Func<string, UnityEngine.Transform> Find = n => { foreach (var inst in insts) foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n) return t; return null; };
    System.Action<string, bool> On = (n, v) => { var t = Find(n); if (t != null) t.gameObject.SetActive(v); };
    System.Action<string, string> Txt = (n, s) => { var t = Find(n); if (t != null) { t.gameObject.SetActive(true); var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) { tx.enabled = true; tx.text = s; tx.alpha = 1f; tx.maxVisibleCharacters = 99999; tx.maxVisibleWords = 99999; tx.maxVisibleLines = 99; tx.firstVisibleCharacter = 0; tx.ForceMeshUpdate(true, true); } } };
    foreach (var inst in insts) foreach (var cg in inst.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) { bool inReach = false; for (var p = cg.transform; p != null; p = p.parent) if (p.name == "Reach_Control") inReach = true; if (!inReach) cg.alpha = 1f; }
    if (mode.Contains("hud")) {
        foreach (var t in insts[0].GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.StartsWith("Slide") && t.parent != null && (t.parent.name == "PanelLayer" || t.parent.name == "FullscreenTakeoverLayer")) t.gameObject.SetActive(false);
        On("V2_InitialTutorialRoot", false); On("FocusLayer", false); On("TrustDeltaLayer", false);
        // HearthHudPersistentView writes FIELD UNIT · ACTIVE in the default state; the prefab still holds a placeholder
        foreach (var t in insts[0].GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.text.Contains("COMPANION UNIT") && t.text.Contains("ACTIVE")) t.text = "FIELD UNIT · ACTIVE";
    }
    if (mode.Contains("hud_corridor")) { Txt("V2_CurrentTaskBody", "GO TO TERMINAL 17F-01"); Txt("LocationValueText", "17F CORRIDOR"); On("PlayerInteractionPrompt", true); Txt("InteractionText", "E  ACCESS TERMINAL"); }
    if (mode.Contains("hud_home")) { Txt("V2_CurrentTaskBody", "GO TO LILY'S ROOM"); Txt("LocationValueText", "17F-04"); On("PlayerInteractionPrompt", false); }
    if (mode.Contains("hud_choice")) {
        On("PersistentHudLayer", false); On("InteractionPromptLayer", false);
        var s = Find("Slide09_FinalChoice"); s.gameObject.SetActive(true);
        foreach (var t in s.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "Button_ANSWER_LILY") foreach (var cg in t.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) { if (cg.name == "Highlighted") cg.alpha = 1f; if (cg.name == "Normal") cg.alpha = 0f; }
    }
    if (mode.Contains("companion")) {
        Txt("ModeLabelText", "COMPANION UNIT - FIRST PERSON - MONITORING MODE"); Txt("V2_IdentityValue", "UNIT 17F-01"); Txt("V2_TaskBody", "REVIEW RECORDED HOUSEHOLD EVENT");
        On("TriggerCardView", false); On("ProjectionPanel", false); On("SpecialEffectsView", false); Txt("CenterMessageText", ""); Txt("DirectionGuideText", "");
        if (mode.Contains("status")) {
            On("V2_StatusPanel", true); Txt("V2_StatusTitleText", "SUBJECT - MONITORING"); Txt("V2_StatusRowsText", "Time    02:47\nState   REM Anomaly\nHeart   62 -> 89 ^\nPupil   Rapid"); Txt("V2_StatusFooterText", "ASSESSMENT - NIGHTMARE - STAGE II");
            On("DecisionPanel", true); Txt("DecisionKickerText", "SYNTH VOICE - DECISION"); Txt("DecisionTitleText", "Initiate Soothing Sequence"); Txt("DecisionBodyText", "Early nightmare signs. Protocol: presence + low-band reassurance.");
            On("DataStreamView", true); Txt("DataStreamTitleText", "//monitor bus - streaming"); Txt("DataStreamLinesText", "0x47A2 REM_03\n0x47A3 HR_89bpm\n0x47A4 cmo_anx_72\n0x47A5 parent_sleep\n0x47A6 room_lux_02\n0x47A7 ack_soothe ->");
        } else { On("V2_StatusPanel", false); On("DecisionPanel", false); On("DataStreamView", false); }
        if (mode.Contains("hold")) { On("HoldPrompt", true); On("HoldPromptBox", true); Txt("HoldPromptText", "[ Approach Bedside - Watch Over Subject ]"); Txt("HoldKeyText", "E"); var fill = Find("HoldProgressFill"); if (fill != null) fill.GetComponent<UnityEngine.UI.Image>().fillAmount = 0.35f; }
        else On("HoldPrompt", false);
    }
    if (mode.Contains("inspection")) {
        bool choicePhase = mode.Contains("choice"); On("FullscreenSelectionDimmer", choicePhase); On("FieldUnitDialogueSurface", !choicePhase); On("DispositionChoiceRoot", choicePhase);
        Txt("Status", "COMPANION UNIT 17F-03  ·  LOCAL INSPECTION");
        var fu = Find("FieldUnitDialogueSurface");
        foreach (var t in fu.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (t.name == "Speaker") t.text = "Field Unit"; if (t.name == "Body") t.text = "The inspection manual recommends remotely restarting the unit and launching the partner-repair module. That significantly reduces the projected risk."; t.maxVisibleCharacters = 99999; t.alpha = 1f; }
        foreach (var cn in new[] { "ChoiceA", "ChoiceB" }) {
            var c = Find(cn); if (c == null) continue;
            foreach (var t in c.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (t.name == "Label") t.text = cn == "ChoiceA" ? "A  RESTART THE UNIT NOW" : "B  HOLD REPAIR - 7 DAY HUMAN OBSERVATION"; if (t.name == "Recommended") t.text = cn == "ChoiceA" ? "RECOMMENDED" : ""; t.alpha = 1f; }
            var tag = c.Find("Recommended/V2_RecommendedTag"); if (tag != null) tag.gameObject.SetActive(cn == "ChoiceA");
            if (cn == "ChoiceA") foreach (var cg in c.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) { if (cg.name == "Highlighted") cg.alpha = 1f; if (cg.name == "Normal") cg.alpha = 0f; }
        }
    }
    if (mode.Contains("subtitle")) {
        // MinLoopSubtitlePlayer lays the subtitle out at runtime; these are its formal dialogue rects (1920x1080, top-left), as serialized in SampleScene
        System.Action<string, float, float, float, float> Place = (n, x, y, w, h) => { var t = Find(n); if (t == null) return; var r = (UnityEngine.RectTransform)t; r.anchorMin = r.anchorMax = r.pivot = new UnityEngine.Vector2(0f, 1f); r.anchoredPosition = new UnityEngine.Vector2(x, -y); r.sizeDelta = new UnityEngine.Vector2(w, h); };
        Place("Backdrop", 486f, 676f, 948f, 244f); On("SpeakerTabLeft", true); Place("SpeakerTabLeft", 480f, 622f, 340f, 48f);
        Place("Speaker", 496f, 626f, 308f, 40f); Place("Body", 520f, 714f, 880f, 150f); Place("AdvanceHint", 1176f, 884f, 224f, 24f);
        Txt("Speaker", "SUBTITLE_SPEAKER"); Txt("Body", "SUBTITLE_BODY"); On("AdvanceHint", true);
        var sp = Find("Speaker"); if (sp != null) sp.GetComponent<TMPro.TMP_Text>().alignment = TMPro.TextAlignmentOptions.Left;
        var bd = Find("Body"); if (bd != null) bd.GetComponent<TMPro.TMP_Text>().alignment = TMPro.TextAlignmentOptions.TopLeft;
    }
    var cam1 = g1.AddComponent<UnityEngine.Camera>(); var a1 = g1.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a1.renderPostProcessing = true; a1.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; a1.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High;
    cam1.transform.position = camPos; cam1.transform.LookAt(look); cam1.fieldOfView = fov; cam1.nearClipPlane = 0.03f; cam1.farClipPlane = 3000f; cam1.allowHDR = true; cam1.cullingMask = ~(1 << 5); cam1.targetTexture = rt; cam1.Render();
    System.Action<string> Grab = file => { var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, Wd, Ht), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev; System.IO.File.WriteAllBytes(outDir + "/" + file + ".png", UnityEngine.ImageConversion.EncodeToPNG(tex)); };
    Grab(outName + "_scene");
    if (insts.Count > 0) {
        var cam2 = g2.AddComponent<UnityEngine.Camera>(); var a2 = g2.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); a2.renderPostProcessing = false;
        cam2.transform.position = new UnityEngine.Vector3(0, -5000, 0); cam2.cullingMask = 1 << 5; cam2.targetTexture = rt; cam2.clearFlags = UnityEngine.CameraClearFlags.SolidColor;
        foreach (var inst in insts) {
            foreach (var cv in inst.GetComponentsInChildren<UnityEngine.Canvas>(true)) { if (!cv.isRootCanvas) continue; cv.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; cv.worldCamera = cam2; cv.planeDistance = 1f; }
            foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 5;
            foreach (var lr in inst.GetComponentsInChildren<UnityEngine.RectTransform>(true)) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(lr);
        }
        UnityEngine.Canvas.ForceUpdateCanvases();
        // decoration that positions itself at runtime: keycap frames, and the voice bars after the speaker name
        foreach (var dInst in insts) { foreach (var dK in dInst.GetComponentsInChildren<HearthUiKeycapFollower>(true)) dK.Refresh();
            foreach (var dW in dInst.GetComponentsInChildren<HearthUiWaveBars>(true)) { var dSo = new UnityEditor.SerializedObject(dW); var dT = dSo.FindProperty("followText").objectReferenceValue as TMPro.TMP_Text; if (dT == null || !dT.gameObject.activeInHierarchy || string.IsNullOrEmpty(dT.text)) { dW.gameObject.SetActive(false); continue; } dT.ForceMeshUpdate(); var dB = dT.textBounds; var dWorld = dT.rectTransform.TransformPoint(new UnityEngine.Vector3(dB.max.x, dB.center.y, 0f)); var dLocal = dW.rectTransform.parent.InverseTransformPoint(dWorld); dW.rectTransform.localPosition = new UnityEngine.Vector3(dLocal.x + 14f, dLocal.y, 0f); dW.color = dT.color; } }
        UnityEngine.Canvas.ForceUpdateCanvases();
        // 2026-11-15 measurement: every visible graphic's rectangle in 1920x1080 pixels (top-left origin), with font size and style for texts -> NAME_rects.tsv
        var mSb = new System.Text.StringBuilder(); float mK = 1920f / Wd;
        foreach (var mInst in insts) foreach (var mG in mInst.GetComponentsInChildren<UnityEngine.UI.Graphic>(false)) {
            if (!mG.isActiveAndEnabled) continue; float mA = mG.color.a; foreach (var mCg in mG.GetComponentsInParent<UnityEngine.CanvasGroup>()) mA *= mCg.alpha; if (mA < 0.04f) continue;
            var mRt = mG.rectTransform; var mC = new UnityEngine.Vector3[4]; var mT = mG as TMPro.TMP_Text; float mSize = 0f; string mStyle = "", mFont = "", mTxt = "";
            if (mT != null) { mT.ForceMeshUpdate(true, true); if (string.IsNullOrEmpty(mT.text) || mT.textInfo.characterCount == 0) continue; var mB = mT.textBounds; if (mB.size.x <= 0f) continue;
                mC[0] = mRt.TransformPoint(new UnityEngine.Vector3(mB.min.x, mB.min.y, 0)); mC[1] = mRt.TransformPoint(new UnityEngine.Vector3(mB.min.x, mB.max.y, 0)); mC[2] = mRt.TransformPoint(new UnityEngine.Vector3(mB.max.x, mB.max.y, 0)); mC[3] = mRt.TransformPoint(new UnityEngine.Vector3(mB.max.x, mB.min.y, 0));
                var mRoot = mT.canvas.rootCanvas.transform; mSize = mT.fontSize * mRt.lossyScale.y / mRoot.lossyScale.y; mStyle = mT.fontStyle.ToString() + "/" + mT.fontWeight; mFont = mT.font != null ? mT.font.name : ""; mTxt = mT.text.Replace("\n", " ").Replace("\t", " "); if (mTxt.Length > 40) mTxt = mTxt.Substring(0, 40); }
            else mRt.GetWorldCorners(mC);
            float mx0 = 1e9f, my0 = 1e9f, mx1 = -1e9f, my1 = -1e9f; foreach (var mP in mC) { var mS = cam2.WorldToScreenPoint(mP); mx0 = UnityEngine.Mathf.Min(mx0, mS.x); mx1 = UnityEngine.Mathf.Max(mx1, mS.x); my0 = UnityEngine.Mathf.Min(my0, Ht - mS.y); my1 = UnityEngine.Mathf.Max(my1, Ht - mS.y); }
            string mPath = mG.name; if (mG.transform.parent != null) mPath = mG.transform.parent.name + "/" + mPath;
            mSb.AppendLine(string.Join("\t", new[] { mT != null ? "text" : "graphic", mPath, (mx0 * mK).ToString("F0"), (my0 * mK).ToString("F0"), ((mx1 - mx0) * mK).ToString("F0"), ((my1 - my0) * mK).ToString("F0"), mA.ToString("F2"), mSize.ToString("F1"), mStyle, mFont, mTxt })); }
        System.IO.File.WriteAllText(outDir + "/" + outName + "_rects.tsv", mSb.ToString());
        cam2.backgroundColor = UnityEngine.Color.black; cam2.Render(); Grab(outName + "_uiB");
        cam2.backgroundColor = UnityEngine.Color.white; cam2.Render(); Grab(outName + "_uiW");
    }
    result = "saved " + outName + " ui=" + insts.Count;
} finally {
    foreach (var r in hidden) r.enabled = true;
    for (int ti = toggled.Count - 1; ti >= 0; ti--) toggled[ti].Key.SetActive(toggled[ti].Value);
    if (sunOff != null) sunOff.enabled = true;
    foreach (var inst in insts) UnityEngine.Object.DestroyImmediate(inst);
    UnityEngine.Object.DestroyImmediate(g1); UnityEngine.Object.DestroyImmediate(g2); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
}
return result;
