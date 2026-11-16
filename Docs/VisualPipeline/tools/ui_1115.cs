// 2026-11-15 UI hierarchy pass. Content, bindings and controllers are untouched; this only changes sizes, positions and type roles. Absolute values, safe to run again.
//   type scale   theme: Heading 30, Section 24, Body 24, Label 20, Caption 18; speaker names 22 (were 34); companion identity 24
//   dialogue     scene MinLoopSubtitlePlayer rects: formal box lower, narrower and shorter; Field Unit side box smaller
//   human HUD    identity line takes the Section size; interaction prompt narrower and lower; faint lens corners added
//   companion    status / decision / data panels narrower, hold prompt smaller and lower, stray Oxanium labels back to the theme font
//   inspection   Field Unit dialogue surface narrower and lower
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var sb = new System.Text.StringBuilder();
System.Func<float, float, UnityEngine.Vector2> V2 = (x, y) => new UnityEngine.Vector2(x, y);
// ---- theme and subtitle style ----
var theme = UnityEditor.AssetDatabase.LoadAssetAtPath<HearthUiThemeProfile>("Assets/UI/HEARTH/V2/Profiles/Hearth_UiV2Theme.asset");
var tso = new UnityEditor.SerializedObject(theme);
tso.FindProperty("headingSize").floatValue = 30f; tso.FindProperty("sectionSize").floatValue = 24f; tso.FindProperty("speakerFontSize").floatValue = 22f;
tso.FindProperty("terminalDialogueSpeakerFontSize").floatValue = 22f; tso.FindProperty("companionIdentityValueFontSize").floatValue = 24f;
tso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(theme);
var style = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Data/MinLoop/UI/Hearth_SubtitleStyle.asset");
var sso = new UnityEditor.SerializedObject(style); sso.FindProperty("standardDialogue.speakerFontSize").floatValue = 22f; sso.FindProperty("standardDialogue.speakerMinimumFontSize").floatValue = 22f; sso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(style);
sb.AppendLine("theme and subtitle style set");
// ---- dialogue rects on the scene's subtitle player (1920x1080, top-left origin) ----
foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) { var so = new UnityEditor.SerializedObject(sp); if (so.FindProperty("formalBackdropRect") == null) continue;
    so.FindProperty("formalFrameRect").rectValue = new UnityEngine.Rect(504f, 822f, 912f, 180f); so.FindProperty("formalBackdropRect").rectValue = new UnityEngine.Rect(510f, 828f, 900f, 168f);
    so.FindProperty("formalLeftSpeakerRect").rectValue = new UnityEngine.Rect(504f, 782f, 300f, 40f); so.FindProperty("formalRightSpeakerRect").rectValue = new UnityEngine.Rect(1116f, 782f, 300f, 40f);
    so.FindProperty("formalBodyRect").rectValue = new UnityEngine.Rect(542f, 852f, 836f, 110f); so.FindProperty("formalAdvanceHintRect").rectValue = new UnityEngine.Rect(1162f, 964f, 224f, 24f);
    so.FindProperty("auxiliaryFrameRect").rectValue = new UnityEngine.Rect(1324f, 196f, 540f, 320f); so.FindProperty("auxiliaryBackdropRect").rectValue = new UnityEngine.Rect(1330f, 202f, 528f, 308f);
    so.FindProperty("auxiliarySpeakerRect").rectValue = new UnityEngine.Rect(1354f, 220f, 480f, 34f); so.FindProperty("auxiliaryBodyRect").rectValue = new UnityEngine.Rect(1354f, 266f, 480f, 200f); so.FindProperty("auxiliaryAdvanceHintRect").rectValue = new UnityEngine.Rect(1610f, 478f, 224f, 24f);
    so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(sp); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(sp); sb.AppendLine("dialogue rects on " + sp.name); }
