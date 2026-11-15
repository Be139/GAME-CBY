// Read-only survey of the V2 UI prefabs: how many texts, images, which fonts, sprites and colours they use, and the canvas setup.
var sb = new System.Text.StringBuilder();
var paths = new[] { "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab", "Assets/Prefabs/UI/HearthHud/V2/Companion/HearthCompanionHudRoot_V2.prefab", "Assets/Prefabs/UI/HearthSubtitle/V2/HearthSubtitleVisualCanvas_V2.prefab", "Assets/Prefabs/UI/HearthHud/V2/Inspection/Hearth17F03InspectionPanel_V2.prefab", "Assets/Prefabs/UI/HearthHud/V2/Terminals/Terminal_17F01_V2.prefab", "Assets/Prefabs/UI/HearthHud/V2/PhotoArchive/HearthPhotoArchiveWorldView_V2.prefab" };
var fonts = new System.Collections.Generic.Dictionary<string, int>(); var sprites = new System.Collections.Generic.Dictionary<string, int>(); var colors = new System.Collections.Generic.Dictionary<string, int>();
foreach (var p in paths) {
    var root = UnityEditor.PrefabUtility.LoadPrefabContents(p); if (root == null) { sb.AppendLine("missing " + p); continue; }
    var tmps = root.GetComponentsInChildren<TMPro.TMP_Text>(true); var imgs = root.GetComponentsInChildren<UnityEngine.UI.Image>(true); var canv = root.GetComponentsInChildren<UnityEngine.Canvas>(true);
    sb.Append(System.IO.Path.GetFileNameWithoutExtension(p) + ": tmp=" + tmps.Length + " img=" + imgs.Length + " canvases=" + canv.Length);
    foreach (var c in canv) { sb.Append(" [" + c.renderMode + " sort=" + c.sortingOrder + "]"); break; }
    var scaler = root.GetComponentInChildren<UnityEngine.UI.CanvasScaler>(true); if (scaler != null) sb.Append(" ref=" + scaler.referenceResolution);
    sb.AppendLine();
    foreach (var t in tmps) { var f = t.font != null ? t.font.name : "-"; int n; fonts.TryGetValue(f, out n); fonts[f] = n + 1; var col = "#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(t.color); colors.TryGetValue(col, out n); colors[col] = n + 1; }
    foreach (var im in imgs) { var s = im.sprite != null ? im.sprite.name : "(none)"; int n; sprites.TryGetValue(s, out n); sprites[s] = n + 1; var col = "#" + UnityEngine.ColorUtility.ToHtmlStringRGBA(im.color); colors.TryGetValue(col, out n); colors[col] = n + 1; }
    UnityEditor.PrefabUtility.UnloadPrefabContents(root);
}
sb.Append("fonts: "); foreach (var kv in fonts) sb.Append(kv.Key + " x" + kv.Value + "; "); sb.AppendLine();
sb.Append("sprites: "); foreach (var kv in sprites) sb.Append(kv.Key + " x" + kv.Value + "; "); sb.AppendLine();
var top = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>(colors); top.Sort((a, b) => b.Value.CompareTo(a.Value));
sb.Append("colours: "); for (int i = 0; i < top.Count && i < 18; i++) sb.Append(top[i].Key + " x" + top[i].Value + "; ");
var fontAssets = UnityEditor.AssetDatabase.FindAssets("t:TMP_FontAsset"); sb.AppendLine(); sb.Append("TMP font assets in project: "); foreach (var g in fontAssets) sb.Append(System.IO.Path.GetFileName(UnityEditor.AssetDatabase.GUIDToAssetPath(g)) + "; ");
return sb.ToString();
