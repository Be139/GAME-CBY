// UI pass 2d, 2026-11-09: exit confirm dimmer goes under the dialog panel and its Image component is enabled (it was disabled as well as hidden).
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var hudPath = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(hudPath); var sb = new System.Text.StringBuilder();
try {
    foreach (var s in root.GetComponentsInChildren<UnityEngine.Transform>(true)) {
        if (s.name != "Slide24_ExitConfirm") continue;
        var dim = s.Find("ShapeFill_001"); var modal = s.Find("ShapeFill_034");
        dim.GetComponent<UnityEngine.UI.Image>().enabled = true; var mim = modal.GetComponent<UnityEngine.UI.Image>(); sb.Append("modalWasEnabled=" + mim.enabled + " "); mim.enabled = true;
        if (modal.GetSiblingIndex() < dim.GetSiblingIndex()) modal.SetSiblingIndex(dim.GetSiblingIndex());
        sb.Append("dim=" + dim.GetSiblingIndex() + " modal=" + modal.GetSiblingIndex());
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hudPath);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return sb.ToString();
