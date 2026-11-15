// The subtitle player recolours the backdrop at runtime, so the backdrop keeps its original sprite and colour, and the border and corner brackets sit on a separate child it never touches.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
const string K = "Assets/UI/HEARTH/V2/StyleKit_1109/";
UnityEditor.AssetDatabase.Refresh();
foreach (var f in new[] { "UI_Frame_System", "UI_Frame_Human" }) { var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(K + f + ".png"); ti.textureType = UnityEditor.TextureImporterType.Sprite; ti.spriteImportMode = UnityEditor.SpriteImportMode.Single; ti.spriteBorder = new UnityEngine.Vector4(20, 20, 20, 20); ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.textureCompression = UnityEditor.TextureImporterCompression.Uncompressed; ti.SaveAndReimport(); }
var frameSys = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(K + "UI_Frame_System.png");
UnityEngine.Sprite squareFilled = null; foreach (var g in UnityEditor.AssetDatabase.FindAssets("Square Filled t:Sprite")) { var s = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Sprite>(UnityEditor.AssetDatabase.GUIDToAssetPath(g)); if (s != null && s.name == "Square Filled") { squareFilled = s; break; } }
var path = "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab";
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); var sb = new System.Text.StringBuilder();
foreach (var im in root.GetComponentsInChildren<UnityEngine.UI.Image>(true)) if (im.name == "Backdrop") {
    im.sprite = squareFilled; im.type = UnityEngine.UI.Image.Type.Sliced; im.color = UnityEngine.Color.white; sb.Append("backdrop restored(" + (squareFilled != null) + ") ");
    var old = im.transform.Find("V2_Frame"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
    var go = new UnityEngine.GameObject("V2_Frame", typeof(UnityEngine.RectTransform)); go.layer = 5; var rt = (UnityEngine.RectTransform)go.transform; rt.SetParent(im.transform, false);
    rt.anchorMin = UnityEngine.Vector2.zero; rt.anchorMax = UnityEngine.Vector2.one; rt.offsetMin = UnityEngine.Vector2.zero; rt.offsetMax = UnityEngine.Vector2.zero; rt.SetAsFirstSibling();
    var fi = go.AddComponent<UnityEngine.UI.Image>(); fi.sprite = frameSys; fi.type = UnityEngine.UI.Image.Type.Sliced; fi.color = UnityEngine.Color.white; fi.raycastTarget = false; sb.Append("frame added ");
}
UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, path); UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return sb.ToString();
