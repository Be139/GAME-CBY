// 2026-11-15 UI decoration pass (second round): positions and sizes stay as they were; this adds light frames, small icons and motion.
// Every object it creates is named V3_*, has no gameplay reference and is rebuilt on each run. Existing objects only get a sprite or colour change, listed below.
//   companion HUD  panels: black backing -> soft translucent fill + thin line; heartbeat trace in the status panel; looping bar under the decision title;
//                  scan line over the data stream; REC dot breathes; keycap behind the hold key
//   subtitles      backdrop gets the soft fill shape, frame the thin line; voice bars after the speaker name, driven by the dialogue AudioSource
//   human HUD      status dot, task and location icons, lens corners; interaction prompt: keycap around the key + light sweep
// 2026-11-16 (b): the replay card (TriggerCardView) fits its backing to the text and carries the heartbeat trace beside "Heart" (HearthUiCardFit); terminal page scan fainter; soft scrims behind the human HUD headers.
// 2026-11-16: tick rulers removed (clutter); swapped frames get their old meaning back as a tint (system cyan / human warm / alert red, from ui_frame_map.tsv) at a lower strength;
//             ex-panel sprites get a thin line again; the data stream rolls (HearthUiStreamRoll) instead of a scan line; projection panel nearly opaque, its square borders hidden
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
const string Kit = "Assets/UI/HEARTH/V2/StyleKit_1115/";
System.Func<string, int, UnityEngine.Sprite> Spr = (file, border) => { var path = Kit + file; var imp = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter; if (imp == null) { sb.AppendLine("no sprite " + file); return null; }
    if (imp.textureType != UnityEditor.TextureImporterType.Sprite || imp.spriteBorder.x != border || imp.mipmapEnabled) { imp.textureType = UnityEditor.TextureImporterType.Sprite; imp.spriteImportMode = UnityEditor.SpriteImportMode.Single; imp.spriteBorder = new UnityEngine.Vector4(border, border, border, border); imp.alphaIsTransparency = true; imp.mipmapEnabled = false; imp.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; imp.wrapMode = file == "UI_Ticks.png" ? UnityEngine.TextureWrapMode.Repeat : UnityEngine.TextureWrapMode.Clamp; imp.SaveAndReimport(); }
    return UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(path); };
var sFill = Spr("UI_Light_Fill.png", 28); var sFillSolid = Spr("UI_Light_FillSolid.png", 28); var sLine = Spr("UI_Light_Line.png", 28); var sKey = Spr("UI_Keycap.png", 14); var sTask = Spr("Icon_Task.png", 0); var sLoc = Spr("Icon_Locate.png", 0); var sDot = Spr("Icon_Dot.png", 0); var sTicks = Spr("UI_Ticks.png", 0); var sSweep = Spr("UI_Sweep.png", 0); var sScrim = Spr("UI_Scrim.png", 0); var sScan = Spr("UI_ScanLine.png", 0);
var cyan = new UnityEngine.Color(0.56f, 0.9f, 1f, 1f); var warm = new UnityEngine.Color(1f, 0.79f, 0.55f, 1f); var navy = new UnityEngine.Color(0.03f, 0.07f, 0.13f, 0.62f);
System.Func<float, float, UnityEngine.Vector2> V2 = (x, y) => new UnityEngine.Vector2(x, y);
System.Func<UnityEngine.Color, float, UnityEngine.Color> A = (c, a) => new UnityEngine.Color(c.r, c.g, c.b, a);
System.Func<UnityEngine.Transform, string, UnityEngine.RectTransform> Find = (root, path) => { var parts = path.Split('/'); foreach (var t in root.GetComponentsInChildren<UnityEngine.RectTransform>(true)) { if (t.name != parts[parts.Length - 1]) continue; if (parts.Length == 1 || (t.parent != null && t.parent.name == parts[parts.Length - 2])) return t; } sb.AppendLine("  missing " + path); return null; };
// a fresh V3_ child with top-left anchoring, like the rest of these prefabs
System.Func<UnityEngine.Transform, string, float, float, float, float, UnityEngine.RectTransform> New = (parent, name, x, y, w, h) => { if (parent == null) return null; var old = parent.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var g = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); g.layer = parent.gameObject.layer; var r = (UnityEngine.RectTransform)g.transform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = V2(0f, 1f); r.anchoredPosition = V2(x, y); r.sizeDelta = V2(w, h); return r; };
System.Func<UnityEngine.RectTransform, UnityEngine.Sprite, UnityEngine.Color, bool, UnityEngine.UI.Image> Img = (r, sprite, col, sliced) => { if (r == null) return null; var im = r.gameObject.AddComponent<UnityEngine.UI.Image>(); im.sprite = sprite; im.color = col; im.raycastTarget = false; im.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple; return im; };
System.Action<UnityEngine.RectTransform> Stretch = r => { if (r == null) return; r.anchorMin = V2(0f, 0f); r.anchorMax = V2(1f, 1f); r.pivot = V2(0.5f, 0.5f); r.offsetMin = V2(0f, 0f); r.offsetMax = V2(0f, 0f); };
// replaces a panel's black backing with fill + line, keeping the object and its children
System.Action<UnityEngine.RectTransform, UnityEngine.Color> Lighten = (backing, lineCol) => { if (backing == null) return; var im = backing.GetComponent<UnityEngine.UI.Image>(); if (im != null) { im.sprite = sFill; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = navy; }
    var ln = New(backing, "V3_Line", 0f, 0f, 0f, 0f); Stretch(ln); Img(ln, sLine, A(lineCol, 0.6f), true); ln.SetAsFirstSibling(); };

