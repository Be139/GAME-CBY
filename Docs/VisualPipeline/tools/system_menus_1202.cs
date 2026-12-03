// 2026-12-02: builds the title screen, the pause menu and the end screen menu, and wires them (safe to run again;
// it reuses existing objects by name). Run in Edit mode with SampleScene open; it saves the scene.
//   Gameplay/UI/TitleScreen   overlay canvas, band SystemMenu=32000: live intro-camera backdrop, HEARTH logo,
//                             START / SETTINGS / QUIT GAME, key hint, version, black cover. HearthTitleScreenController.
//   Gameplay/UI/PauseMenu     overlay canvas, band SystemMenu=32000: dim, PAUSED, rows, key hint. HearthPauseMenuController.
//   Gameplay/Finale_17F04/UI/EndCard_17F04   title, thank-you line (UI font) and RETURN TO TITLE / QUIT GAME.
// Every text uses the game's UI font (Rajdhani via Hearth_UiV2Theme / HearthUiTypography); the logo sets the
// same font asset directly at a larger size. Menus share HearthSystemMenuView (keys, hover, click).
var themePath = "Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset";
var sb = new System.Text.StringBuilder();
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>(themePath);
if (theme == null) return "theme missing";
var primary = theme.Primary;
var amber = theme.Warning;
var moveClip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/Audio/HEARTH/Imported/UI/UI01_GLOBAL_NavigationAndOption_FocusMove_01.mp3");
var confirmClip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/Audio/HEARTH/Imported/UI/UI02_GLOBAL_SinglePressE_ActionConfirm_01.mp3");
var backClip = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.AudioClip>("Assets/Audio/HEARTH/Imported/UI/UI01_GLOBAL_HumanHUDAndTerminal_Close_01.mp3");
var scrimSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>("Assets/UI/HEARTH/V2/StyleKit_1115/UI_Scrim.png");
if (moveClip == null || confirmClip == null || backClip == null) return "ui clips missing";

System.Func<UnityEngine.GameObject, System.Type, UnityEngine.Component> need = (go, t) => { UnityEngine.Component c = go.GetComponent(t); if (c == null) c = go.AddComponent(t); return c; };
System.Func<UnityEngine.Transform, string, UnityEngine.GameObject> child = (parent, name) => {
    var t = parent.Find(name); if (t != null) return t.gameObject;
    var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); go.transform.SetParent(parent, false); go.layer = parent.gameObject.layer; return go; };
System.Action<UnityEngine.GameObject, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2> place = (go, aMin, aMax, pivot, pos, size) => {
    var r = (UnityEngine.RectTransform)go.transform; r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size; };
var mid = new UnityEngine.Vector2(0.5f, 0.5f); var zero = UnityEngine.Vector2.zero; var one = UnityEngine.Vector2.one;
System.Action<UnityEngine.GameObject> stretch = go => place(go, zero, one, mid, zero, zero);
System.Func<UnityEngine.GameObject, UnityEngine.Color, bool, UnityEngine.UI.Image> image = (go, color, raycast) => {
    var img = (UnityEngine.UI.Image)need(go, typeof(UnityEngine.UI.Image)); img.color = color; img.raycastTarget = raycast; return img; };
System.Func<UnityEngine.GameObject, string, UnityEngine.Color, float, TMPro.TextAlignmentOptions, TMPro.TextMeshProUGUI> text = (go, content, color, spacing, align) => {
    var t = (TMPro.TextMeshProUGUI)need(go, typeof(TMPro.TextMeshProUGUI));
    t.text = content; t.color = color; t.characterSpacing = spacing; t.alignment = align; t.raycastTarget = false; t.enableWordWrapping = false; t.overflowMode = TMPro.TextOverflowModes.Overflow; return t; };
System.Func<UnityEngine.Color, float, UnityEngine.Color> fade = (c, a) => new UnityEngine.Color(c.r, c.g, c.b, a);

// Canvas root with the shared settings: overlay, 1920x1080 reference with Expand (nothing is cropped on other aspects).
System.Func<UnityEngine.Transform, string, HearthUiCanvasBand, UnityEngine.GameObject> canvasRoot = (parent, name, band) => {
    var go = child(parent, name); go.SetActive(true);
    var canvas = (UnityEngine.Canvas)need(go, typeof(UnityEngine.Canvas)); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
    var scaler = (UnityEngine.UI.CanvasScaler)need(go, typeof(UnityEngine.UI.CanvasScaler));
    scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);
    scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
    need(go, typeof(UnityEngine.UI.GraphicRaycaster));
    var order = (HearthUiCanvasOrder)need(go, typeof(HearthUiCanvasOrder)); order.Configure(band, true);
    return go; };

