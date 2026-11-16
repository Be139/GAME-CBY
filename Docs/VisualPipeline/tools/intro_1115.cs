// 2026-11-15 opening camera sequence: builds Gameplay/IntroCinematic (camera, shot anchors, overlay canvas), fills HearthIntroCinematic and links it to the lobby flow.
// Rebuilds the whole object on every run: shot anchors moved by hand are lost if this runs again, so after the first run adjust shots in the Inspector instead.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
float F17 = 111.68f, FG = 0.2f;
System.Func<float, float, float, float, UnityEngine.Vector3> FP = (fy, u, y, v) => new UnityEngine.Vector3(-2312f + 0.93106f * u - 0.36488f * v, fy + y, 595.6f + 0.36488f * u + 0.93106f * v);
HearthLobbyFlowController flow = null; foreach (var c in UnityEngine.Object.FindObjectsOfType<HearthLobbyFlowController>(true)) flow = c;
if (flow == null) return "no lobby flow";
var flowSo = new UnityEditor.SerializedObject(flow);
var startView = flowSo.FindProperty("lobbyStartCameraAnchor").objectReferenceValue as UnityEngine.Transform;
var humanCam = flowSo.FindProperty("humanCamera").objectReferenceValue as UnityEngine.Camera;
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>("Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset");
var gameplay = UnityEngine.GameObject.Find("Gameplay"); if (gameplay == null) return "no Gameplay root";
var old = gameplay.transform.Find("IntroCinematic"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
var root = new UnityEngine.GameObject("IntroCinematic"); root.transform.SetParent(gameplay.transform, false);
var intro = root.AddComponent<HearthIntroCinematic>();
// camera
var camGo = new UnityEngine.GameObject("IntroCamera"); camGo.transform.SetParent(root.transform, false);
var cam = camGo.AddComponent<UnityEngine.Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.farClipPlane = 3000f; cam.allowHDR = true; cam.fieldOfView = 40f; cam.depth = -10f;
var acd = camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); acd.renderPostProcessing = true; acd.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing; acd.antialiasingQuality = UnityEngine.Rendering.Universal.AntialiasingQuality.High; acd.volumeLayerMask = 1;
// shots: label, floorY, from, lookFrom, to, lookTo, fovFrom, fovTo, seconds
var shotsGo = new UnityEngine.GameObject("Shots"); shotsGo.transform.SetParent(root.transform, false);
var defs = new object[][] {
    // lengths follow the narration (seven lines, 66 s with lead and tail): each cut lands on or near a line change
    new object[] { "City", 0f, new[] { 75f, 150f, -205f }, new[] { -5f, 105f, -15f }, new[] { 52f, 128f, -150f }, new[] { -5f, 110f, -15f }, 36f, 36f, 6.9f },
    new object[] { "Street", 0f, new[] { 34f, 1.6f, 38f }, new[] { 12f, 3.5f, 14f }, new[] { 31f, 1.7f, 24f }, new[] { 10f, 3f, 8f }, 45f, 45f, 6.6f },
    new object[] { "LobbyService", FG, new[] { 13f, 1.7f, -3f }, new[] { 2f, 1.3f, 2f }, new[] { 8.5f, 1.5f, -1.5f }, new[] { 1.9f, 1.1f, 0.6f }, 40f, 40f, 6.5f },
    new object[] { "NoahRoom", F17, new[] { -1.7f, 1.15f, -1.2f }, new[] { 0.3f, 0.6f, 1.4f }, new[] { -0.9f, 0.95f, -0.3f }, new[] { 0.4f, 0.6f, 1.5f }, 45f, 45f, 7.2f },
    new object[] { "Unit17F03", F17, new[] { -11.3f, 1.5f, -4.2f }, new[] { -15.06f, 0.95f, -3.19f }, new[] { -12.6f, 1.25f, -3.9f }, new[] { -15.06f, 1.0f, -3.19f }, 42f, 42f, 7.3f },
    new object[] { "SkyLounge", F17, new[] { -8f, 1.6f, -14.2f }, new[] { -15f, 1.4f, -23f }, new[] { -8f, 1.6f, -17f }, new[] { -15f, 1.5f, -23.5f }, 44f, 40f, 6.8f },
    new object[] { "Corridor", F17, new[] { -8.2f, 1.5f, 8f }, new[] { -8.0f, 1.35f, -12f }, new[] { -8.15f, 1.5f, 3.5f }, new[] { -7.9f, 1.4f, -12f }, 50f, 50f, 7.1f },
    new object[] { "LobbyWide", FG, new[] { 4.5f, 1.7f, 9.5f }, new[] { 26f, 2.2f, 12.5f }, new[] { 9f, 1.6f, 13f }, new[] { 27f, 1.8f, 15f }, 50f, 48f, 10.1f },
    new object[] { "LobbyArrival", FG, new[] { 15.5f, 2.2f, 28.2f }, new[] { 6f, 1.8f, 4f }, null, null, 45f, humanCam != null ? humanCam.fieldOfView : 60f, 7.7f } };
