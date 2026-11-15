// HEARTH UI style pass 2, 2026-11-09. Same shape language as pass 1, applied to the 22 HUD panels and the doorway terminals; layout, names and script references stay.
// - Every panel gets the kit frame (hairline plus two corner brackets): cyan for the system, warm for people (photos, Lily's memory), red only for shutdown and warnings.
// - Button labels that sat under the button fill are moved above it (main menu, shutdown, warnings showed them at about 10% opacity).
// - Selection glow is softened so the focused label stays readable; shutdown buttons highlight in red.
// - Warnings get a three-step phase bar next to PHASE 0N / 03; the final choice gets letter chips and a tag around SYSTEM RECOMMENDED.
// - Fonts on texts that HearthUiTypography binds go back to the theme font, which the game applies at runtime anyway, so previews match play.
// Prefabs are copied to E:/GAME-CBY_VisualBackup/ui_backup_1109 before the first change.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string K = "Assets/UI/HEARTH/V2/StyleKit_1109/";
UnityEditor.AssetDatabase.Refresh();
{
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(K + "UI_Frame_Alert.png");
    ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.spriteBorder = new UnityEngine.Vector4(20, 20, 20, 20);
    ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
}
System.Func<string, UnityEngine.Sprite> Spr = sn => UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + sn + ".png");
var fSys = Spr("UI_Frame_System"); var fHum = Spr("UI_Frame_Human"); var fAlert = Spr("UI_Frame_Alert"); var chipSys = Spr("UI_Chip_System");
if (fSys == null || fHum == null || fAlert == null || chipSys == null) return "kit sprites missing";
TMPro.TMP_FontAsset oxa = null; foreach (var g in UnityEditor.AssetDatabase.FindAssets("Oxanium_UI SDF t:TMP_FontAsset")) oxa = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(g));
var cyan = new UnityEngine.Color(0.51f, 0.863f, 0.92f); var warm = new UnityEngine.Color(0.894f, 0.722f, 0.545f); var red = new UnityEngine.Color(0.91f, 0.44f, 0.373f);
var bak = "E:/GAME-CBY_VisualBackup/ui_backup_1109"; System.IO.Directory.CreateDirectory(bak);
var sb = new System.Text.StringBuilder();

System.Func<UnityEngine.Transform, string, UnityEngine.Sprite, UnityEngine.Color, UnityEngine.UI.Image> AddFrame = (parent, name, sp, col) => {
    var old = parent.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); go.layer = parent.gameObject.layer;
    var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(parent, false); rt.anchorMin = UnityEngine.Vector2.zero; rt.anchorMax = UnityEngine.Vector2.one; rt.offsetMin = UnityEngine.Vector2.zero; rt.offsetMax = UnityEngine.Vector2.zero;
    var im = go.AddComponent<UnityEngine.UI.Image>(); im.sprite = sp; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = col; im.raycastTarget = false; return im;
};
System.Func<UnityEngine.RectTransform, UnityEngine.Rect> WRect = r => { var c = new UnityEngine.Vector3[4]; r.GetWorldCorners(c); return new UnityEngine.Rect(c[0].x, c[0].y, c[2].x - c[0].x, c[2].y - c[0].y); };
System.Action<UnityEngine.UI.Image, UnityEngine.Sprite, UnityEngine.Color> Skin = (im, sp, c) => { im.sprite = sp; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = c; im.pixelsPerUnitMultiplier = 1f; };

// fonts: bound texts back to the theme font
System.Func<UnityEngine.GameObject, int> RevertFonts = rootGo => {
    int k = 0;
    foreach (var typ in rootGo.GetComponentsInChildren<HearthUiTypography>(true)) {
        if (typ.Theme == null || typ.Theme.UiFontAsset == null) continue;
        foreach (var b in typ.Texts) if (b.text != null && oxa != null && b.text.font == oxa) { b.text.font = b.role == HearthUiTextRole.Subtitle ? typ.Theme.DialogueFontAsset : typ.Theme.UiFontAsset; k++; }
    }
    return k;
};