// UI sound source that keeps playing while the game is paused (listener pause), on the SFX volume channel.
System.Func<UnityEngine.GameObject, UnityEngine.AudioSource> uiAudio = go => {
    var src = (UnityEngine.AudioSource)need(go, typeof(UnityEngine.AudioSource));
    src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f; src.ignoreListenerPause = true;
    var ch = (HearthAudioChannelSource)need(go, typeof(HearthAudioChannelSource)); ch.Configure(src, HearthAudioChannel.SFX, 0.52f);
    return src; };

// Row template: label + right-hand Value text, both Section role (Rajdhani 28), inactive.
System.Func<UnityEngine.Transform, string, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, TMPro.TextAlignmentOptions, TMPro.TextMeshProUGUI[]> template = (parent, name, anchor, pivot, pos, align) => {
    var go = child(parent, name); go.SetActive(true);
    place(go, anchor, anchor, pivot, pos, new UnityEngine.Vector2(760f, 44f));
    var label = text(go, "OPTION", fade(primary, 0.62f), 8f, align);
    var valueGo = child(go.transform, "Value");
    place(valueGo, new UnityEngine.Vector2(1f, 0.5f), new UnityEngine.Vector2(1f, 0.5f), new UnityEngine.Vector2(1f, 0.5f), zero, new UnityEngine.Vector2(260f, 44f));
    var value = text(valueGo, "", fade(primary, 0.62f), 4f, TMPro.TextAlignmentOptions.Center);
    return new[] { label, value }; };

System.Action<HearthSystemMenuView, UnityEngine.CanvasGroup, TMPro.TMP_Text, TMPro.TMP_Text, UnityEngine.RectTransform, float, UnityEngine.RectTransform, TMPro.TMP_Text, TMPro.TextAlignmentOptions, UnityEngine.AudioSource> wireView =
    (view, group, heading, detail, tmpl, step, line, hint, plainAlign, src) => {
    var so = new UnityEditor.SerializedObject(view);
    so.FindProperty("group").objectReferenceValue = group;
    so.FindProperty("heading").objectReferenceValue = heading;
    so.FindProperty("detail").objectReferenceValue = detail;
    so.FindProperty("itemTemplate").objectReferenceValue = tmpl;
    so.FindProperty("itemStep").floatValue = step;
    so.FindProperty("selectionLine").objectReferenceValue = line;
    so.FindProperty("keyHint").objectReferenceValue = hint;
    so.FindProperty("plainAlignment").intValue = (int)plainAlign;
    so.FindProperty("settingAlignment").intValue = (int)TMPro.TextAlignmentOptions.Left;
    so.FindProperty("normalColor").colorValue = fade(primary, 0.62f);
    so.FindProperty("selectedColor").colorValue = amber;
    so.FindProperty("uiAudio").objectReferenceValue = src;
    so.FindProperty("moveClip").objectReferenceValue = moveClip;
    so.FindProperty("confirmClip").objectReferenceValue = confirmClip;
    so.FindProperty("backClip").objectReferenceValue = backClip;
    so.ApplyModifiedPropertiesWithoutUndo(); };

var uiParent = UnityEngine.GameObject.Find("Gameplay/UI");
if (uiParent == null) return "Gameplay/UI missing";
var intro = UnityEngine.Object.FindObjectOfType<HearthIntroCinematic>(true);
var coordinator = UnityEngine.Object.FindObjectOfType<HearthUiStateCoordinator>(true);
var controlLock = UnityEngine.Object.FindObjectOfType<HearthPlayerControlLock>(true);
var humanHud = UnityEngine.Object.FindObjectOfType<HearthFirstPersonHudController>(true);
var inspection = UnityEngine.Object.FindObjectOfType<Hearth17F03InspectionPanel>(true);
var challenge = UnityEngine.Object.FindObjectOfType<HearthVirusPopupShutdownChallenge>(true);
var lobby = UnityEngine.Object.FindObjectOfType<HearthLobbyFlowController>(true);
if (intro == null || coordinator == null || controlLock == null || humanHud == null || lobby == null) return "scene references missing";

