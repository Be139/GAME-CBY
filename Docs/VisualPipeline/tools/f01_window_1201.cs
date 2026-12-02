// 2026-12-01: the 17F01 living-room morning window (F01_MorningWindow) was a flat emissive white box that clipped to pure white.
// It now shows T_F01_MorningView.png (painted by f01_morning_view.py) through a URP Unlit material, at brightness V_WIN.
// Old material file: tools/_work/backup_1201b/M_F01_MorningGlass.mat. Safe to run more than once.
var texPath = "Assets/Art/Generated/Rooms/shared/T_F01_MorningView.png";
var matPath = "Assets/Art/Generated/Rooms/shared/M_F01_MorningGlass.mat";
UnityEditor.AssetDatabase.ImportAsset(texPath, UnityEditor.ImportAssetOptions.ForceUpdate);
var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(texPath);
ti.sRGBTexture = true; ti.wrapMode = UnityEngine.TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.maxTextureSize = 1024;
ti.textureCompression = UnityEditor.TextureImporterCompression.CompressedHQ; ti.SaveAndReimport();
var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Texture2D>(texPath);
var mat = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Material>(matPath);
float k = V_WIN;
mat.shader = UnityEngine.Shader.Find("Universal Render Pipeline/Unlit");
mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", UnityEngine.Vector2.one); mat.SetTextureOffset("_BaseMap", UnityEngine.Vector2.zero);
mat.SetColor("_BaseColor", new UnityEngine.Color(k, k, k, 1f));
mat.SetFloat("_Surface", 0f); mat.DisableKeyword("_EMISSION"); mat.renderQueue = -1;
UnityEditor.EditorUtility.SetDirty(mat); UnityEditor.AssetDatabase.SaveAssets();
// Morning-only objects in the living room: shown only in the MorningReview stage through the existing lighting rule "早晨回顾柔光"
// on Gameplay/FlowManagers/MinLoopLightingStateController (night replay and corridor stages see the real balcony and city).
var liv = "Floor17/Apartment_17F01/VisualPass_17F01Living/";
var names = new[] { liv + "Shell/F01_MorningWindow", liv + "Atmos_1115/Light_MorningShape", liv + "Atmos_1115/Shafts_FFD9A8_014", liv + "Lights/Light_MorningSun" };
var ctrl = UnityEngine.Object.FindObjectOfType<MinLoopLightingStateController>(true);
var so = new UnityEditor.SerializedObject(ctrl); var rules = so.FindProperty("rules"); int added = 0; string ruleName = "";
for (int i = 0; i < rules.arraySize; i++) {
    var r = rules.GetArrayElementAtIndex(i); var st = r.FindPropertyRelative("activeStages"); bool morning = false;
    for (int s2 = 0; s2 < st.arraySize; s2++) if (st.GetArrayElementAtIndex(s2).enumNames[st.GetArrayElementAtIndex(s2).enumValueIndex] == "MorningReview") morning = true;
    if (!morning) continue; ruleName = r.FindPropertyRelative("label").stringValue;
    var ao = r.FindPropertyRelative("activeObjects");
    foreach (var n in names) { var go = UnityEngine.GameObject.Find(n); if (go == null) return "missing " + n; bool has = false;
        for (int j = 0; j < ao.arraySize; j++) if (ao.GetArrayElementAtIndex(j).objectReferenceValue == go) has = true;
        if (!has) { ao.arraySize++; ao.GetArrayElementAtIndex(ao.arraySize - 1).objectReferenceValue = go; added++; } }
    break;
}
so.ApplyModifiedProperties();
var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
if (added > 0) { UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene); }
return "window material: Unlit, view texture " + tex.width + "x" + tex.height + ", brightness " + k + "; rule '" + ruleName + "' +" + added + " morning objects; dirty=" + scene.isDirty;
