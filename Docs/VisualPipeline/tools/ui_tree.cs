// Read-only: hierarchy of a UI prefab down to DEPTH levels, with what each node draws (image sprite/colour, text font/size/sample) and its rect size.
var path = "PREFAB"; int maxDepth = DEPTH;
var root = UnityEditor.PrefabUtility.LoadPrefabContents(path); if (root == null) return "missing";
var sb = new System.Text.StringBuilder();
System.Action<UnityEngine.Transform, int> walk = null;
walk = (t, d) => {
    if (d > maxDepth) return;
    var line = new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)");
    var rt = t as UnityEngine.RectTransform; if (rt != null) line += " " + rt.rect.width.ToString("0") + "x" + rt.rect.height.ToString("0");
    var im = t.GetComponent<UnityEngine.UI.Image>(); if (im != null) line += " [img " + (im.sprite ? im.sprite.name : "-") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(im.color) + " " + im.type + "]";
    var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) { var s = tx.text ?? ""; s = s.Replace("\n", " "); if (s.Length > 28) s = s.Substring(0, 28); line += " [txt " + (tx.font ? tx.font.name.Replace(" SDF", "") : "-") + " " + tx.fontSize.ToString("0") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGB(tx.color) + " '" + s + "']"; }
    int kids = t.childCount; int imgs = t.GetComponentsInChildren<UnityEngine.UI.Image>(true).Length;
    if (d == maxDepth && kids > 0) line += " {+" + kids + " children, " + imgs + " imgs}";
    sb.AppendLine(line);
    foreach (UnityEngine.Transform c in t) walk(c, d + 1);
};
walk(root.transform, 0);
UnityEditor.PrefabUtility.UnloadPrefabContents(root);
return sb.ToString();