// ---------------- Title screen ----------------
var title = canvasRoot(uiParent.transform, "TitleScreen", HearthUiCanvasBand.SystemMenu);
var titleGroup = (UnityEngine.CanvasGroup)need(title, typeof(UnityEngine.CanvasGroup)); titleGroup.alpha = 0f; titleGroup.blocksRaycasts = false; titleGroup.interactable = false;
var backdropGo = child(title.transform, "Backdrop"); stretch(backdropGo);
var backdrop = (UnityEngine.UI.RawImage)need(backdropGo, typeof(UnityEngine.UI.RawImage)); backdrop.color = UnityEngine.Color.white; backdrop.raycastTarget = false; backdrop.texture = null;
var shadeGo = child(title.transform, "Shade"); stretch(shadeGo); image(shadeGo, new UnityEngine.Color(0f, 0f, 0f, 0.30f), false);
var scrimGo = child(title.transform, "LeftScrim");
place(scrimGo, new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), mid, new UnityEngine.Vector2(470f, -20f), new UnityEngine.Vector2(1500f, 1150f));
var scrim = image(scrimGo, new UnityEngine.Color(0f, 0f, 0f, 0.62f), false); scrim.sprite = scrimSprite; scrim.type = UnityEngine.UI.Image.Type.Simple;
var logoGo = child(title.transform, "Logo");
place(logoGo, new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(152f, 170f), new UnityEngine.Vector2(1200f, 150f));
var logo = text(logoGo, "HEARTH", primary, 24f, TMPro.TextAlignmentOptions.Left);
logo.font = theme.UiFontAsset; logo.fontSize = 124f; logo.fontStyle = TMPro.FontStyles.Normal; logo.enableAutoSizing = false;
var titleRuleGo = child(title.transform, "Rule");
place(titleRuleGo, new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(164f, 84f), new UnityEngine.Vector2(520f, 2f));
image(titleRuleGo, fade(primary, 0.35f), false);
var titleHeadingGo = child(title.transform, "Heading");
place(titleHeadingGo, new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(164f, 48f), new UnityEngine.Vector2(760f, 30f));
var titleHeading = text(titleHeadingGo, "SETTINGS", fade(primary, 0.7f), 10f, TMPro.TextAlignmentOptions.Left);
var titleTmpl = template(title.transform, "ItemTemplate", new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(164f, -10f), TMPro.TextAlignmentOptions.Left);
var titleLineGo = child(title.transform, "SelectionLine"); place(titleLineGo, mid, mid, mid, zero, new UnityEngine.Vector2(120f, 2f)); image(titleLineGo, amber, false);
var titleHintGo = child(title.transform, "KeyHint");
place(titleHintGo, zero, zero, new UnityEngine.Vector2(0f, 0.5f), new UnityEngine.Vector2(160f, 72f), new UnityEngine.Vector2(1200f, 32f));
var titleHint = text(titleHintGo, "", fade(primary, 0.6f), 6f, TMPro.TextAlignmentOptions.Left);
var versionGo = child(title.transform, "Version");
place(versionGo, new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(1f, 0f), new UnityEngine.Vector2(1f, 0.5f), new UnityEngine.Vector2(-160f, 72f), new UnityEngine.Vector2(400f, 32f));
var version = text(versionGo, "v" + UnityEditor.PlayerSettings.bundleVersion, fade(primary, 0.4f), 6f, TMPro.TextAlignmentOptions.Right);
var coverGo = child(title.transform, "BlackCover"); stretch(coverGo); image(coverGo, UnityEngine.Color.black, false);
var cover = (UnityEngine.CanvasGroup)need(coverGo, typeof(UnityEngine.CanvasGroup)); cover.alpha = 1f; cover.blocksRaycasts = false; cover.interactable = false;
coverGo.transform.SetAsLastSibling();
var titleSrc = uiAudio(title);
var titleTypo = (HearthUiTypography)need(title, typeof(HearthUiTypography));
titleTypo.Configure(theme, new[] {
    new HearthUiTypography.TextBinding { text = titleHeading, role = HearthUiTextRole.Label },
    new HearthUiTypography.TextBinding { text = titleTmpl[0], role = HearthUiTextRole.Section },
    new HearthUiTypography.TextBinding { text = titleTmpl[1], role = HearthUiTextRole.Section },
    new HearthUiTypography.TextBinding { text = titleHint, role = HearthUiTextRole.Caption },
    new HearthUiTypography.TextBinding { text = version, role = HearthUiTextRole.Caption } });