// ---------- companion HUD ----------
{ var path = "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    Lighten(Find(tr, "V2_StatusPanel/PanelBackdrop"), cyan); Lighten(Find(tr, "DecisionPanel/PanelBackdrop"), cyan); Lighten(Find(tr, "DataStreamView/V2_Backplate"), cyan);
    var status = Find(tr, "V2_StatusPanel"); var ecgR = New(status, "V3_Ecg", 262f, -128f, 232f, 40f); if (ecgR != null) { var ecg = ecgR.gameObject.AddComponent<HearthUiEcgLine>(); ecg.color = warm; ecg.raycastTarget = false; ecg.Configure(3.5f, 0.45f, 2f); }
    var dec = Find(tr, "DecisionPanel"); var track = New(dec, "V3_ProgressTrack", 24f, -198f, 472f, 3f); Img(track, null, A(cyan, 0.18f), false);
    if (track != null) { var fill = New(track, "V3_ProgressFill", 0f, 0f, 472f, 3f); fill.pivot = V2(0f, 1f); Img(fill, null, A(cyan, 0.95f), false); track.gameObject.AddComponent<HearthUiLoopBar>().Configure(fill, 0.08f, 0.82f, 3.2f, 0.9f); }
    var data = Find(tr, "DataStreamView"); var dback = Find(tr, "DataStreamView/V2_Backplate"); if (dback != null) { dback.anchoredPosition = V2(-18f, 14f); dback.sizeDelta = V2(410f, 206f); }
    var dlines = Find(tr, "DataStreamView/DataStreamLinesText"); if (dlines != null) dlines.anchoredPosition = V2(0f, -42f);
    if (data != null && dlines != null) { var oldScan = data.Find("V3_Scan"); if (oldScan != null) UnityEngine.Object.DestroyImmediate(oldScan.gameObject); var oldSweep = data.GetComponent<HearthUiSweep>(); if (oldSweep != null) UnityEngine.Object.DestroyImmediate(oldSweep);
        var srcCg = dlines.GetComponent<UnityEngine.CanvasGroup>(); if (srcCg != null) UnityEngine.Object.DestroyImmediate(srcCg);
        var smask = New(data, "V3_StreamMask", 0f, -40f, 373f, 146f); var rm = smask.gameObject.AddComponent<UnityEngine.UI.RectMask2D>(); rm.softness = new UnityEngine.Vector2Int(0, 14);
        var rollGo = UnityEngine.Object.Instantiate(dlines.gameObject, smask); rollGo.name = "V3_StreamRoll"; var rollR = (UnityEngine.RectTransform)rollGo.transform; rollR.anchorMin = rollR.anchorMax = rollR.pivot = V2(0f, 1f); rollR.anchoredPosition = V2(0f, -2f); rollR.sizeDelta = V2(373f, 400f);
        var rollT = rollGo.GetComponent<TMPro.TMP_Text>(); rollT.raycastTarget = false; rollT.overflowMode = TMPro.TextOverflowModes.Overflow;
        var hide = dlines.gameObject.AddComponent<UnityEngine.CanvasGroup>(); hide.alpha = 0f; hide.blocksRaycasts = false; hide.interactable = false;
        var sr = data.GetComponent<HearthUiStreamRoll>(); if (sr == null) sr = data.gameObject.AddComponent<HearthUiStreamRoll>(); sr.Configure(dlines.GetComponent<TMPro.TMP_Text>(), rollT, 1.4f, 3); var dtitle = Find(tr, "DataStreamView/DataStreamTitleText"); if (dtitle != null) sr.ConfigureWindow(dtitle.GetComponent<TMPro.TMP_Text>(), smask, 186f, 4f); }
    var trig = Find(tr, "TriggerCardView"); var trigBody = Find(tr, "TriggerCardView/TriggerCardBodyText"); var trigBack = Find(tr, "TriggerCardView/PanelBackdrop");
    if (trig != null && trigBody != null && trigBack != null) { var tEcg = New(trig, "V3_Ecg", 262f, -128f, 232f, 40f); var te = tEcg.gameObject.AddComponent<HearthUiEcgLine>(); te.color = warm; te.raycastTarget = false; te.Configure(3.5f, 0.45f, 2f);
        var fit = trig.GetComponent<HearthUiCardFit>(); if (fit == null) fit = trig.gameObject.AddComponent<HearthUiCardFit>(); fit.Configure(trigBody.GetComponent<TMPro.TMP_Text>(), trigBack, 20f, 120f, tEcg, "Heart", V2(238f, -4f)); }
    var rec = Find(tr, "V2_RecDot"); if (rec != null) { var g = rec.GetComponent<UnityEngine.UI.Graphic>(); var p = rec.GetComponent<HearthUiPulse>(); if (p == null) p = rec.gameObject.AddComponent<HearthUiPulse>(); p.Configure(g, 0.25f, 1f, 1.4f); }
    var hold = Find(tr, "HoldPrompt"); if (hold != null) { var oldK = hold.Find("V3_Keycap"); if (oldK != null) UnityEngine.Object.DestroyImmediate(oldK.gameObject); }
    // the other panels the replay stages switch on
    Lighten(Find(tr, "TriggerCardView/PanelBackdrop"), cyan); Lighten(Find(tr, "ProjectionPanel"), cyan); Lighten(Find(tr, "V2_StatusBackplate"), cyan);
    var proj = Find(tr, "ProjectionPanel"); if (proj != null) { var pim = proj.GetComponent<UnityEngine.UI.Image>(); if (pim != null) pim.color = new UnityEngine.Color(navy.r, navy.g, navy.b, 0.92f); foreach (var bn in new[] { "Border_Top", "Border_Bottom", "Border_Left", "Border_Right" }) { var bt = proj.Find(bn); if (bt != null) { var bi = bt.GetComponent<UnityEngine.UI.Image>(); if (bi != null) bi.enabled = false; } } }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("companion HUD done"); }