// ---- HUD panels
var hudPath = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(hudPath);
int frames = 0, moved = 0, buttons = 0, phases = 0, spaced = 0;
try {
    sb.Append("hudFonts=" + RevertFonts(root) + " ");
    var slides = new System.Collections.Generic.List<UnityEngine.Transform>();
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name.StartsWith("Slide") && t.parent != null && (t.parent.name == "PanelLayer" || t.parent.name == "FullscreenTakeoverLayer")) slides.Add(t);
    foreach (var s in slides) {
        bool alert = s.name.Contains("Warning") || s.name.Contains("Shutdown");
        bool human = s.name.Contains("Photo") || s.name.Contains("EndingGraceful");
        var fs = alert ? fAlert : (human ? fHum : fSys); var accent = alert ? red : (human ? warm : cyan);
        var panel = s.Find("V2_PagePanel"); if (panel != null) { AddFrame(panel, "V2_KitFrame", fs, UnityEngine.Color.white); frames++; }
        var task = s.Find("V2_MenuTaskPanel"); if (task != null) { AddFrame(task, "V2_KitFrame", fSys, UnityEngine.Color.white); frames++; }
        var unit = s.Find("V2_MenuFieldUnitPanel"); if (unit != null) { AddFrame(unit, "V2_KitFrame", fHum, UnityEngine.Color.white); frames++; }
        // buttons: frame, softer glow, labels above the fill
        var btns = new System.Collections.Generic.List<UnityEngine.Transform>();
        foreach (UnityEngine.Transform c in s) if (c.name.StartsWith("Button_")) btns.Add(c);
        foreach (var b in btns) {
            foreach (var im in b.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
                var pn = im.transform.parent != null ? im.transform.parent.name : "";
                if (im.name == "ButtonFrame") { Skin(im, fs, new UnityEngine.Color(1f, 1f, 1f, 0.9f)); buttons++; }
                else if (pn == "Highlighted" && im.name == "Glow") im.color = new UnityEngine.Color(accent.r, accent.g, accent.b, 0.22f);
                else if (pn == "Highlighted" && im.name == "Background") im.color = new UnityEngine.Color(accent.r, accent.g, accent.b, 0.16f);
                else if (pn == "Highlighted" && im.name == "Frame") Skin(im, fs, UnityEngine.Color.white);
            }
        }
        var texts = new System.Collections.Generic.List<UnityEngine.Transform>();
        foreach (UnityEngine.Transform c in s) if (c.GetComponent<TMPro.TMP_Text>() != null) texts.Add(c);
        foreach (var tx in texts) {
            var tr = WRect((UnityEngine.RectTransform)tx); int target = -1;
            foreach (var b in btns) { if (b.GetSiblingIndex() > tx.GetSiblingIndex() && WRect((UnityEngine.RectTransform)b).Overlaps(tr)) target = System.Math.Max(target, b.GetSiblingIndex()); }
            if (target >= 0) { tx.SetSiblingIndex(target); moved++; }
        }
        // type: a little tracking on headings and small caps labels, only where it still fits
        foreach (var t in s.GetComponentsInChildren<TMPro.TMP_Text>(true)) {
            var str = t.text; if (string.IsNullOrEmpty(str) || str != str.ToUpperInvariant() || str.Length > 48) continue;
            float want = t.name.EndsWith("Heading") ? 4f : 2f; if (t.characterSpacing >= want) continue;
            var before = t.characterSpacing; t.characterSpacing = want; var w = t.GetPreferredValues(str).x;
            if (w > ((UnityEngine.RectTransform)t.transform).rect.width - 2f) t.characterSpacing = before; else spaced++;
        }
        if (alert) foreach (var t in s.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.name == "V2_WarningHeading") t.color = red;
        // phase bar under PHASE 0N / 03
        var ph = s.Find("V2_WarningPhase");
        if (ph != null) {
            var pt = ph.GetComponent<TMPro.TMP_Text>(); int nPhase = 1; var digits = System.Text.RegularExpressions.Regex.Match(pt.text, @"0?(\d)\s*/"); if (digits.Success) nPhase = int.Parse(digits.Groups[1].Value);
            var oldBar = ph.Find("V2_PhaseSteps"); if (oldBar != null) UnityEngine.Object.DestroyImmediate(oldBar.gameObject);
            var bar = new UnityEngine.GameObject("V2_PhaseSteps", typeof(UnityEngine.RectTransform)); bar.layer = ph.gameObject.layer; var brt = (UnityEngine.RectTransform)bar.transform; brt.SetParent(ph, false);
            brt.anchorMin = brt.anchorMax = new UnityEngine.Vector2(1f, 0f); brt.pivot = new UnityEngine.Vector2(1f, 1f); brt.anchoredPosition = new UnityEngine.Vector2(0f, -2f); brt.sizeDelta = new UnityEngine.Vector2(108f, 4f);
            for (int i = 0; i < 3; i++) {
                var seg = new UnityEngine.GameObject("Step_" + (i + 1), typeof(UnityEngine.RectTransform)); seg.layer = bar.layer; var srt = (UnityEngine.RectTransform)seg.transform; srt.SetParent(brt, false);
                srt.anchorMin = srt.anchorMax = new UnityEngine.Vector2(0f, 0.5f); srt.pivot = new UnityEngine.Vector2(0f, 0.5f); srt.anchoredPosition = new UnityEngine.Vector2(i * 37f, 0f); srt.sizeDelta = new UnityEngine.Vector2(32f, 4f);
                var si = seg.AddComponent<UnityEngine.UI.Image>(); si.raycastTarget = false; si.color = i < nPhase ? red : new UnityEngine.Color(red.r, red.g, red.b, 0.22f);
            }
            pt.alignment = TMPro.TextAlignmentOptions.Right; phases++;
        }
        // final choice: letter chips and the recommended tag
        if (s.name.Contains("FinalChoice")) {
            foreach (var letterName in new[] { "Text_002_A", "Text_005_B" }) {
                var lt = s.Find(letterName); if (lt == null) continue;
                var oldChip = s.Find(letterName + "_Chip"); if (oldChip != null) UnityEngine.Object.DestroyImmediate(oldChip.gameObject);
                var chip = new UnityEngine.GameObject(letterName + "_Chip", typeof(UnityEngine.RectTransform)); chip.layer = lt.gameObject.layer; var crt = (UnityEngine.RectTransform)chip.transform; crt.SetParent(s, false);
                var lrt = (UnityEngine.RectTransform)lt; crt.anchorMin = lrt.anchorMin; crt.anchorMax = lrt.anchorMax; crt.pivot = new UnityEngine.Vector2(0.5f, 0.5f);
                var lc = lrt.anchoredPosition + new UnityEngine.Vector2((0.5f - lrt.pivot.x) * lrt.rect.width, (0.5f - lrt.pivot.y) * lrt.rect.height);
                crt.anchoredPosition = lc; crt.sizeDelta = new UnityEngine.Vector2(46f, 46f);
                var ci = chip.AddComponent<UnityEngine.UI.Image>(); Skin(ci, chipSys, UnityEngine.Color.white); ci.raycastTarget = false;
                chip.transform.SetSiblingIndex(lt.GetSiblingIndex());
                var ltx = lt.GetComponent<TMPro.TMP_Text>(); ltx.alignment = TMPro.TextAlignmentOptions.Center;
            }
            foreach (var t in s.GetComponentsInChildren<UnityEngine.Transform>(true)) {
                if (t.name != "V2_FinalChoiceRecommended") continue;
                var oldTag = t.parent.Find("V2_RecommendedTag"); if (oldTag != null) UnityEngine.Object.DestroyImmediate(oldTag.gameObject);
                var tag = new UnityEngine.GameObject("V2_RecommendedTag", typeof(UnityEngine.RectTransform)); tag.layer = t.gameObject.layer; var trt = (UnityEngine.RectTransform)tag.transform; trt.SetParent(t.parent, false);
                var srt2 = (UnityEngine.RectTransform)t; trt.anchorMin = srt2.anchorMin; trt.anchorMax = srt2.anchorMax; trt.pivot = srt2.pivot; trt.anchoredPosition = srt2.anchoredPosition; trt.sizeDelta = srt2.sizeDelta + new UnityEngine.Vector2(-40f, -12f);
                var ti2 = tag.AddComponent<UnityEngine.UI.Image>(); Skin(ti2, fSys, new UnityEngine.Color(1f, 1f, 1f, 0.75f)); ti2.raycastTarget = false;
                tag.transform.SetSiblingIndex(t.GetSiblingIndex()); break;
            }
        }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hudPath);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