var so = new UnityEditor.SerializedObject(intro);
var shotsProp = so.FindProperty("shots"); shotsProp.arraySize = defs.Length;
for (int i = 0; i < defs.Length; i++) {
    var d = defs[i]; float fy = (float)d[1]; string label = (string)d[0]; string n = "Shot" + (i + 1).ToString("00") + "_" + label;
    var a = new UnityEngine.GameObject(n + "_A"); a.transform.SetParent(shotsGo.transform, false); var pa = (float[])d[2]; var la = (float[])d[3]; a.transform.position = FP(fy, pa[0], pa[1], pa[2]); a.transform.LookAt(FP(fy, la[0], la[1], la[2]));
    UnityEngine.Transform bT;
    if (d[4] == null) bT = startView; else { var b = new UnityEngine.GameObject(n + "_B"); b.transform.SetParent(shotsGo.transform, false); var pb = (float[])d[4]; var lb = (float[])d[5]; b.transform.position = FP(fy, pb[0], pb[1], pb[2]); b.transform.LookAt(FP(fy, lb[0], lb[1], lb[2])); bT = b.transform; }
    var sp = shotsProp.GetArrayElementAtIndex(i);
    sp.FindPropertyRelative("label").stringValue = label; sp.FindPropertyRelative("from").objectReferenceValue = a.transform; sp.FindPropertyRelative("to").objectReferenceValue = bT;
    sp.FindPropertyRelative("fovFrom").floatValue = (float)d[6]; sp.FindPropertyRelative("fovTo").floatValue = (float)d[7]; sp.FindPropertyRelative("seconds").floatValue = (float)d[8];
    sp.FindPropertyRelative("ease").animationCurveValue = UnityEngine.AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    sp.FindPropertyRelative("fadeInSeconds").floatValue = i == 0 ? 1.2f : 0.6f; sp.FindPropertyRelative("fadeOutSeconds").floatValue = i == defs.Length - 1 ? 0.8f : 0.6f;
    sp.FindPropertyRelative("speaker").stringValue = ""; sp.FindPropertyRelative("caption").stringValue = ""; }
