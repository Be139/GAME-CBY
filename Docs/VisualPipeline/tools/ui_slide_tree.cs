// Read-only: the scripts on the HUD root, and the full tree of a few panels (image sprite/colour/size, text, components), to plan the restyle.
var root = UnityEditor.PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab");
var sb = new System.Text.StringBuilder();
try {
    foreach (var mb in root.GetComponents<UnityEngine.MonoBehaviour>()) sb.Append("root:" + mb.GetType().Name + " ");
    sb.Append("\n");
    var want = new System.Collections.Generic.HashSet<string>(new[] { "SLIDES" });
    System.Action<UnityEngine.Transform, int> Dump = null;
    Dump = (t, depth) => {
        var rt = t as UnityEngine.RectTransform; var line = new string(' ', depth * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)");
        if (rt != null) line += " " + rt.rect.width.ToString("0") + "x" + rt.rect.height.ToString("0") + "@" + rt.anchoredPosition.ToString("0");
        var im = t.GetComponent<UnityEngine.UI.Image>(); if (im != null) line += " [img " + (im.sprite ? im.sprite.name : "-") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(im.color) + " " + im.type + "]";
        var tx = t.GetComponent<TMPro.TMP_Text>(); if (tx != null) line += " [txt '" + tx.text.Replace("\n", "|").Substring(0, System.Math.Min(40, tx.text.Length)) + "' " + tx.fontSize.ToString("0") + "px " + (tx.font ? tx.font.name.Replace(" SDF", "") : "-") + " #" + UnityEngine.ColorUtility.ToHtmlStringRGBA(tx.color) + "]";
        foreach (var mb in t.GetComponents<UnityEngine.MonoBehaviour>()) { var n = mb.GetType().Name; if (n != "Image" && n != "TextMeshProUGUI" && n != "CanvasScaler" && n != "GraphicRaycaster") line += " {" + n + "}"; }
        sb.Append(line + "\n");
        foreach (UnityEngine.Transform c in t) Dump(c, depth + 1);
    };
    foreach (var t in root.GetComponentsInChildren<UnityEngine.Transform>(true)) if (want.Contains(t.name)) Dump(t, 0);
} finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
System.IO.File.WriteAllText(@"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/tree_slides.txt", sb.ToString());
return "lines=" + sb.ToString().Split('\n').Length;
