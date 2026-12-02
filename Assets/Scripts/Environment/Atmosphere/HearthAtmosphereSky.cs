using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Painted gradient sky driven from a volume profile. When any parameter is overridden by an active volume,
/// <see cref="HearthAtmosphereFeature"/> hands these values to the HEARTH/SkyGradient skybox for that camera; otherwise the skybox
/// keeps its material values. Lets a story stage or a space change the sky (bands, sunset glow, stars, cloud streaks) without editing the material.
/// </summary>
[Serializable, VolumeComponentMenuForRenderPipeline("HEARTH/Atmosphere Sky", typeof(UniversalRenderPipeline))]
public sealed class HearthAtmosphereSky : VolumeComponent
{
    [Header("Bands")]
    public ColorParameter zenith = new ColorParameter(new Color(0.039f, 0.063f, 0.188f), true, false, true);
    public ColorParameter mid = new ColorParameter(new Color(0.157f, 0.188f, 0.431f), true, false, true);
    public ColorParameter horizon = new ColorParameter(new Color(0.557f, 0.431f, 0.651f), true, false, true);
    public ColorParameter ground = new ColorParameter(new Color(0.078f, 0.078f, 0.137f), true, false, true);
    public ClampedFloatParameter midHeight = new ClampedFloatParameter(0.28f, 0.05f, 0.8f);
    public ClampedFloatParameter horizonHeight = new ClampedFloatParameter(0.09f, 0.01f, 0.4f);

    [Header("Sunset glow")]
    public ColorParameter glow = new ColorParameter(new Color(1f, 0.557f, 0.322f), true, false, true);
    public ClampedFloatParameter glowAmount = new ClampedFloatParameter(0.9f, 0f, 1f);
    public ClampedFloatParameter glowWidth = new ClampedFloatParameter(2.2f, 0.5f, 8f);
    public ClampedFloatParameter glowHeight = new ClampedFloatParameter(0.16f, 0.02f, 0.6f);

    [Header("Detail")]
    public ClampedFloatParameter exposure = new ClampedFloatParameter(1f, 0f, 3f);
    [Tooltip("Faint twinkling stars above the mid band.")]
    public ClampedFloatParameter stars = new ClampedFloatParameter(0f, 0f, 1f);
    [Tooltip("Thin painted cloud streaks, lit on the sunset side.")]
    public ClampedFloatParameter clouds = new ClampedFloatParameter(0f, 0f, 1f);
    public ClampedFloatParameter cloudHeight = new ClampedFloatParameter(0.12f, 0f, 0.6f);
    public ColorParameter cloudLit = new ColorParameter(new Color(1f, 0.62f, 0.45f), true, false, true);
    public ColorParameter cloudShade = new ColorParameter(new Color(0.12f, 0.1f, 0.22f), true, false, true);

    /// <summary>True when an active volume overrides at least one sky value for the current camera.</summary>
    public bool IsActive()
    {
        if (!active) return false;
        for (int i = 0; i < parameters.Count; i++)
        {
            if (parameters[i].overrideState) return true;
        }
        return false;
    }
}
