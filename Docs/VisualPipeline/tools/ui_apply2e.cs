// UI pass 2e, 2026-11-09: the 17F03 inspection overlay (entity inspection, Field Unit dialogue, A/B disposition) gets the same kit as the HUD panels.
// Panel frame; recall and choice buttons get the kit frame at rest, a softer glow and kit frame when focused; the RECOMMENDED label gets the tag frame.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string K = "Assets/UI/HEARTH/V2/StyleKit_1109/";
var fSys = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + "UI_Frame_System.png");
var cyan = new UnityEngine.Color(0.51f, 0.863f, 0.92f);
var path = "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab";
var bak = "E:/GAME-CBY_VisualBackup/ui_backup_1109/" + System.IO.Path.GetFileName(path); if (!System.IO.File.Exists(bak)) System.IO.File.Copy(path, bak);

System.Action<UnityEngine.Transform, string, float, float> AddFrame = (parent, name, inset, alpha) => {
    var old = parent.Find(name); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var go = new UnityEngine.GameObject(name, typeof(UnityEngine.RectTransform)); go.layer = parent.gameObject.layer; var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(parent, false);
    rt.anchorMin = UnityEngine.Vector2.zero; rt.anchorMax = UnityEngine.Vector2.one; rt.offsetMin = new UnityEngine.Vector2(inset, inset); rt.offsetMax = new UnityEngine.Vector2(-inset, -inset);
    var im = go.AddComponent<UnityEngine.UI.Image>(); im.sprite = fSys; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = new UnityEngine.Color(1f, 1f, 1f, alpha); im.raycastTarget = false;
};
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var sb = new System.Text.StringBuilder(); int n = 0;
try {
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) {
        if (t.name == "InspectionPanel") { AddFrame(t, "V2_KitFrame", 0f, 1f); n++; }
        if (t.name == "RecallHighlight" || t.name == "ChoiceA" || t.name == "ChoiceB") { AddFrame(t, "V2_KitFrame", 5f, 0.8f); n++; }
        if (t.name == "Recommended" && t.parent != null && t.parent.name.StartsWith("Choice")) { AddFrame(t, "V2_RecommendedTag", 10f, 0.75f); n++; }
    }
    foreach (var im in root.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
        var pn = im.transform.parent != null ? im.transform.parent.name : "";
        if (pn == "Highlighted" && im.name == "Glow") im.color = new UnityEngine.Color(cyan.r, cyan.g, cyan.b, 0.22f);
        else if (pn == "Highlighted" && im.name == "Background") im.color = new UnityEngine.Color(cyan.r, cyan.g, cyan.b, 0.16f);
        else if (pn == "Highlighted" && im.name == "Frame") { im.sprite = fSys; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = UnityEngine.Color.white; im.pixelsPerUnitMultiplier = 1f; }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return "inspectionFrames=" + n;