// overlay canvas
var cvGo = new UnityEngine.GameObject("IntroOverlayCanvas", typeof(UnityEngine.RectTransform)); cvGo.layer = 5; cvGo.transform.SetParent(root.transform, false);
var canvas = cvGo.AddComponent<UnityEngine.Canvas>(); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
var scaler = cvGo.AddComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
cvGo.AddComponent<HearthUiCanvasOrder>().Configure(HearthUiCanvasBand.IntroCinematic, true);
canvas.additionalShaderChannels |= UnityEngine.AdditionalCanvasShaderChannels.TexCoord1 | UnityEngine.AdditionalCanvasShaderChannels.Normal | UnityEngine.AdditionalCanvasShaderChannels.Tangent;
System.Func<string, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.RectTransform> Rect = (name, min, max) => { var g = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); g.layer = 5; var rt = (UnityEngine.RectTransform)g.transform; rt.SetParent(cvGo.transform, false); rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = UnityEngine.Vector2.zero; rt.offsetMax = UnityEngine.Vector2.zero; return rt; };
var screen = Rect("Screen", UnityEngine.Vector2.zero, UnityEngine.Vector2.one).gameObject.AddComponent<UnityEngine.UI.RawImage>(); screen.color = UnityEngine.Color.white; screen.raycastTarget = false;
var top = Rect("LetterboxTop", new UnityEngine.Vector2(0f, 0.872f), UnityEngine.Vector2.one); var ti = top.gameObject.AddComponent<UnityEngine.UI.Image>(); ti.color = UnityEngine.Color.black; ti.raycastTarget = false;
var bot = Rect("LetterboxBottom", UnityEngine.Vector2.zero, new UnityEngine.Vector2(1f, 0.128f)); var bi = bot.gameObject.AddComponent<UnityEngine.UI.Image>(); bi.color = UnityEngine.Color.black; bi.raycastTarget = false;
System.Func<string, UnityEngine.Vector2, UnityEngine.Vector2, TMPro.TMP_FontAsset, float, TMPro.TextAlignmentOptions, UnityEngine.Color, TMPro.TextMeshProUGUI> Text = (name, min, max, font, size, align, col) => { var rt = Rect(name, min, max); var t = rt.gameObject.AddComponent<TMPro.TextMeshProUGUI>(); if (font != null) t.font = font; t.fontSize = size; t.alignment = align; t.color = col; t.raycastTarget = false; t.enableWordWrapping = true; t.text = ""; return t; };
var ink = new UnityEngine.Color(0.843f, 0.902f, 0.965f, 1f);
// captions sit in the lower bar area, centred, one comfortable line length wide
var speaker = Text("SpeakerText", new UnityEngine.Vector2(0.24f, 0.118f), new UnityEngine.Vector2(0.76f, 0.150f), theme != null ? theme.UiFontAsset : null, 20f, TMPro.TextAlignmentOptions.Bottom, new UnityEngine.Color(0.47f, 0.667f, 0.863f, 1f));
var caption = Text("CaptionText", new UnityEngine.Vector2(0.24f, 0.030f), new UnityEngine.Vector2(0.76f, 0.112f), theme != null ? theme.DialogueFontAsset : null, 28f, TMPro.TextAlignmentOptions.Top, ink);
var skip = Text("SkipHintText", new UnityEngine.Vector2(0.80f, 0.905f), new UnityEngine.Vector2(0.975f, 0.955f), theme != null ? theme.UiFontAsset : null, 18f, TMPro.TextAlignmentOptions.Right, ink); skip.text = "SPACE   SKIP"; skip.alpha = 0.6f;
var black = Rect("BlackFade", UnityEngine.Vector2.zero, UnityEngine.Vector2.one); var bki = black.gameObject.AddComponent<UnityEngine.UI.Image>(); bki.color = UnityEngine.Color.black; bki.raycastTarget = false; var blackGroup = black.gameObject.AddComponent<UnityEngine.CanvasGroup>(); blackGroup.alpha = 1f; blackGroup.blocksRaycasts = false; blackGroup.interactable = false;
so.FindProperty("introCamera").objectReferenceValue = cam; so.FindProperty("overlayCanvas").objectReferenceValue = canvas; so.FindProperty("screenImage").objectReferenceValue = screen; so.FindProperty("blackFade").objectReferenceValue = blackGroup;
so.FindProperty("letterboxTop").objectReferenceValue = top; so.FindProperty("letterboxBottom").objectReferenceValue = bot; so.FindProperty("speakerText").objectReferenceValue = speaker; so.FindProperty("captionText").objectReferenceValue = caption; so.FindProperty("skipHintText").objectReferenceValue = skip;
var susp = so.FindProperty("camerasToSuspend"); susp.arraySize = humanCam != null ? 1 : 0; if (humanCam != null) susp.GetArrayElementAtIndex(0).objectReferenceValue = humanCam;
so.ApplyModifiedPropertiesWithoutUndo();
cvGo.SetActive(false);
flowSo.FindProperty("introCinematic").objectReferenceValue = intro; flowSo.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(flow); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(flow);
intro.PoseAtTime(0f);
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
sb.AppendLine("shots " + defs.Length + " total " + intro.TotalSeconds + " s; startView=" + (startView != null) + " humanCam=" + (humanCam != null) + " theme=" + (theme != null) + " saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