// ---------- subtitles ----------
{ var path = "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    
    var speaker = Find(tr, "Speaker"); if (speaker != null) { var wr = New(speaker.parent, "V3_VoiceWave", 0f, 0f, 40f, 22f); wr.anchorMin = wr.anchorMax = V2(0.5f, 0.5f); wr.pivot = V2(0f, 0.5f); var wave = wr.gameObject.AddComponent<HearthUiWaveBars>(); wave.raycastTarget = false; wave.color = warm; wave.Configure(null, speaker.GetComponent<TMPro.TMP_Text>(), 14f); wr.SetSiblingIndex(speaker.GetSiblingIndex() + 1); }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("subtitles done"); }
// ---------- human HUD ----------
{ var path = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    var hud = Find(tr, "PersistentHud");
    if (hud != null) {
        var oldC = hud.Find("V2_LensCorners"); if (oldC != null) UnityEngine.Object.DestroyImmediate(oldC.gameObject);
        var cg = New(hud, "V3_LensCorners", 0f, 0f, 0f, 0f); Stretch(cg); cg.SetAsFirstSibling();
        foreach (var c in new[] { new[] { 0f, 1f }, new[] { 1f, 1f }, new[] { 0f, 0f }, new[] { 1f, 0f } }) foreach (bool horiz in new[] { true, false }) { var r = New(cg, "Corner_" + (c[1] > 0.5f ? "T" : "B") + (c[0] > 0.5f ? "R" : "L") + (horiz ? "_H" : "_V"), 0f, 0f, 0f, 0f);
            r.anchorMin = r.anchorMax = r.pivot = V2(c[0], c[1]); r.anchoredPosition = V2(c[0] > 0.5f ? -28f : 28f, c[1] > 0.5f ? -28f : 28f); r.sizeDelta = horiz ? V2(30f, 2f) : V2(2f, 30f); Img(r, null, A(warm, 0.38f), false); }
        var scL = New(hud, "V3_ScrimLeft", -70f, 30f, 640f, 250f); Img(scL, sScrim, new UnityEngine.Color(0.02f, 0.03f, 0.06f, 0.72f), false); scL.SetAsFirstSibling();
        var scR = New(hud, "V3_ScrimRight", 0f, 30f, 640f, 220f); scR.anchorMin = scR.anchorMax = scR.pivot = V2(1f, 1f); scR.anchoredPosition = V2(70f, 30f); Img(scR, sScrim, new UnityEngine.Color(0.02f, 0.03f, 0.06f, 0.5f), false); scR.SetAsFirstSibling();
        var dot = New(hud, "V3_StatusDot", 54f, -53f, 20f, 20f); var dotIm = Img(dot, sDot, A(warm, 1f), false); if (dot != null) dot.gameObject.AddComponent<HearthUiPulse>().Configure(dotIm, 0.3f, 1f, 1.8f);
        var taskLabel = Find(tr, "PersistentHud/Text_006_CURRENT_TASK"); if (taskLabel != null) { var tx = taskLabel.GetComponent<TMPro.TMP_Text>(); float w = tx != null ? tx.GetPreferredValues(tx.text).x : 130f; float right = taskLabel.anchoredPosition.x + taskLabel.sizeDelta.x;
            var ic = New(hud, "V3_TaskIcon", right - w - 28f, taskLabel.anchoredPosition.y - 4f, 20f, 20f); Img(ic, sTask, A(warm, 0.95f), false); }
        foreach (var tn in new[] { "V3_HeaderTicks", "V3_TaskTicks" }) { var ot = hud.Find(tn); if (ot != null) UnityEngine.Object.DestroyImmediate(ot.gameObject); }
        // the task line no longer fits its old 269 px box in Oxanium; grow it to the left, right edge unchanged
        var body = Find(tr, "PersistentHud/V2_CurrentTaskBody"); if (body != null) { float right = body.anchoredPosition.x + body.sizeDelta.x; body.sizeDelta = V2(440f, body.sizeDelta.y); body.anchoredPosition = V2(right - 440f, body.anchoredPosition.y); } }
    var loc = Find(tr, "PersistentHud/LocationHud"); if (loc != null) { var ic = New(loc, "V3_LocationIcon", -26f, -4f, 20f, 20f); Img(ic, sLoc, A(warm, 0.95f), false); }
    var prompt = Find(tr, "PlayerInteractionPrompt"); var ptext = Find(tr, "PlayerInteractionPrompt/InteractionText");
    if (prompt != null && ptext != null) {
        var mask = New(prompt, "V3_SweepMask", 0f, 0f, 0f, 0f); Stretch(mask); mask.gameObject.AddComponent<UnityEngine.UI.RectMask2D>(); mask.SetSiblingIndex(1);
        var band = New(mask, "V3_Sweep", -160f, 0f, 150f, prompt.sizeDelta.y); var bandIm = Img(band, sSweep, A(warm, 0f), false); mask.gameObject.AddComponent<HearthUiSweep>().Configure(band, bandIm, V2(-160f, 0f), V2(prompt.sizeDelta.x + 10f, 0f), 1.5f, 2.2f, 0.32f);
        var kc = New(prompt, "V3_Keycap", 0f, 0f, 40f, 36f); kc.anchorMin = kc.anchorMax = V2(0.5f, 0.5f); kc.pivot = V2(0.5f, 0.5f); Img(kc, sKey, A(warm, 0.95f), true); kc.SetSiblingIndex(ptext.GetSiblingIndex());
        var kf = prompt.GetComponent<HearthUiKeycapFollower>(); if (kf == null) kf = prompt.gameObject.AddComponent<HearthUiKeycapFollower>(); kf.Configure(ptext.GetComponent<TMPro.TMP_Text>(), kc, V2(9f, 4f), 18f);
        // choice pages: the tag frame on an option shows only while that option has tag text (it stayed as an empty box on the other option)
        foreach (var tagR in root.GetComponentsInChildren<UnityEngine.RectTransform>(true)) { if (tagR.name != "V2_RecommendedTag") continue; var tagText = tagR.parent.Find("V2_FinalChoiceRecommended"); if (tagText == null) continue; var sw = tagR.GetComponent<HearthUiShowWithText>(); if (sw == null) sw = tagR.gameObject.AddComponent<HearthUiShowWithText>(); sw.Configure(tagText.GetComponent<TMPro.TMP_Text>(), tagR.GetComponent<UnityEngine.UI.Graphic>()); } }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("human HUD done"); }
