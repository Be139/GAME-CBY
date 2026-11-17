using System.Collections.Generic;
using UnityEngine;

/// <summary>Look only: characters standing inside this box get their base colour multiplied by a tint, so a figure lit by light probes sits in the graded light of the room
/// instead of standing out pale (17F02 bedroom at night). Uses a property block per renderer; materials and gameplay are not touched, and the tint is removed on leaving the box.</summary>
[DisallowMultipleComponent]
public sealed class HearthActorTintZone : MonoBehaviour
{
    [SerializeField] private Vector3 size = new Vector3(6f, 3.2f, 6f);
    [SerializeField] private Color tint = new Color(0.55f, 0.62f, 0.9f, 1f);
    [SerializeField, Min(0.05f)] private float refreshSeconds = 0.4f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private readonly List<SkinnedMeshRenderer> tinted = new List<SkinnedMeshRenderer>();
    private MaterialPropertyBlock block;
    private float nextRefresh;

    public void Configure(Vector3 boxSize, Color actorTint)
    {
        size = boxSize;
        tint = actorTint;
    }

    private void OnEnable()
    {
        nextRefresh = 0f;
    }

    private void OnDisable()
    {
        for (int i = 0; i < tinted.Count; i++) Clear(tinted[i]);
        tinted.Clear();
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + refreshSeconds;

        for (int i = tinted.Count - 1; i >= 0; i--)
        {
            SkinnedMeshRenderer r = tinted[i];
            if (r == null) { tinted.RemoveAt(i); continue; }
            if (!r.gameObject.activeInHierarchy || !Contains(r.bounds.center)) { Clear(r); tinted.RemoveAt(i); }
        }

        SkinnedMeshRenderer[] all = FindObjectsOfType<SkinnedMeshRenderer>();
        for (int i = 0; i < all.Length; i++)
        {
            SkinnedMeshRenderer r = all[i];
            if (tinted.Contains(r) || !Contains(r.bounds.center)) continue;
            Apply(r);
            tinted.Add(r);
        }
    }

    public bool Contains(Vector3 worldPosition)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);
        return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.y) <= size.y * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f;
    }

    private void Apply(SkinnedMeshRenderer r)
    {
        if (block == null) block = new MaterialPropertyBlock();
        Material[] mats = r.sharedMaterials;
        for (int m = 0; m < mats.Length; m++)
        {
            if (mats[m] == null || !mats[m].HasProperty(BaseColorId)) continue;
            r.GetPropertyBlock(block, m);
            block.SetColor(BaseColorId, mats[m].GetColor(BaseColorId) * tint);
            r.SetPropertyBlock(block, m);
        }
    }

    private static void Clear(SkinnedMeshRenderer r)
    {
        if (r == null) return;
        int count = r.sharedMaterials.Length;
        for (int m = 0; m < count; m++) r.SetPropertyBlock(null, m);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(tint.r, tint.g, tint.b, 0.9f);
        Gizmos.DrawWireCube(Vector3.zero, size);
    }
}
