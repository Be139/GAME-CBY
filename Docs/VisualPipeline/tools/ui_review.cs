// UI review renders, 2026-11-16: every HUD page, companion view and terminal page drawn alone on a dark backdrop, so layout, spacing, overlaps and type can be looked at one by one.
// JOBS = name|kind|arg separated by ';'.  kind: slide (arg = slide object name in the human HUD), comp (arg = comma list of views to show), insp (arg = explain|choice), term (arg = prefab file name[:page object name]).
// Nothing is saved; instances are temporary.
// ROOTDIR / SUFFIX are filled by ui_review.py: env REVIEW_ROOT picks another prefab folder (e.g. a copy of the backup, to compare before/after), env REVIEW_SUFFIX is added to the file names.
var outDir = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/ui_review"; System.IO.Directory.CreateDirectory(outDir);
int Wd = 1600, Ht = 900;
var rt = new UnityEngine.RenderTexture(Wd, Ht, 24, UnityEngine.RenderTextureFormat.ARGB32, UnityEngine.RenderTextureReadWrite.sRGB); rt.antiAliasing = 4;
var tex = new UnityEngine.Texture2D(Wd, Ht, UnityEngine.TextureFormat.RGB24, false);
var camGo = new UnityEngine.GameObject("__review_cam"); camGo.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
var cam = camGo.AddComponent<UnityEngine.Camera>(); var acd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); acd.renderPostProcessing = false;
cam.transform.position = new UnityEngine.Vector3(0, -5000, 0); cam.cullingMask = 1 << 5; cam.targetTexture = rt; cam.clearFlags = UnityEngine.CameraClearFlags.SolidColor; cam.backgroundColor = new UnityEngine.Color(0.10f, 0.14f, 0.24f, 1f);
var log = new System.Text.StringBuilder(); int done = 0;
var temps = new System.Collections.Generic.List<UnityEngine.GameObject>();
try {
    foreach (var job in "JOBS".Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)) {
        var f = job.Split('|'); string name = f[0], kind = f[1], arg = f.Length > 2 ? f[2] : "";
        string path = kind == "slide" ? "ROOTDIR/HearthHudRoot_V2.prefab" : kind == "comp" ? "ROOTDIR/Companion/HearthCompanionHudRoot_V2.prefab" : kind == "insp" ? "ROOTDIR/Inspection/Hearth17F03InspectionPanel_V2.prefab" : "ROOTDIR/Terminals/" + arg.Split(':')[0] + ".prefab";
        var src = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path); if (src == null) { log.Append("missing " + path + " "); continue; }
        var inst = UnityEngine.Object.Instantiate(src); inst.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(inst);
        UnityEngine.GameObject holder = inst;
        if (inst.GetComponent<UnityEngine.Canvas>() == null) { holder = new UnityEngine.GameObject("__review_canvas", typeof(UnityEngine.RectTransform)); holder.hideFlags = UnityEngine.HideFlags.HideAndDontSave; temps.Add(holder); holder.AddComponent<UnityEngine.Canvas>(); var sc = holder.AddComponent<UnityEngine.UI.CanvasScaler>(); sc.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new UnityEngine.Vector2(1920, 1080);
            inst.transform.SetParent(holder.transform, false); var ir = inst.transform as UnityEngine.RectTransform; if (ir != null) { ir.anchorMin = new UnityEngine.Vector2(0, 0); ir.anchorMax = new UnityEngine.Vector2(1, 1); ir.offsetMin = UnityEngine.Vector2.zero; ir.offsetMax = UnityEngine.Vector2.zero; ir.localScale = UnityEngine.Vector3.one; ir.localPosition = UnityEngine.Vector3.zero; }
            foreach (var nested in inst.GetComponentsInChildren<UnityEngine.Canvas>(true)) { nested.renderMode = UnityEngine.RenderMode.WorldSpace; nested.overrideSorting = false; } }
        System.Func<string, UnityEngine.Transform> Find = n => { foreach (var t in inst.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == n) return t; return null; };
        System.Action<string, bool> On = (n, v) => { var t = Find(n); if (t != null) t.gameObject.SetActive(v); else log.Append("no " + n + " "); };
        System.Action<string, string> Txt = (n, s) => { var t = Find(n); if (t != null) { t.gameObject.SetActive(true); var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) { tx.enabled = true; tx.text = s; tx.alpha = 1f; tx.maxVisibleCharacters = 99999; tx.maxVisibleLines = 99; } } };
        foreach (var cg in inst.GetComponentsInChildren<UnityEngine.CanvasGroup>(true)) { bool inReach = false; for (var p = cg.transform; p != null; p = p.parent) if (p.name == "Reach_Control") inReach = true; if (!inReach && cg.name != "DataStreamLinesText") cg.alpha = 1f; }
        if (kind == "slide") {
            foreach (var layer in new[] { "PanelLayer", "FullscreenTakeoverLayer" }) { var l = Find(layer); if (l != null) foreach (UnityEngine.Transform c in l) c.gameObject.SetActive(c.name == arg); }
            On("V2_InitialTutorialRoot", arg == "Tutorial"); On("FocusLayer", false); On("TrustDeltaLayer", arg == "TrustDelta"); if (arg == "TrustDelta") On("TrustDelta", true);
            bool hud = arg == "Persistent" || arg == "Tutorial" || arg == "TrustDelta"; On("PersistentHudLayer", hud || arg == "Tutorial"); On("PersistentHud", hud);
            if (arg == "Persistent") { On("PlayerInteractionPrompt", true); Txt("InteractionText", "E  ACCESS TERMINAL"); Txt("V2_CurrentTaskBody", "GO TO TERMINAL 17F-01"); Txt("LocationValueText", "17F CORRIDOR"); } }
        if (kind == "comp") {
            Txt("V2_IdentityValue", "UNIT 17F-02"); Txt("V2_TaskBody", "OBSERVE THE HOUSEHOLD QUERY"); On("ModeLabelText", true); Txt("ModeLabelText", "COMPANION UNIT - FIRST PERSON - MONITORING MODE"); Txt("CenterMessageText", "");
            bool status = arg.Contains("status"); On("V2_StatusPanel", status); On("DecisionPanel", arg.Contains("decision")); On("DataStreamView", arg.Contains("data")); On("TriggerCardView", arg.Contains("trigger")); On("ProjectionPanel", arg.Contains("projection")); On("HoldPrompt", arg.Contains("hold")); On("SpecialEffectsView", false); On("DirectionGuide", arg.Contains("guide"));
            if (status) { Txt("V2_StatusTitleText", "SUBJECT - MONITORING"); Txt("V2_StatusRowsText", "Time    02:47\nState   REM Anomaly\nHeart   62 -> 89 ^\nPupil   Rapid"); Txt("V2_StatusFooterText", "ASSESSMENT - NIGHTMARE - STAGE II"); }
            if (arg.Contains("decision")) { Txt("DecisionKickerText", "SYNTH VOICE - DECISION"); Txt("DecisionTitleText", "Accept Confide - Companion Mode"); Txt("DecisionBodyText", "Female resident seeking unit support per household usage pattern."); }
            if (arg.Contains("data")) { Txt("DataStreamTitleText", "//monitor bus - streaming"); Txt("DataStreamLinesText", "0x47A2 REM_03\n0x47A3 HR_89bpm\n0x47A4 cmo_anx_72\n0x47A5 parent_sleep\n0x47A6 room_lux_02\n0x47A7 ack_soothe ->"); Txt("V3_StreamRoll", "0x47A2 REM_03\n0x47A3 HR_89bpm\n0x47A4 cmo_anx_72\n0x47A5 parent_sleep\n0x47A6 room_lux_02\n0x47A7 ack_soothe ->"); }
            if (arg.Contains("trigger")) { Txt("TriggerCardTitleText", "QUERY REQUEST"); Txt("TriggerCardBodyText", "Caller   Male resident\nRange   Today - full\nAuthorization   Passed"); }
            if (arg.Contains("projection")) { Txt("ProjectionTitleText", "FAMILY LOG - TODAY"); Txt("ProjectionBodyText", "17:48 Female resident home\n17:50 Enters master bedroom\n17:50 Companion session begins\n17:50-17:58 Topic: work stress - venting\n17:58 Emotion 7.2 -> 4.5\n18:27 Male asks female's status\n18:27 Female responds (brief)"); }
            if (arg.Contains("hold")) { On("HoldPromptBox", true); Txt("HoldPromptText", "HOLD E  OFFER REASSURANCE TO CLAIRE"); Txt("HoldKeyText", "E"); Txt("HoldProgressText", "HOLD TO ACT  00%"); } }
        if (kind == "insp") { bool choice = arg == "choice"; On("FullscreenSelectionDimmer", choice); On("FieldUnitDialogueSurface", !choice); On("DispositionChoiceRoot", choice); Txt("Status", "COMPANION UNIT 17F-03  ·  LOCAL INSPECTION");
            var fu = Find("FieldUnitDialogueSurface"); if (fu != null) foreach (var t in fu.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (t.name == "Speaker") t.text = "Field Unit"; if (t.name == "Body") t.text = "The inspection manual recommends remotely restarting the unit and launching the partner-repair module. That significantly reduces the projected risk."; t.maxVisibleCharacters = 99999; t.alpha = 1f; } }
        if (kind == "term") { On("TerminalOffOverlay", false); On("TerminalBootOverlay", false); On("KeyboardNavigationRoot", true); var parts = arg.Split(':'); if (parts.Length > 1) { var cr = Find("TerminalContentRoot"); if (cr != null) foreach (UnityEngine.Transform c in cr) c.gameObject.SetActive(c.name.Contains(parts[1])); } }
        foreach (var cv in holder.GetComponentsInChildren<UnityEngine.Canvas>(true)) { cv.additionalShaderChannels |= UnityEngine.AdditionalCanvasShaderChannels.TexCoord1 | UnityEngine.AdditionalCanvasShaderChannels.Normal | UnityEngine.AdditionalCanvasShaderChannels.Tangent; if (cv.isRootCanvas) { cv.renderMode = UnityEngine.RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 1f; } }
        foreach (var typ in holder.GetComponentsInChildren<HearthUiTypography>(true)) typ.Apply();
        foreach (var t in holder.GetComponentsInChildren<UnityEngine.Transform>(true)) t.gameObject.layer = 5;
        foreach (var lr in holder.GetComponentsInChildren<UnityEngine.RectTransform>(true)) UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(lr);
        UnityEngine.Canvas.ForceUpdateCanvases();
        foreach (var k in holder.GetComponentsInChildren<HearthUiKeycapFollower>(true)) k.Refresh();
        UnityEngine.Canvas.ForceUpdateCanvases();
        cam.Render();
        var prev = UnityEngine.RenderTexture.active; UnityEngine.RenderTexture.active = rt; tex.ReadPixels(new UnityEngine.Rect(0, 0, Wd, Ht), 0, 0); tex.Apply(); UnityEngine.RenderTexture.active = prev;
        System.IO.File.WriteAllBytes(outDir + "/" + name + "SUFFIX.jpg", UnityEngine.ImageConversion.EncodeToJPG(tex, 90)); done++;
        foreach (var t in temps) if (t != null) UnityEngine.Object.DestroyImmediate(t); temps.Clear();
    }
} finally { foreach (var t in temps) if (t != null) UnityEngine.Object.DestroyImmediate(t); UnityEngine.Object.DestroyImmediate(camGo); rt.Release(); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex); }
return "rendered " + done + " " + log + " dirty=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
