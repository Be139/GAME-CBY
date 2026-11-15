// HEARTH UI style pass 1, 2026-11-09. Improves the existing V2 prefabs in place; layout, object names and script references stay as they are.
// Companion unit view: viewfinder frame, REC and feed labels, cyan glass panels with corner brackets, chip prompts. Subtitles: the same glass panel.
// Human glasses HUD: warm hairlines, warm identity and key caps, so switching into the unit's cyan view reads as a change of eyes.
// The three prefabs are copied to E:/GAME-CBY_VisualBackup/ui_backup_1109 before the first change.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string K = "Assets/UI/HEARTH/V2/StyleKit_1109/";
UnityEditor.AssetDatabase.Refresh();
var borders = new System.Collections.Generic.Dictionary<string, UnityEngine.Vector4> {
    { "UI_Panel_System", new UnityEngine.Vector4(20, 20, 20, 20) }, { "UI_Panel_Human", new UnityEngine.Vector4(20, 20, 20, 20) }, { "UI_Viewfinder", new UnityEngine.Vector4(60, 60, 60, 60) },
    { "UI_Chip_System", new UnityEngine.Vector4(10, 10, 10, 10) }, { "UI_Chip_Human", new UnityEngine.Vector4(10, 10, 10, 10) }, { "UI_Rule", new UnityEngine.Vector4(48, 0, 48, 0) }, { "UI_Dot", UnityEngine.Vector4.zero } };
foreach (var kv in borders) {
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(K + kv.Key + ".png");
    ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.spriteBorder = kv.Value;
    ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
}
System.Func<string, UnityEngine.Sprite> Spr = sn => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + sn + ".png");
TMPro.TMP_FontAsset oxa = null; foreach (var g in UnityEditor.AssetDatabase.FindAssets("Oxanium_UI SDF t:TMP_FontAsset")) oxa = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));
var secondary = new UnityEngine.Color(0.635f, 0.725f, 0.773f); var warm = new UnityEngine.Color(0.894f, 0.722f, 0.545f); var cyan = new UnityEngine.Color(0.51f, 0.863f, 0.92f); var red = new UnityEngine.Color(0.878f, 0.416f, 0.353f);
var paths = new[] { "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab", "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab", "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab" };
var bak = "E:/GAME-CBY_VisualBackup/ui_backup_1109"; System.IO.Directory.CreateDirectory(bak);
foreach (var p in paths) { var dst = bak + "/" + System.IO.Path.GetFileName(p); if (!System.IO.File.Exists(dst)) System.IO.File.Copy(p, dst); }
System.Action<UnityEngine.UI.Image, UnityEngine.Sprite, UnityEngine.Color> Skin = (im, sp, c) => { im.sprite = sp; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = c; im.material = null; im.pixelsPerUnitMultiplier = 1f; im.raycastTarget = false; };
System.Action<TMPro.TMP_Text, float, UnityEngine.Color> Label = (t, spacing, c) => { if (oxa != null) t.font = oxa; t.characterSpacing = spacing; t.color = c; };
var sb = new System.Text.StringBuilder(); int n = 0;

// companion unit view
var root = UnityEditor.PrefabUtility.LoadPrefabContents(paths[0]);
foreach (var im in root.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
    var nm = im.name;
    if (nm == "PanelBackdrop" || nm == "V2_Backplate" || nm == "ProjectionPanel") { Skin(im, Spr("UI_Panel_System"), UnityEngine.Color.white); n++; }
    else if (nm == "Reach_Accent") { im.color = cyan; n++; }
    else if (nm == "CompanionRobotFrame") { im.gameObject.SetActive(true); Skin(im, Spr("UI_Viewfinder"), new UnityEngine.Color(cyan.r, cyan.g, cyan.b, 0.55f)); n++; }
    else if (nm == "HoldPromptFrameV2" || nm == "InteractionPromptFrameV2") { Skin(im, Spr("UI_Chip_System"), UnityEngine.Color.white); n++; }
}
foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) {
    var nm = t.name;
    if (nm == "V2_IdentityHeading" || nm == "V2_TaskHeading" || nm == "DecisionKickerText" || nm == "HoldProgressText" || nm == "ModeLabelText" || nm == "V2_InspectionUnit" || nm == "V2_PhysicalFeedLabel" || nm == "V2_InspectionReturn") { Label(t, 6f, secondary); n++; }
}
UnityEngine.Transform frameLayer = null; foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "FrameLayer") frameLayer = t;
if (frameLayer != null && frameLayer.Find("V2_RecLabel") == null) {
    System.Func<string, UnityEngine.Vector2, UnityEngine.Vector2, UnityEngine.RectTransform> Make = (name, pos, size) => {
        var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); go.layer = 5; var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(frameLayer, false);
        rt.anchorMin = rt.anchorMax = new UnityEngine.Vector2(0.5f, 1f); rt.pivot = new UnityEngine.Vector2(0.5f, 1f); rt.anchoredPosition = pos; rt.sizeDelta = size; return rt; };
    var dot = Make("V2_RecDot", new UnityEngine.Vector2(-212f, -36f), new UnityEngine.Vector2(10f, 10f)); var di = dot.gameObject.AddComponent<UnityEngine.UI.Image>(); di.sprite = Spr("UI_Dot"); di.color = red; di.raycastTarget = false;
    var rec = Make("V2_RecLabel", new UnityEngine.Vector2(-150f, -30f), new UnityEngine.Vector2(100f, 24f)); var rt1 = rec.gameObject.AddComponent<TMPro.TextMeshProUGUI>(); rt1.text = "REC"; rt1.fontSize = 18; rt1.alignment = TMPro.TextAlignmentOptions.Left; rt1.raycastTarget = false; Label(rt1, 8f, red);
    var feed = Make("V2_FeedLabel", new UnityEngine.Vector2(60f, -30f), new UnityEngine.Vector2(360f, 24f)); var ft = feed.gameObject.AddComponent<TMPro.TextMeshProUGUI>(); ft.text = "HOME UNIT FEED · LIVE"; ft.fontSize = 18; ft.alignment = TMPro.TextAlignmentOptions.Left; ft.raycastTarget = false; Label(ft, 6f, secondary);
    n += 3;
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, paths[0]); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
sb.Append("companion=" + n + " "); n = 0;

