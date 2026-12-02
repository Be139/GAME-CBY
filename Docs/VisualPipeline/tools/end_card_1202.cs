// 2026-12-02: builds the end card shown after the 17F04 epilogue and wires it to the finale (safe to run again).
// Object: Gameplay/Finale_17F04/UI/EndCard_17F04 — overlay canvas, band EndCard=9200 (above Epilogue 9100),
// black backdrop, "HEARTH" (scene-card size), "Thank you for playing." (dialogue font) and the key hint
// "SPACE  PLAY AGAIN    ESC  QUIT" in the same style as the intro skip hint. Fonts/sizes come from Hearth_UiV2Theme
// through HearthUiTypography. HearthEndCardController lives on the root; Hearth17F04FinaleController.endCard points at it.
var themePath = "Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset";
var parentPath = "Gameplay/Finale_17F04/UI";
var sb = new System.Text.StringBuilder();
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>(themePath);
if (theme == null) return "theme missing";
var parent = UnityEngine.GameObject.Find(parentPath);
if (parent == null) return "parent missing: " + parentPath;
var primary = new UnityEngine.Color(0.843f, 0.902f, 0.965f, 1f);

UnityEngine.Transform rootT = parent.transform.Find("EndCard_17F04");
UnityEngine.GameObject root;
if (rootT == null) {
    root = new UnityEngine.GameObject("EndCard_17F04", typeof(UnityEngine.RectTransform));
    UnityEditor.Undo.RegisterCreatedObjectUndo(root, "end card");
    root.transform.SetParent(parent.transform, false); root.layer = parent.layer; sb.Append("created EndCard_17F04\n");
} else { root = rootT.gameObject; sb.Append("reusing EndCard_17F04\n"); }
root.SetActive(true);
System.Func<UnityEngine.GameObject, System.Type, UnityEngine.Component> need = (go, t) => { UnityEngine.Component c = go.GetComponent(t); if (c == null) c = go.AddComponent(t); return c; };
var canvas = (UnityEngine.Canvas)need(root, typeof(UnityEngine.Canvas)); canvas.renderMode = UnityEngine.RenderMode.ScreenSpaceOverlay;
var scaler = (UnityEngine.UI.CanvasScaler)need(root, typeof(UnityEngine.UI.CanvasScaler));
scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new UnityEngine.Vector2(1920f, 1080f);
scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0f;
var group = (UnityEngine.CanvasGroup)need(root, typeof(UnityEngine.CanvasGroup)); group.alpha = 0f; group.interactable = false; group.blocksRaycasts = false;
var order = (HearthUiCanvasOrder)need(root, typeof(HearthUiCanvasOrder)); order.Configure(HearthUiCanvasBand.EndCard, true);

System.Func<string, UnityEngine.GameObject> child = name => {
    var t = root.transform.Find(name); if (t != null) return t.gameObject;
    var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); go.transform.SetParent(root.transform, false); go.layer = root.layer; return go; };
System.Action<UnityEngine.GameObject, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.Vector2> place = (go, aMin, aMax, pos, size) => {
    var r = (UnityEngine.RectTransform)go.transform; r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = new UnityEngine.Vector2(0.5f, 0.5f); r.anchoredPosition = pos; r.sizeDelta = size; };

var backdrop = child("Backdrop"); place(backdrop, UnityEngine.Vector2.zero, UnityEngine.Vector2.one, UnityEngine.Vector2.zero, UnityEngine.Vector2.zero);
var img = (UnityEngine.UI.Image)need(backdrop, typeof(UnityEngine.UI.Image)); img.color = UnityEngine.Color.black; img.raycastTarget = false;
backdrop.transform.SetSiblingIndex(0);

System.Func<string, string, UnityEngine.Color, float, TMPro.TextMeshProUGUI> text = (name, content, color, spacing) => {
    var go = child(name); var t = (TMPro.TextMeshProUGUI)need(go, typeof(TMPro.TextMeshProUGUI));
    t.text = content; t.color = color; t.characterSpacing = spacing; t.alignment = TMPro.TextAlignmentOptions.Center; t.raycastTarget = false; t.enableWordWrapping = false; return t; };
var title = text("Title", "HEARTH", primary, 30f);
place(title.gameObject, new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0f, 40f), new UnityEngine.Vector2(1200f, 80f));
var thanks = text("Thanks", "Thank you for playing.", new UnityEngine.Color(primary.r, primary.g, primary.b, 0.85f), 0f);
place(thanks.gameObject, new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0.5f, 0.5f), new UnityEngine.Vector2(0f, -28f), new UnityEngine.Vector2(1200f, 60f));
var hint = text("KeyHint", "SPACE  PLAY AGAIN            ESC  QUIT", new UnityEngine.Color(primary.r, primary.g, primary.b, 0.6f), 6f);
place(hint.gameObject, new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(0.5f, 0f), new UnityEngine.Vector2(0f, 96f), new UnityEngine.Vector2(1200f, 40f));

var typo = (HearthUiTypography)need(root, typeof(HearthUiTypography));
typo.Configure(theme, new[] {
    new HearthUiTypography.TextBinding { text = title, role = HearthUiTextRole.Display },
    new HearthUiTypography.TextBinding { text = thanks, role = HearthUiTextRole.Subtitle },
    new HearthUiTypography.TextBinding { text = hint, role = HearthUiTextRole.Caption } });
foreach (var t in new TMPro.TMP_Text[] { title, thanks, hint }) t.enableWordWrapping = false;

var card = (HearthEndCardController)need(root, typeof(HearthEndCardController));
var cso = new UnityEditor.SerializedObject(card); cso.FindProperty("cardGroup").objectReferenceValue = group; cso.ApplyModifiedProperties();

var finale = UnityEngine.Object.FindObjectOfType<Hearth17F04FinaleController>(true);
if (finale == null) return sb + "finale controller missing";
var fso = new UnityEditor.SerializedObject(finale); var ep = fso.FindProperty("endCard");
if (ep == null) return sb + "finale field endCard missing (compile first)";
ep.objectReferenceValue = card; fso.ApplyModifiedProperties();

var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.Append("canvas order " + canvas.sortingOrder + "; fonts " + title.font.name + " " + title.fontSize + " / " + thanks.font.name + " " + thanks.fontSize + " / " + hint.font.name + " " + hint.fontSize + "; finale.endCard set");
return sb.ToString();
