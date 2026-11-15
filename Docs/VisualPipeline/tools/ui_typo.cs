// 2026-11-09: typo on the exit-confirm page, "Compnion Unit · Preferences" -> "Companion Unit · Preferences" (the settings pages already spell it right).
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
var hudPath = "Assets/Prefabs/UI/HearthHud/V2/HearthHudRoot_V2.prefab"; var root = UnityEditor.PrefabUtility.LoadPrefabContents(hudPath); int n = 0;
try { foreach (var t in root.GetComponentsInChildren<TMPro.TMP_Text>(true)) if (t.text.Contains("Compnion")) { t.text = t.text.Replace("Compnion", "Companion"); n++; } UnityEditor.PrefabUtility.SaveAsPrefabAsset(root, hudPath); } finally { UnityEditor.PrefabUtility.UnloadPrefabContents(root); }
return "fixed=" + n;