sb.Append("frames=" + frames + " buttons=" + buttons + " labelsMoved=" + moved + " phaseBars=" + phases + " spaced=" + spaced + " ");

// ---- doorway terminals: tab frames, warm frames on resident portraits, theme fonts
int tabs = 0, portraits = 0, tf = 0;
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI/HearthHud/V2/Terminals" })) {
    var p = UnityEditor.AssetDatabase.GUIDToAssetPath(g); var dst = bak + "/" + System.IO.Path.GetFileName(p); if (!System.IO.File.Exists(dst)) System.IO.File.Copy(p, dst);
    var tr = UnityEditor.PrefabUtility.LoadPrefabContents(p);
    try {
        tf += RevertFonts(tr);
        foreach (var im in tr.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
            if (im.transform.parent != null && im.transform.parent.name == "ChromeRoot" && im.name.EndsWith("Tab") && im.sprite != null && im.sprite.name.StartsWith("Cross Frame")) { im.sprite = fSys; im.type = UnityEngine.UI.Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f; tabs++; }
            else if (im.name.StartsWith("Portrait_")) { AddFrame(im.transform, "V2_KitFrame", fHum, UnityEngine.Color.white); portraits++; }
        }
        UnityEditor.PrefabUtility.SaveAsPrefabAsset(tr, p);
    } finally { UnityEditor.PrefabUtility.UnloadPrefabContents(tr); }
}
sb.Append("terminalTabs=" + tabs + " portraits=" + portraits + " terminalFonts=" + tf + " ");

// ---- pass 1 prefabs: fonts back to the theme font
foreach (var p in new[] { "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab", "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab" }) {
    var r2 = UnityEditor.PrefabUtility.LoadPrefabContents(p);
    try { var k = RevertFonts(r2); if (k > 0) UnityEditor.PrefabUtility.SaveAsPrefabAsset(r2, p); sb.Append(System.IO.Path.GetFileNameWithoutExtension(p) + "Fonts=" + k + " "); } finally { UnityEditor.PrefabUtility.UnloadPrefabContents(r2); }
}
return sb.ToString();
