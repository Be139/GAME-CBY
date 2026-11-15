// UI pass 2c, 2026-11-09. Exit confirm reads as a modal: the existing full-screen dimmer goes on, directly under the dialog panel, so the settings rows sit behind it;
// the dialog panel is made nearly opaque and gets the kit frame; "SFX Volume" (a settings row that was drawn over the dialog) moves back under the dimmer.
// The SYSTEM RECOMMENDED tag is centred on its text.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var fSys = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>("Assets/UI/HEARTH/V2/StyleKit_1109/UI_Frame_System.png");
var hudPath = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(hudPath); var sb = new System.Text.StringBuilder();
try {
    foreach (var s in root.GetComponentsInChildren<UnityEngine.Transform>(true)) {
        if (s.name == "Slide24_ExitConfirm") {
            var dim = s.Find("ShapeFill_001"); var modal = s.Find("ShapeFill_034"); var sfx = s.Find("Text_021_SFX_VOLUME");
            if (dim == null || modal == null) { sb.Append("exit parts missing "); continue; }
            if (sfx != null) sfx.SetSiblingIndex(modal.GetSiblingIndex());
            dim.gameObject.SetActive(true); dim.SetSiblingIndex(modal.GetSiblingIndex());
            var di = dim.GetComponent<UnityEngine.UI.Image>(); di.color = new UnityEngine.Color(0.02f, 0.05f, 0.07f, 0.72f); di.raycastTarget = false;
            var mi = modal.GetComponent<UnityEngine.UI.Image>(); var mc = mi.color; mc.a = 0.94f; mi.color = mc;
            var old = modal.Find("V2_KitFrame"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var go = new UnityEngine.GameObject("V2_KitFrame", typeof(UnityEngine.RectTransform)); go.layer = modal.gameObject.layer; var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(modal, false);
            rt.anchorMin = UnityEngine.Vector2.zero; rt.anchorMax = UnityEngine.Vector2.one; rt.offsetMin = UnityEngine.Vector2.zero; rt.offsetMax = UnityEngine.Vector2.zero;
            var fi = go.AddComponent<UnityEngine.UI.Image>(); fi.sprite = fSys; fi.type = UnityEngine.UI.Image.Type.Sliced; fi.raycastTarget = false;
            sb.Append("exitModal ok ");
        }
        if (s.name == "V2_RecommendedTag") {
            var text = s.parent.Find("V2_FinalChoiceRecommended"); if (text == null) continue;
            var tr = (UnityEngine.RectTransform)text; var gr = (UnityEngine.RectTransform)s; var d = gr.sizeDelta - tr.sizeDelta;
            gr.pivot = tr.pivot; gr.anchoredPosition = tr.anchoredPosition - new UnityEngine.Vector2((0.5f - tr.pivot.x) * d.x, (0.5f - tr.pivot.y) * d.y);
            sb.Append("tag centred ");
        }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hudPath);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return sb.ToString();