foreach (var t in new TMPro.TMP_Text[] { titleHeading, titleTmpl[0], titleTmpl[1], titleHint, version }) t.enableWordWrapping = false;
var titleView = (HearthSystemMenuView)need(title, typeof(HearthSystemMenuView));
wireView(titleView, titleGroup, titleHeading, null, (UnityEngine.RectTransform)titleTmpl[0].transform, 56f, (UnityEngine.RectTransform)titleLineGo.transform, titleHint, TMPro.TextAlignmentOptions.Left, titleSrc);
titleTmpl[0].gameObject.SetActive(false);
var titleCtl = (HearthTitleScreenController)need(title, typeof(HearthTitleScreenController));
var introSo = new UnityEditor.SerializedObject(intro);
var suspend = introSo.FindProperty("camerasToSuspend");
var tso = new UnityEditor.SerializedObject(titleCtl);
tso.FindProperty("view").objectReferenceValue = titleView;
tso.FindProperty("rootGroup").objectReferenceValue = titleGroup;
tso.FindProperty("blackCover").objectReferenceValue = cover;
tso.FindProperty("backdrop").objectReferenceValue = backdrop;
tso.FindProperty("versionText").objectReferenceValue = version;
tso.FindProperty("introCinematic").objectReferenceValue = intro;
tso.FindProperty("uiCoordinator").objectReferenceValue = coordinator;
var tsus = tso.FindProperty("camerasToSuspend"); tsus.arraySize = suspend.arraySize;
for (int i = 0; i < suspend.arraySize; i++) tsus.GetArrayElementAtIndex(i).objectReferenceValue = suspend.GetArrayElementAtIndex(i).objectReferenceValue;
tso.ApplyModifiedPropertiesWithoutUndo();
var lso = new UnityEditor.SerializedObject(lobby); lso.FindProperty("titleScreen").objectReferenceValue = titleCtl; lso.ApplyModifiedPropertiesWithoutUndo();
sb.Append("title built; suspends " + suspend.arraySize + " camera(s)\n");

// ---------------- Pause menu ----------------
var pause = canvasRoot(uiParent.transform, "PauseMenu", HearthUiCanvasBand.SystemMenu);
var pauseGroup = (UnityEngine.CanvasGroup)need(pause, typeof(UnityEngine.CanvasGroup)); pauseGroup.alpha = 0f; pauseGroup.blocksRaycasts = false; pauseGroup.interactable = false;
var dimGo = child(pause.transform, "Dim"); stretch(dimGo); image(dimGo, new UnityEngine.Color(0f, 0f, 0f, 0.76f), true);
var pHeadGo = child(pause.transform, "Heading"); place(pHeadGo, mid, mid, mid, new UnityEngine.Vector2(0f, 236f), new UnityEngine.Vector2(1200f, 64f));
var pHead = text(pHeadGo, "PAUSED", primary, 24f, TMPro.TextAlignmentOptions.Center);
var pRuleGo = child(pause.transform, "Rule"); place(pRuleGo, mid, mid, mid, new UnityEngine.Vector2(0f, 194f), new UnityEngine.Vector2(420f, 2f)); image(pRuleGo, fade(primary, 0.35f), false);
var pDetailGo = child(pause.transform, "Detail"); place(pDetailGo, mid, mid, mid, new UnityEngine.Vector2(0f, 146f), new UnityEngine.Vector2(1200f, 40f));
var pDetail = text(pDetailGo, "", fade(primary, 0.8f), 1f, TMPro.TextAlignmentOptions.Center);
var pTmpl = template(pause.transform, "ItemTemplate", mid, mid, new UnityEngine.Vector2(0f, 72f), TMPro.TextAlignmentOptions.Center);
var pLineGo = child(pause.transform, "SelectionLine"); place(pLineGo, mid, mid, mid, zero, new UnityEngine.Vector2(120f, 2f)); image(pLineGo, amber, false);
var pHintGo = child(pause.transform, "KeyHint"); place(pHintGo, new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(0.5f, 0f), mid, new UnityEngine.Vector2(0f, 96f), new UnityEngine.Vector2(1600f, 32f));
var pHint = text(pHintGo, "", fade(primary, 0.6f), 6f, TMPro.TextAlignmentOptions.Center);
var pauseSrc = uiAudio(pause);
var pTypo = (HearthUiTypography)need(pause, typeof(HearthUiTypography));
pTypo.Configure(theme, new[] {
    new HearthUiTypography.TextBinding { text = pHead, role = HearthUiTextRole.Display },
    new HearthUiTypography.TextBinding { text = pDetail, role = HearthUiTextRole.Body },
    new HearthUiTypography.TextBinding { text = pTmpl[0], role = HearthUiTextRole.Section },
    new HearthUiTypography.TextBinding { text = pTmpl[1], role = HearthUiTextRole.Section },
    new HearthUiTypography.TextBinding { text = pHint, role = HearthUiTextRole.Caption } });
