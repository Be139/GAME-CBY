// Switches the 20 night window materials to HEARTH/CityWindowNight. The materials stay where they are, so every tower that used them changes at once and the window controller keeps working.
// Variants P1-P4 differ only in seed and how many windows are lit, so neighbouring towers do not repeat.
if (UnityEditor.EditorApplication.isPlaying) return "skip: play mode";
UnityEditor.AssetDatabase.Refresh();
var sh = UnityEngine.Shader.Find("HEARTH/CityWindowNight"); if (sh == null) return "shader not found (compile error?)";
var sb = new System.Text.StringBuilder(); int n = 0;
var ratios = new[] { 0.42f, 0.5f, 0.36f, 0.46f };
foreach (var g in UnityEditor.AssetDatabase.FindAssets("t:Material M_WindowNight_", new[] { "Assets/materials/City/WindowNight" })) {
    var path = UnityEditor.AssetDatabase.GUIDToAssetPath(g); var m = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(path);
    var baseMap = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
    m.shader = sh;
    bool kit = m.name.Contains("jcBld");
    m.SetTexture("_BaseMap", kit ? baseMap : null);
    m.SetFloat("_MaskFromBase", kit ? 1f : 0f);
    m.SetVector("_CellSize", kit ? new UnityEngine.Vector4(1.6f, 3.2f, 0, 0) : new UnityEngine.Vector4(1.9f, 3.6f, 0, 0));
    int variant = m.name.EndsWith("_P2") ? 1 : m.name.EndsWith("_P3") ? 2 : m.name.EndsWith("_P4") ? 3 : 0;
    m.SetFloat("_LitRatio", ratios[variant]); m.SetFloat("_Seed", variant * 3.7f + (kit ? 11f : 0f)); m.SetFloat("_Intensity", 1.6f);
    UnityEditor.EditorUtility.SetDirty(m); n++;
}
UnityEditor.AssetDatabase.SaveAssets();
return "materials switched " + n;