// subtitles
root = UnityEditor.PrefabUtility.LoadPrefabContents(paths[1]);
foreach (var im in root.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { if (im.name == "Backdrop") { Skin(im, Spr("UI_Panel_System"), UnityEngine.Color.white); n++; } else if (im.name == "Reach_Accent") { im.color = cyan; n++; } }
foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.name == "AdvanceHint") { Label(t, 6f, secondary); n++; }
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, paths[1]); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
sb.Append("subtitle=" + n + " "); n = 0;

// human glasses HUD: persistent corners, tutorial key caps, interaction prompt
root = UnityEditor.PrefabUtility.LoadPrefabContents(paths[2]);
UnityEngine.Transform hud = null, tut = null, prompt = null;
foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) { if (t.name == "PersistentHud") hud = t; else if (t.name == "V2_InitialTutorialRoot") tut = t; else if (t.name == "PlayerInteractionPrompt" && t.parent != null && t.parent.name == "InteractionPromptLayer") prompt = t; }
if (hud != null) {
    foreach (UnityEngine.Transform c in hud) { var im = c.GetComponent<UnityEngine.UI.Image>(); if (im != null && c.name.StartsWith("Border_")) { im.color = new UnityEngine.Color(warm.r, warm.g, warm.b, 0.35f); n++; } }
    foreach (var t in hud.GetComponentsInChildren<TMPro.TMP_Text>(true)) {
        if (t.name.StartsWith("Text_003") || t.name.StartsWith("Text_006") || t.name == "LocationTitleText") { Label(t, 6f, secondary); n++; }
        else if (t.name.StartsWith("Text_004")) { t.color = warm; n++; }
    }
    foreach (var im in hud.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (im.name == "V2_HeaderUnderline" || im.name == "V2_TaskUnderline") { im.sprite = Spr("UI_Rule"); im.type = UnityEngine.UI.Image.Type.Sliced; im.color = new UnityEngine.Color(warm.r, warm.g, warm.b, 0.85f); n++; }
}
if (tut != null) {
    var bg = tut.GetComponent<UnityEngine.UI.Image>(); if (bg != null) { Skin(bg, Spr("UI_Panel_Human"), UnityEngine.Color.white); n++; }
    foreach (var im in tut.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { if (im.name == "Keycap") { Skin(im, Spr("UI_Chip_Human"), UnityEngine.Color.white); n++; } else if (im.name == "KeyRule" || im.name == "V2_TutorialRule") { im.color = new UnityEngine.Color(warm.r, warm.g, warm.b, 0.8f); n++; } }
    foreach (var t in tut.GetComponentsInChildren<TMPro.TMP_Text>(true)) { if (t.name == "Key") { t.color = warm; n++; } else if (t.name == "Action") { Label(t, 4f, secondary); n++; } }
}
if (prompt != null) foreach (var im in prompt.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (im.name == "InteractionPromptFrameV2") { Skin(im, Spr("UI_Chip_Human"), UnityEngine.Color.white); n++; }
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, paths[2]); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
sb.Append("hud=" + n + " font=" + (oxa != null));
return sb.ToString();
