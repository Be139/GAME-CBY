// UI pass 2f, 2026-11-09: the Field Unit dialogue in the 17F03 inspection overlay had no backdrop (transparent image, stroke-only frame), so its text sat on the 3D scene
// with the inspection panel's lines running through it. Its own image becomes dark glass, like the subtitle backdrop.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var path = "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); string r = "missing";
try {
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "FieldUnitDialogueSurface") { var im = t.GetComponent<UnityEngine.UI.Image>(); im.color = new UnityEngine.Color(0.031f, 0.067f, 0.094f, 0.88f); im.raycastTarget = false; r = "backdrop set"; }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return r;
