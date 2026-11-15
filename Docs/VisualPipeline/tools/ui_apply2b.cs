// UI pass 2b, 2026-11-09: buttons without a ButtonFrame show only a dark fill at rest; give them the same kit frame so every option has a clear border (B3), red on shutdown screens.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string K = "Assets/UI/HEARTH/V2/StyleKit_1109/";
var fSys = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + "UI_Frame_System.png"); var fHum = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + "UI_Frame_Human.png"); var fAlert = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + "UI_Frame_Alert.png");
var hudPath = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(hudPath); int n = 0;
try {
    foreach (var s in root.GetComponentsInChildren<UnityEngine.Transform>(true)) {
        if (!s.name.StartsWith("Slide") || s.parent == null || (s.parent.name != "PanelLayer" && s.parent.name != "FullscreenTakeoverLayer")) continue;
        bool alert = s.name.Contains("Warning") || s.name.Contains("Shutdown"); bool human = s.name.Contains("Photo");
        var fs = alert ? fAlert : (human ? fHum : fSys);
        foreach (UnityEngine.Transform b in s) {
            if (!b.name.StartsWith("Button_") || b.Find("ButtonFrame") != null) continue;
            var old = b.Find("V2_KitFrame"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var go = new UnityEngine.GameObject("V2_KitFrame", typeof(UnityEngine.RectTransform)); go.layer = b.gameObject.layer;
            var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(b, false); rt.anchorMin = UnityEngine.Vector2.zero; rt.anchorMax = UnityEngine.Vector2.one; rt.offsetMin = new UnityEngine.Vector2(5f, 5f); rt.offsetMax = new UnityEngine.Vector2(-5f, -5f);
            var im = go.AddComponent<UnityEngine.UI.Image>(); im.sprite = fs; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = new UnityEngine.Color(1f, 1f, 1f, 0.8f); im.raycastTarget = false; n++;
        }
    }
    UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hudPath);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return "buttonFrames=" + n;