// ---------- every V2 UI prefab: old kit frames become the thin chamfered line, old dark panels the soft fill ----------
var fmap = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.Queue<string[]>>();
if (System.IO.File.Exists("Docs/VisualPipeline/tools/ui_frame_map.tsv")) foreach (var row in System.IO.File.ReadAllLines("Docs/VisualPipeline/tools/ui_frame_map.tsv")) { var c = row.Split('	'); if (c.Length < 4) continue; var key = c[0] + "|" + c[1]; if (!fmap.ContainsKey(key)) fmap[key] = new System.Collections.Generic.Queue<string[]>(); fmap[key].Enqueue(c); } else sb.AppendLine("no ui_frame_map.tsv: frames keep their colour");
System.Func<UnityEngine.Transform, UnityEngine.Transform, string> PathOf = (t, rootT) => { var ps = t.name; var pp = t.parent; while (pp != null && pp != rootT) { ps = pp.name + "/" + ps; pp = pp.parent; } return ps; };
// line tints by meaning; the old kit drew its side lines at about half strength with brighter corners
System.Func<string, float, UnityEngine.Color> Tint = (kind, alpha) => kind.EndsWith("Alert") ? new UnityEngine.Color(0.88f, 0.42f, 0.36f, 0.62f * alpha) : kind.EndsWith("Human") ? new UnityEngine.Color(0.89f, 0.72f, 0.55f, 0.5f * alpha) : new UnityEngine.Color(0.47f, 0.78f, 0.86f, 0.5f * alpha);
{ int nf = 0, np = 0; foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI/HearthHud/V2" })) { var pth = UnityEditor.AssetDatabase.GUIDToAssetPath(guid); var rootP = UnityEditor.PrefabUtility.LoadPrefabContents(pth); bool changed = false; bool terminal = pth.Contains("/Terminals/"); var relP = pth.Substring("Assets/Prefabs/UI/HearthHud/V2/".Length);
    foreach (var im in rootP.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { if (im == null || im.name.StartsWith("V3_")) continue; var fkey = relP + "|" + PathOf(im.transform, rootP.transform); if (!fmap.ContainsKey(fkey) || fmap[fkey].Count == 0) continue; var rowF = fmap[fkey].Dequeue(); var was = rowF[2]; float wasA = float.Parse(rowF[3], System.Globalization.CultureInfo.InvariantCulture);
        if (was.StartsWith("UI_Frame_")) { im.sprite = sLine; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = Tint(was, wasA); nf++; changed = true; }
        else if (relP.StartsWith("Companion/")) { continue; }
        else { im.sprite = sFill; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = new UnityEngine.Color(navy.r, navy.g, navy.b, terminal ? 0.86f : 0.8f); var pl = New(im.rectTransform, "V3_Line", 0f, 0f, 0f, 0f); Stretch(pl); Img(pl, sLine, Tint(was, wasA), true); pl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true; pl.SetAsFirstSibling(); np++; changed = true; } }
    // terminals: a breathing status dot by the label, ticks under the header rule, a light sweep on the main action tab, a slow scan line over the page
    if (terminal) { var chrome = Find(rootP.transform, "ChromeRoot"); var label = chrome != null ? chrome.Find("TerminalLabel") as UnityEngine.RectTransform : null; var rule = chrome != null ? chrome.Find("ChromeHeaderRule") as UnityEngine.RectTransform : null; var act = chrome != null ? chrome.Find("PrimaryActionTab") as UnityEngine.RectTransform : null;
        if (label != null) { var d = New(chrome, "V3_StatusDot", label.anchoredPosition.x - 24f, label.anchoredPosition.y - 5f, 18f, 18f); var di = Img(d, sDot, A(cyan, 1f), false); d.gameObject.AddComponent<HearthUiPulse>().Configure(di, 0.3f, 1f, 1.8f); }
        if (rule != null) { var oldTk = chrome.Find("V3_HeaderTicks"); if (oldTk != null) UnityEngine.Object.DestroyImmediate(oldTk.gameObject);
            var sc = New(chrome, "V3_ScreenScan", rule.anchoredPosition.x, rule.anchoredPosition.y - 20f, rule.sizeDelta.x, 14f); var si = Img(sc, sScan, A(cyan, 0f), false); sc.SetAsFirstSibling(); var sws = chrome.GetComponent<HearthUiSweep>(); if (sws == null) sws = chrome.gameObject.AddComponent<HearthUiSweep>(); sws.Configure(sc, si, V2(rule.anchoredPosition.x, rule.anchoredPosition.y - 20f), V2(rule.anchoredPosition.x, -1010f), 7.5f, 2.4f, 0.06f); }
        if (act != null) { var mask = New(act, "V3_SweepMask", 0f, 0f, 0f, 0f); Stretch(mask); mask.gameObject.AddComponent<UnityEngine.UI.RectMask2D>(); mask.SetAsFirstSibling(); var band = New(mask, "V3_Sweep", -160f, 0f, 150f, act.sizeDelta.y); var bi = Img(band, sSweep, A(cyan, 0f), false); mask.gameObject.AddComponent<HearthUiSweep>().Configure(band, bi, V2(-160f, 0f), V2(act.sizeDelta.x + 10f, 0f), 1.6f, 2.6f, 0.28f); }
        changed = true; }
    if (changed) UnityEditor.PrefabUtility.SaveAsPrefabAsset(rootP, pth); UnityEditor.PrefabUtility.UnloadPrefabContents(rootP); }
  sb.AppendLine("frames swapped " + nf + ", panels " + np); }
{ var path = "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var tr = root.transform;
    var fu = Find(tr, "FieldUnitDialogueSurface"); if (fu != null) foreach (var im in fu.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { if (im.transform == fu || im.name == "ScalableFrame") { var c = im.color; if (im.transform == fu) { c = new UnityEngine.Color(0.035f, 0.055f, 0.08f, 1f); } im.color = c; } }
    var choice = Find(tr, "DispositionChoiceRoot"); if (choice != null) { var bk = New(choice, "V3_ChoiceBacking", 0f, 0f, 1040f, 372f); bk.anchorMin = bk.anchorMax = V2(0f, 1f); bk.pivot = V2(0f, 1f); bk.anchoredPosition = V2(-40f, 104f); bk.sizeDelta = V2(1040f, 372f); bk.SetAsFirstSibling();
        Img(bk, sFillSolid, new UnityEngine.Color(0.03f, 0.07f, 0.13f, 1f), true); var ln = New(bk, "V3_Line", 0f, 0f, 0f, 0f); Stretch(ln); Img(ln, sLine, A(cyan, 0.55f), true);
        sb.AppendLine("choice root rect " + choice.anchoredPosition + " " + choice.sizeDelta + " anchors " + choice.anchorMin + choice.anchorMax); }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root); sb.AppendLine("inspection done"); }
