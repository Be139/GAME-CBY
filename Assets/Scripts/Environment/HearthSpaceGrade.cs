using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Gives one space its own colour grade without trigger colliders (colliders would get in the way of interaction and location raycasts).
/// The object carries a global Volume; just before each camera renders, the volume's weight is set from how far inside this box that camera is.
/// So every camera (player, companion view, terminals, the intro camera) gets the grade of the space it stands in, blended at the doorways.
/// </summary>
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Volume))]
public sealed class HearthSpaceGrade : MonoBehaviour
{
    [Tooltip("Box size in this object's local space; the object's position and rotation place it.")]
    [SerializeField] private Vector3 size = new Vector3(6f, 3.2f, 6f);
    [Tooltip("Distance inside the box over which the grade fades in.")]
    [SerializeField, Min(0.01f)] private float blendDistance = 1.2f;
    [SerializeField, Range(0f, 1f)] private float maxWeight = 1f;

    private static readonly List<HearthSpaceGrade> Zones = new List<HearthSpaceGrade>();
    private static bool hooked;
    private static readonly Dictionary<Camera, float> CameraScales = new Dictionary<Camera, float>();
    private static float globalScale = 1f;
    private Volume volume;

    /// <summary>Multiplies every space volume for every camera (1 = normal, 0 = all spaces off). HearthAtmosphereDirector's Space switch uses it.</summary>
    public static void SetGlobalScale(float scale)
    {
        globalScale = Mathf.Clamp01(scale);
    }

    public void Configure(Vector3 boxSize, float blend, float weight)
    {
        size = boxSize;
        blendDistance = Mathf.Max(0.01f, blend);
        maxWeight = Mathf.Clamp01(weight);
    }

    /// <summary>Multiplies every space grade for one camera (1 = normal, 0 = no room grade). Terminal cameras use a low value so screen pages keep the UI colours.</summary>
    public static void SetCameraScale(Camera camera, float scale)
    {
        if (camera == null) return;
        if (scale >= 0.999f) CameraScales.Remove(camera);
        else CameraScales[camera] = Mathf.Clamp01(scale);
    }

    private void OnEnable()
    {
        volume = GetComponent<Volume>();
        volume.isGlobal = true;
        volume.weight = 0f;
        if (!Zones.Contains(this)) Zones.Add(this);
        if (!hooked)
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            hooked = true;
        }
    }

    private void OnDisable()
    {
        Zones.Remove(this);
        if (volume != null) volume.weight = 0f;
        if (Zones.Count == 0 && hooked)
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            hooked = false;
        }
    }

    private static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
    {
        Vector3 position = camera.transform.position;
        float cameraScale;
        if (!CameraScales.TryGetValue(camera, out cameraScale)) cameraScale = 1f;
        cameraScale *= globalScale;
        for (int i = 0; i < Zones.Count; i++)
        {
            HearthSpaceGrade zone = Zones[i];
            if (zone != null && zone.volume != null) zone.volume.weight = zone.WeightAt(position) * cameraScale;
        }
    }

    /// <summary>0 outside the box, rising to the maximum once the point is the blend distance inside every face.</summary>
    public float WeightAt(Vector3 worldPosition)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);
        Vector3 half = size * 0.5f;
        float inside = Mathf.Min(half.x - Mathf.Abs(local.x), Mathf.Min(half.y - Mathf.Abs(local.y), half.z - Mathf.Abs(local.z)));
        return maxWeight * Mathf.Clamp01(inside / blendDistance);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.9f);
        Gizmos.DrawWireCube(Vector3.zero, size);
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.3f);
        Gizmos.DrawWireCube(Vector3.zero, size - Vector3.one * blendDistance * 2f);
    }
}
