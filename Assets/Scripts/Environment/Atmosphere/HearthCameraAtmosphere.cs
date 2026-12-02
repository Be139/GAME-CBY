using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A look that only some cameras see, such as the companion robot's machine vision during replays.
/// The object carries a global Volume (higher priority than the space volumes); just before each camera renders,
/// its weight becomes <see cref="weight"/> for the listed cameras and 0 for every other camera. No colliders, no gameplay state.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Volume))]
public sealed class HearthCameraAtmosphere : MonoBehaviour
{
    private static readonly List<HearthCameraAtmosphere> Looks = new List<HearthCameraAtmosphere>();
    private static bool hooked;

    [Tooltip("Cameras that see this look, e.g. Player/CompanionRig/ViewCamera.")]
    [SerializeField] private Camera[] cameras = new Camera[0];
    [SerializeField, Range(0f, 1f)] private float weight = 1f;

    private Volume volume;

    /// <summary>Set by HearthAtmosphereDirector; false turns every camera look off.</summary>
    public static bool LayerEnabled { get; set; } = true;

    public void Configure(Camera[] targetCameras, float lookWeight)
    {
        cameras = targetCameras ?? new Camera[0];
        weight = Mathf.Clamp01(lookWeight);
    }

    public bool Sees(Camera camera)
    {
        if (camera == null || cameras == null) return false;
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == camera) return true;
        }
        return false;
    }

    private void OnEnable()
    {
        volume = GetComponent<Volume>();
        volume.isGlobal = true;
        volume.weight = 0f;
        if (!Looks.Contains(this)) Looks.Add(this);
        if (!hooked)
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            hooked = true;
        }
    }

    private void OnDisable()
    {
        Looks.Remove(this);
        if (volume != null) volume.weight = 0f;
        if (Looks.Count == 0 && hooked)
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            hooked = false;
        }
    }

    private static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
    {
        for (int i = 0; i < Looks.Count; i++)
        {
            HearthCameraAtmosphere look = Looks[i];
            if (look == null || look.volume == null) continue;
            look.volume.weight = LayerEnabled && look.Sees(camera) ? look.weight : 0f;
        }
    }
}
