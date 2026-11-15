var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab");
var sb = new System.Text.StringBuilder();
foreach (var nm in new[] { "PersistentHud", "V2_InitialTutorialRoot", "PlayerInteractionPrompt" }) {
  UnityEngine.Transform t0 = null; foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == nm) { t0 = t; break; }
  if (t0 == null) continue;
  foreach (var t in t0.GetComponentsInChildren<UnityEngine.Transform>(true)) {
    int d = 0; var p = t; while (p != t0 && p != null) { d++; p = p.parent; }
    var line = new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)");
    var rt = t as UnityEngine.RectTransform; if (rt != null) line += " " + rt.rect.width.ToString("0") + "x" + rt.rect.height.ToString("0") + " @" + rt.anchoredPosition.ToString("0");
    var im = t.GetComponent<UnityEngine.UI.Image>(); if (im != null) line += " [img " + (im.sprite ? im.sprite.name : "-") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(im.color) + " mat=" + (im.material ? im.material.name : "-") + "]";
    var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) { var s = (tx.text ?? "").Replace("\n", " "); if (s.Length > 30) s = s.Substring(0, 30); line += " [txt " + (tx.font ? tx.font.name.Replace(" SDF", "") : "-") + " " + tx.fontSize.ToString("0") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGB(tx.color) + " '" + s + "']"; }
    sb.AppendLine(line);
  }
}
UnityEngine.Transform bd = null; foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "PanelBackdrop") { bd = t; break; }
if (bd != null) { var im = bd.GetComponent<UnityEngine.UI.Image>(); sb.AppendLine("PanelBackdrop material in HUD: " + (im.material ? im.material.name + " shader=" + im.material.shader.name : "-")); }
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
var c = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab");
foreach (var t in c.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "PanelBackdrop") { var im = t.GetComponent<UnityEngine.UI.Image>(); sb.AppendLine("Companion PanelBackdrop material: " + (im.material ? im.material.name + " shader=" + im.material.shader.name : "-") + " sprite=" + (im.sprite ? UnityEditor.AssetDatabase.GetAssetPath(im.sprite) : "-")); break; }
UnityEditor.PrefabUtility.UnloadPrefabContents(c);
return sb.ToString();
