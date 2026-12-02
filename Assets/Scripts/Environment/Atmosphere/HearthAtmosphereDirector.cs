using UnityEngine;

/// <summary>The atmosphere layers that <see cref="HearthAtmosphereDirector"/> can switch independently.</summary>
public enum HearthAtmosphereLayer
{
    Sky,
    Fog,
    Space,
    CameraLook,
    Effects
}

/// <summary>
/// One switch per atmosphere layer, so each can be compared on and off in the editor or in Play mode without touching the bake:
///   Sky        - volume-driven painted sky (HearthAtmosphereSky); off = the skybox material's own values.
///   Fog        - stylised air haze and distance atmosphere (HearthAtmosphereFog); off = no fog at all.
///   Space      - the per-space volumes (HearthSpaceGrade: grade, air, bloom of each room); off = only the global look.
///   CameraLook - camera-only looks (HearthCameraAtmosphere, e.g. the companion robot's machine vision).
///   Effects    - light shafts and glow cards (HEARTH/LightShaft, HEARTH/GlowCard).
/// The global look itself (tonemapping, base grade, bloom, vignette, grain) stays on the dusk Global Volume.
/// Put one on Gameplay/Atmosphere_1201. Purely visual; no gameplay state.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent]
public sealed class HearthAtmosphereDirector : MonoBehaviour
{
    private static readonly int FxOffId = Shader.PropertyToID("_HearthFxOff");
    private static HearthAtmosphereDirector current;

    [SerializeField] private bool skyLayer = true;
    [SerializeField] private bool fogLayer = true;
    [SerializeField] private bool spaceLayer = true;
    [SerializeField] private bool cameraLookLayer = true;
    [SerializeField] private bool effectsLayer = true;

    public static bool SkyLayerOn { get { return current == null || current.skyLayer; } }
    public static bool FogLayerOn { get { return current == null || current.fogLayer; } }
    public static bool EffectsLayerOn { get { return current == null || current.effectsLayer; } }

    public bool GetLayer(HearthAtmosphereLayer layer)
    {
        switch (layer)
        {
            case HearthAtmosphereLayer.Sky: return skyLayer;
            case HearthAtmosphereLayer.Fog: return fogLayer;
            case HearthAtmosphereLayer.Space: return spaceLayer;
            case HearthAtmosphereLayer.CameraLook: return cameraLookLayer;
            default: return effectsLayer;
        }
    }

    /// <summary>Switches one layer; used by debug tools and comparison captures.</summary>
    public void SetLayer(HearthAtmosphereLayer layer, bool on)
    {
        switch (layer)
        {
            case HearthAtmosphereLayer.Sky: skyLayer = on; break;
            case HearthAtmosphereLayer.Fog: fogLayer = on; break;
            case HearthAtmosphereLayer.Space: spaceLayer = on; break;
            case HearthAtmosphereLayer.CameraLook: cameraLookLayer = on; break;
            default: effectsLayer = on; break;
        }
        Apply();
    }

    private void OnEnable()
    {
        current = this;
        Apply();
    }

    private void OnDisable()
    {
        if (current != this) return;
        current = null;
        HearthSpaceGrade.SetGlobalScale(1f);
        HearthCameraAtmosphere.LayerEnabled = true;
        Shader.SetGlobalFloat(FxOffId, 0f);
    }

    private void OnValidate()
    {
        if (isActiveAndEnabled) Apply();
    }

    private void Apply()
    {
        current = this;
        HearthSpaceGrade.SetGlobalScale(spaceLayer ? 1f : 0f);
        HearthCameraAtmosphere.LayerEnabled = cameraLookLayer;
        Shader.SetGlobalFloat(FxOffId, effectsLayer ? 0f : 1f);
    }
}