// ---- prefab edits ----
System.Action<UnityEngine.Transform, string, float, float, float, float> Rect = (root, name, x, y, w, h) => { int n = 0; foreach (var t in root.GetComponentsInChildren<UnityEngine.RectTransform>(true)) if (t.name == name) { t.anchoredPosition = V2(x, y); t.sizeDelta = V2(w, h); n++; } if (n != 1) sb.AppendLine("  " + name + " matched " + n); };
System.Func<UnityEngine.Transform, string, UnityEngine.RectTransform> Find = (root, path) => { var parts = path.Split('/'); foreach (var t in root.GetComponentsInChildren<UnityEngine.RectTransform>(true)) { if (t.name != parts[parts.Length - 1]) continue; if (parts.Length == 1 || (t.parent != null && t.parent.name == parts[parts.Length - 2])) return t; } sb.AppendLine("  missing " + path); return null; };
System.Action<UnityEngine.Transform, string, float, float, float, float> RectAt = (root, path, x, y, w, h) => { var t = Find(root, path); if (t != null) { t.anchoredPosition = V2(x, y); t.sizeDelta = V2(w, h); } };
// human HUD
{ var path = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path);
    foreach (var typ in root.GetComponentsInChildren<HearthUiTypography>(true)) { var so = new UnityEditor.SerializedObject(typ); var arr = so.FindProperty("texts"); for (int i = 0; i < arr.arraySize; i++) { var e = arr.GetArrayElementAtIndex(i); var tx = e.FindPropertyRelative("text").objectReferenceValue; if (tx != null && tx.name.StartsWith("Text_004_MIA")) e.FindPropertyRelative("role").enumValueIndex = (int)HearthUiTextRole.Section; } so.ApplyModifiedPropertiesWithoutUndo(); }
    RectAt(root.transform, "PlayerInteractionPrompt", 730f, -884f, 460f, 56f); RectAt(root.transform, "PersistentHud/V2_CurrentTaskBody", 1404f, -90f, 440f, 57f); RectAt(root.transform, "PlayerInteractionPrompt/InteractionText", 18f, 0f, 424f, 56f);
    // lens corners: four faint brackets at the edge of the glasses' field, warm like the rest of Mia's HUD
    var hud = Find(root.transform, "PersistentHud"); if (hud != null) { var oldC = hud.Find("V2_LensCorners"); if (oldC != null) UnityEngine.Object.DestroyImmediate(oldC.gameObject);
        var cg = new UnityEngine.GameObject("V2_LensCorners", typeof(UnityEngine.RectTransform)); cg.layer = hud.gameObject.layer; var crt = (UnityEngine.RectTransform)cg.transform; crt.SetParent(hud, false); crt.anchorMin = V2(0, 0); crt.anchorMax = V2(1, 1); crt.offsetMin = V2(0, 0); crt.offsetMax = V2(0, 0); crt.SetAsFirstSibling();
        var warm = new UnityEngine.Color(0.957f, 0.718f, 0.4f, 0.38f);
        foreach (var c in new[] { new[] { 0f, 1f }, new[] { 1f, 1f }, new[] { 0f, 0f }, new[] { 1f, 0f } }) foreach (bool horiz in new[] { true, false }) {
            var g = new UnityEngine.GameObject("Corner_" + (c[1] > 0.5f ? "T" : "B") + (c[0] > 0.5f ? "R" : "L") + (horiz ? "_H" : "_V"), typeof(UnityEngine.RectTransform)); g.layer = cg.layer; var r = (UnityEngine.RectTransform)g.transform; r.SetParent(crt, false);
            r.anchorMin = r.anchorMax = r.pivot = V2(c[0], c[1]); r.anchoredPosition = V2(c[0] > 0.5f ? -28f : 28f, c[1] > 0.5f ? -28f : 28f); r.sizeDelta = horiz ? V2(30f, 2f) : V2(2f, 30f);
            var im = g.AddComponent<UnityEngine.UI.Image>(); im.color = warm; im.raycastTarget = false; } }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("human HUD saved"); }
// companion HUD
{ var path = "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    RectAt(tr, "V2_StatusPanel", 52f, -160f, 430f, 236f); RectAt(tr, "V2_StatusPanel/V2_StatusTitleText", 24f, -20f, 382f, 34f); RectAt(tr, "V2_StatusPanel/V2_StatusRowsText", 24f, -62f, 382f, 118f); RectAt(tr, "V2_StatusPanel/V2_StatusFooterText", 24f, -194f, 382f, 25f);
    RectAt(tr, "DecisionPanel", 1438f, -160f, 430f, 232f); RectAt(tr, "DecisionPanel/DecisionKickerText", 24f, -20f, 382f, 26f); RectAt(tr, "DecisionPanel/DecisionTitleText", 24f, -50f, 382f, 34f); RectAt(tr, "DecisionPanel/DecisionBodyText", 24f, -94f, 382f, 118f);
    RectAt(tr, "DataStreamView", 58f, -770f, 400f, 196f); RectAt(tr, "DataStreamView/V2_Backplate", 0f, 0f, 400f, 196f); RectAt(tr, "DataStreamView/DataStreamTitleText", 0f, 0f, 347f, 34f); RectAt(tr, "DataStreamView/DataStreamLinesText", 0f, -32f, 373f, 160f);
    RectAt(tr, "HoldPrompt", 660f, -866f, 600f, 132f); RectAt(tr, "HoldPrompt/HoldPromptBox", 24f, -14f, 552f, 60f); RectAt(tr, "HoldPrompt/HoldPromptText", 42f, -27f, 516f, 34f);
    RectAt(tr, "HoldPrompt/HoldKeyText", 211f, -82f, 24f, 25f); RectAt(tr, "HoldPrompt/HoldProgressText", 239f, -81f, 227f, 25f); RectAt(tr, "HoldPrompt/HoldProgressBack", 43f, -110f, 514f, 5f); RectAt(tr, "HoldPrompt/HoldProgressFill", 43f, -110f, 514f, 5f);
    foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.font != null && t.font.name.StartsWith("Oxanium")) { t.font = theme.UiFontAsset; sb.AppendLine("  font back to theme: " + t.name); }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("companion HUD saved"); }
// 17F03 inspection
{ var path = "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    RectAt(tr, "FieldUnitDialogueSurface", 380f, -800f, 1160f, 208f); RectAt(tr, "FieldUnitDialogueSurface/Speaker", 36f, -24f, 1088f, 34f); RectAt(tr, "FieldUnitDialogueSurface/Body", 36f, -66f, 1088f, 112f); RectAt(tr, "FieldUnitDialogueSurface/AdvanceHint", 816f, -176f, 308f, 26f);
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("inspection saved"); }
UnityEditor.AssetDatabase.SaveAssets();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
