// Read-only: URP shadow support for additional lights, and the door's components.
var a = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
var q = UnityEngine.QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
var sb = new System.Text.StringBuilder();
foreach (var x in new[] { a, q }) if (x != null) sb.Append(x.name + " addShadows=" + x.supportsAdditionalLightShadows + " addLightsMode=" + x.additionalLightsRenderingMode + " perObj=" + x.maxAdditionalLightsCount + " shadowAtlas=" + x.additionalLightsShadowmapResolution + " softShadows=" + x.supportsSoftShadows + "; ");
var door = UnityEngine.GameObject.Find("Floor17/Apartment_17F04/Door_2_Brown (1)");
if (door != null) { foreach (var c in door.GetComponentsInChildren<UnityEngine.Component>(true)) sb.Append(c.gameObject.name + ":" + c.GetType().Name + " "); sb.Append(" static=" + UnityEditor.GameObjectUtility.GetStaticEditorFlags(door)); }
return sb.ToString();