foreach (var t in new TMPro.TMP_Text[] { pHead, pDetail, pTmpl[0], pTmpl[1], pHint }) t.enableWordWrapping = false;
var pView = (HearthSystemMenuView)need(pause, typeof(HearthSystemMenuView));
wireView(pView, pauseGroup, pHead, pDetail, (UnityEngine.RectTransform)pTmpl[0].transform, 58f, (UnityEngine.RectTransform)pLineGo.transform, pHint, TMPro.TextAlignmentOptions.Center, pauseSrc);
pTmpl[0].gameObject.SetActive(false);
var pCtl = (HearthPauseMenuController)need(pause, typeof(HearthPauseMenuController));

// ---------------- End card ----------------
var finaleUi = UnityEngine.GameObject.Find("Gameplay/Finale_17F04/UI");
var endT = finaleUi != null ? finaleUi.transform.Find("EndCard_17F04") : null;
if (endT == null) return sb + "EndCard_17F04 missing";
var end = endT.gameObject;
var endScaler = end.GetComponent<UnityEngine.UI.CanvasScaler>(); endScaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
need(end, typeof(UnityEngine.UI.GraphicRaycaster));
var endTitle = end.transform.Find("Title").GetComponent<TMPro.TextMeshProUGUI>();
place(endTitle.gameObject, mid, mid, mid, new UnityEngine.Vector2(0f, 116f), new UnityEngine.Vector2(1200f, 80f));
var thanks = end.transform.Find("Thanks").GetComponent<TMPro.TextMeshProUGUI>();
place(thanks.gameObject, mid, mid, mid, new UnityEngine.Vector2(0f, 44f), new UnityEngine.Vector2(1200f, 56f));
thanks.characterSpacing = 3f; thanks.color = fade(primary, 0.85f);
var endHint = end.transform.Find("KeyHint").GetComponent<TMPro.TextMeshProUGUI>(); endHint.text = "";
var eTmpl = template(end.transform, "ItemTemplate", mid, mid, new UnityEngine.Vector2(0f, -70f), TMPro.TextAlignmentOptions.Center);
var eLineGo = child(end.transform, "SelectionLine"); place(eLineGo, mid, mid, mid, zero, new UnityEngine.Vector2(120f, 2f)); image(eLineGo, amber, false);
var endSrc = uiAudio(end);
var eTypo = (HearthUiTypography)need(end, typeof(HearthUiTypography));
eTypo.Configure(theme, new[] {
    new HearthUiTypography.TextBinding { text = endTitle, role = HearthUiTextRole.Display },
    new HearthUiTypography.TextBinding { text = thanks, role = HearthUiTextRole.Heading },
    new HearthUiTypography.TextBinding { text = endHint, role = HearthUiTextRole.Caption },
    new HearthUiTypography.TextBinding { text = eTmpl[0], role = HearthUiTextRole.Section },
    new HearthUiTypography.TextBinding { text = eTmpl[1], role = HearthUiTextRole.Section } });
foreach (var t in new TMPro.TMP_Text[] { endTitle, thanks, endHint, eTmpl[0], eTmpl[1] }) t.enableWordWrapping = false;
var eView = (HearthSystemMenuView)need(end, typeof(HearthSystemMenuView));
wireView(eView, null, null, null, (UnityEngine.RectTransform)eTmpl[0].transform, 56f, (UnityEngine.RectTransform)eLineGo.transform, endHint, TMPro.TextAlignmentOptions.Center, endSrc);
eTmpl[0].gameObject.SetActive(false);
var endCtl = end.GetComponent<HearthEndCardController>();
var eso = new UnityEditor.SerializedObject(endCtl); eso.FindProperty("menu").objectReferenceValue = eView; eso.ApplyModifiedPropertiesWithoutUndo();

// pause controller references
var pso = new UnityEditor.SerializedObject(pCtl);
pso.FindProperty("view").objectReferenceValue = pView;
pso.FindProperty("uiCoordinator").objectReferenceValue = coordinator;
pso.FindProperty("playerControlLock").objectReferenceValue = controlLock;
pso.FindProperty("humanHud").objectReferenceValue = humanHud;
pso.FindProperty("inspectionPanel").objectReferenceValue = inspection;
pso.FindProperty("shutdownChallenge").objectReferenceValue = challenge;
pso.FindProperty("titleScreen").objectReferenceValue = titleCtl;
pso.FindProperty("endCard").objectReferenceValue = endCtl;
pso.ApplyModifiedPropertiesWithoutUndo();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.Append("pause built; end card rebuilt; fonts: logo " + logo.font.name + " " + logo.fontSize + ", item " + pTmpl[0].font.name + " " + pTmpl[0].fontSize + ", thanks " + thanks.font.name + " " + thanks.fontSize + ", hint " + pHint.font.name + " " + pHint.fontSize);
return sb.ToString();