// ---------- subtitle backdrop: opaque (a see-through box over terminal pages and panels read as overlapping UI) ----------
var style = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Data/MinLoop/UI/Hearth_SubtitleStyle.asset"); var sso = new UnityEditor.SerializedObject(style);
foreach (var ctx in new[] { "human", "fieldUnit", "terminal" }) { var p = sso.FindProperty(ctx + ".backgroundColor"); if (p != null) { var c = p.colorValue; c.a = 1f; p.colorValue = c; } }
sso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(style);
// ---------- scene: voice bars listen to the dialogue voice ----------
UnityEngine.AudioSource voice = null; foreach (var sp in UnityEngine.Object.FindObjectsOfType<MinLoopSubtitlePlayer>(true)) { if (sp.name != "MinLoopSubtitlePlayer") continue; var so = new UnityEditor.SerializedObject(sp); voice = so.FindProperty("audioSource").objectReferenceValue as UnityEngine.AudioSource; }
int nw = 0; foreach (var w in UnityEngine.Object.FindObjectsOfType<HearthUiWaveBars>(true)) { var so = new UnityEditor.SerializedObject(w); so.FindProperty("source").objectReferenceValue = voice; so.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(w); nw++; }
sb.AppendLine("voice bars in scene " + nw + ", source " + (voice != null ? voice.name : "none"));
UnityEditor.AssetDatabase.SaveAssets(); var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); sb.AppendLine("saved=" + UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene));
return sb.ToString();
