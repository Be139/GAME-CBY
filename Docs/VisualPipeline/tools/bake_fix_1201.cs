// 2026-12-01 bake and shadow quality fix ("mosaic" after the 11-16 CPU bake). Run before rebaking. Old values go to _work/bake_fix_1201_undo.tsv.
// 1. Baked spot/point lights with near-hard shadows (radius 0.05/0.10) stair-step on 5 cm lightmap texels. Baked light stays soft (spot 0.25, point 0.3);
//    crisp light shapes come from the few realtime/Mixed lights instead.
// 2. Realtime shadows: every shadowed lamp drew into a 512 px map, the five window-shape lights with HARD shadows over 60-86 degree cones.
//    Tiers become 512/1024/2048 in an 8192 atlas, shape and window lights use the high tier, lamps medium, small points low; all soft, soft quality High.
// 3. Lightmapped quads without lightmap UVs (poster, family photo) sample garbage: they move to light probes.
// 4. Colour grading runs in HDR so the stronger per-space grades of the atmosphere layer keep their range.
var sb = new System.Text.StringBuilder();
var undo = new System.Text.StringBuilder();
System.Func<UnityEngine.Transform, string> P = null;
P = t => t.parent == null ? t.name : P(t.parent) + "/" + t.name;
var inv = System.Globalization.CultureInfo.InvariantCulture;
int soft = 0, tiers = 0, hard = 0, quads = 0;
var highNames = new System.Collections.Generic.HashSet<string> { "Light_Moon", "Light_BedDusk", "Light_AvaBlinds", "Light_BlindStripes", "Light_MorningSun", "Light_MorningShape", "Light_LilyDoorGap" };
foreach (var l in UnityEngine.Object.FindObjectsOfType<UnityEngine.Light>(true)) {
  if (l.type == UnityEngine.LightType.Rectangle || l.type == UnityEngine.LightType.Disc || l.type == UnityEngine.LightType.Directional) continue;
  if (l.lightmapBakeType == UnityEngine.LightmapBakeType.Baked && l.shadows != UnityEngine.LightShadows.None) {
    float want = l.type == UnityEngine.LightType.Point ? 0.3f : 0.25f;
    if (l.shadowRadius < want - 0.001f) { undo.AppendLine("R\t" + UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(l) + "\t" + l.shadowRadius.ToString(inv)); l.shadowRadius = want; UnityEditor.EditorUtility.SetDirty(l); soft++; }
    continue;
  }
  if (l.shadows == UnityEngine.LightShadows.None) continue;
  // realtime or mixed with shadows
  var ad = l.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
  if (ad == null) ad = l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
  int tier = (highNames.Contains(l.name) || P(l.transform).Contains("/Shapes_1115/")) ? 2 : (l.type == UnityEngine.LightType.Point ? 0 : 1);
  var so = new UnityEditor.SerializedObject(ad); var tp = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
  if (tp != null && tp.intValue != tier) { undo.AppendLine("T\t" + UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(ad) + "\t" + tp.intValue); tp.intValue = tier; so.ApplyModifiedPropertiesWithoutUndo(); tiers++; }
  if (l.shadows == UnityEngine.LightShadows.Hard) { undo.AppendLine("H\t" + UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(l) + "\t1"); l.shadows = UnityEngine.LightShadows.Soft; UnityEditor.EditorUtility.SetDirty(l); hard++; }
}
foreach (var r in UnityEngine.Object.FindObjectsOfType<UnityEngine.MeshRenderer>(true)) {
  if (r.receiveGI != UnityEngine.ReceiveGI.Lightmaps) continue;
  var f = UnityEditor.GameObjectUtility.GetStaticEditorFlags(r.gameObject);
  if ((f & UnityEditor.StaticEditorFlags.ContributeGI) == 0) continue;
  var mf = r.GetComponent<UnityEngine.MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
  if (mf.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)) continue;
  if (UnityEditor.AssetDatabase.GetAssetPath(mf.sharedMesh) != "Library/unity default resources") continue;
  undo.AppendLine("Q\t" + UnityEditor.GlobalObjectId.GetGlobalObjectIdSlow(r) + "\t0");
  r.receiveGI = UnityEngine.ReceiveGI.LightProbes; UnityEditor.EditorUtility.SetDirty(r); quads++; sb.AppendLine("probe-lit quad: " + P(r.transform));
}
var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
var uso = new UnityEditor.SerializedObject(urp);
System.Action<string, int> setI = (n, v) => { var p = uso.FindProperty(n); if (p == null) { sb.AppendLine("missing " + n); return; } undo.AppendLine("U\t" + n + "\t" + (p.propertyType == UnityEditor.SerializedPropertyType.Enum ? p.enumValueIndex : p.intValue)); if (p.propertyType == UnityEditor.SerializedPropertyType.Enum) p.enumValueIndex = v; else p.intValue = v; };
setI("m_AdditionalLightsShadowmapResolution", 8192);
setI("m_AdditionalLightsShadowResolutionTierLow", 512);
setI("m_AdditionalLightsShadowResolutionTierMedium", 1024);
setI("m_AdditionalLightsShadowResolutionTierHigh", 2048);
var sq = uso.FindProperty("m_SoftShadowQuality"); if (sq != null) { undo.AppendLine("U\tm_SoftShadowQuality\t" + sq.intValue); sq.intValue = 3; }
var cg = uso.FindProperty("m_ColorGradingMode"); if (cg != null) { undo.AppendLine("U\tm_ColorGradingMode\t" + cg.enumValueIndex); cg.enumValueIndex = 1; }
uso.ApplyModifiedPropertiesWithoutUndo(); UnityEditor.EditorUtility.SetDirty(urp);
UnityEditor.AssetDatabase.SaveAssets();
var undoPath = @"D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/bake_fix_1201_undo.tsv";
if (!System.IO.File.Exists(undoPath)) System.IO.File.WriteAllText(undoPath, undo.ToString());
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
sb.AppendLine("baked lights softened=" + soft + " shadow tiers set=" + tiers + " hard->soft=" + hard + " quads->probes=" + quads);
var u2 = new UnityEditor.SerializedObject(urp);
sb.AppendLine("URP atlas=" + u2.FindProperty("m_AdditionalLightsShadowmapResolution").intValue + " tiers=" + u2.FindProperty("m_AdditionalLightsShadowResolutionTierLow").intValue + "/" + u2.FindProperty("m_AdditionalLightsShadowResolutionTierMedium").intValue + "/" + u2.FindProperty("m_AdditionalLightsShadowResolutionTierHigh").intValue + " softQ=" + u2.FindProperty("m_SoftShadowQuality").intValue + " grading=" + u2.FindProperty("m_ColorGradingMode").enumDisplayNames[u2.FindProperty("m_ColorGradingMode").enumValueIndex]);
return sb.ToString();
