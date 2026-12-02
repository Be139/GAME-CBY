using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Stylised fog for the HEARTH atmosphere layer, edited like any URP volume override (add it to a Volume Profile).
/// Two independent layers:
///   Air        - short-range haze inside a space (gives a room or hall depth without touching the bake).
///   Atmosphere - long-range colour gradient with height falloff, blended into the sky horizon (aerial perspective over the city).
/// A warm forward glow towards the sunset direction tints the atmosphere. Drawn by <see cref="HearthAtmosphereFeature"/>; replaces Unity's built-in fog.
/// Per-space values come from the space's volume (HearthSpaceGrade), so the fog blends at doorways like the colour grade.
/// </summary>
[Serializable, VolumeComponentMenuForRenderPipeline("HEARTH/Atmosphere Fog", typeof(UniversalRenderPipeline))]
public sealed class HearthAtmosphereFog : VolumeComponent
{
    [Header("Air (inside a space)")]
    [Tooltip("Haze colour (linear, before grading).")]
    public ColorParameter airColor = new ColorParameter(new Color(0.18f, 0.2f, 0.34f), true, false, true);
    [Tooltip("How much haze sits in front of the far end of the space. 0 = off.")]
    public ClampedFloatParameter airOpacity = new ClampedFloatParameter(0f, 0f, 1f);
    [Tooltip("Distance (m) where the haze starts.")]
    public MinFloatParameter airStart = new MinFloatParameter(1.5f, 0f);
    [Tooltip("Distance (m) where the haze reaches its full opacity.")]
    public MinFloatParameter airEnd = new MinFloatParameter(25f, 0.1f);

    [Header("Atmosphere (distance)")]
    [Tooltip("Colour where the atmosphere starts.")]
    public ColorParameter nearColor = new ColorParameter(new Color(0.12f, 0.13f, 0.26f), true, false, true);
    [Tooltip("Colour at the end distance.")]
    public ColorParameter farColor = new ColorParameter(new Color(0.3f, 0.26f, 0.45f), true, false, true);
    [Tooltip("Maximum opacity of the atmosphere. 0 = off.")]
    public ClampedFloatParameter farOpacity = new ClampedFloatParameter(0f, 0f, 1f);
    public MinFloatParameter farStart = new MinFloatParameter(40f, 0f);
    public MinFloatParameter farEnd = new MinFloatParameter(700f, 1f);
    [Tooltip("Ramp shape: below 1 thickens quickly, above 1 stays clear longer.")]
    public ClampedFloatParameter curve = new ClampedFloatParameter(0.8f, 0.2f, 4f);
    [Tooltip("World height (m) under which the atmosphere is densest.")]
    public FloatParameter heightBase = new FloatParameter(0f);
    [Tooltip("How fast the atmosphere thins above the base height (per metre). 0 = no height effect.")]
    public MinFloatParameter heightFalloff = new MinFloatParameter(0f, 0f);
    [Tooltip("Share of the atmosphere kept high above the base height.")]
    public ClampedFloatParameter heightFloor = new ClampedFloatParameter(0.35f, 0f, 1f);
    [Tooltip("How much the far colour turns into the sky's horizon colour.")]
    public ClampedFloatParameter skyBlend = new ClampedFloatParameter(0.6f, 0f, 1f);

    [Header("Sky haze and glow")]
    [Tooltip("Haze drawn over the sky near the horizon, so the city melts into it.")]
    public ClampedFloatParameter skyHaze = new ClampedFloatParameter(0f, 0f, 1f);
    [Tooltip("How high above the horizon the haze reaches (view direction height).")]
    public ClampedFloatParameter hazeHeight = new ClampedFloatParameter(0.15f, 0.01f, 1f);
    public ColorParameter glowColor = new ColorParameter(new Color(1f, 0.55f, 0.3f), true, false, true);
    [Tooltip("Forward glow towards the sunset direction (the sky's glow direction).")]
    public ClampedFloatParameter glowStrength = new ClampedFloatParameter(0f, 0f, 2f);
    public ClampedFloatParameter glowPower = new ClampedFloatParameter(6f, 1f, 64f);

    public bool IsActive()
    {
        return active && (airOpacity.value > 0f || farOpacity.value > 0f || skyHaze.value > 0f);
    }
}
