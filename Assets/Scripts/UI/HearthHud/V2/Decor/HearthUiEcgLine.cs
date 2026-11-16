using UnityEngine;
using UnityEngine.UI;

/// <summary>Decoration only: a heartbeat trace drawn across this rect, with a bright head that travels left to right and a fading tail. Shows no real data.</summary>
[RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
public sealed class HearthUiEcgLine : MaskableGraphic
{
    [SerializeField, Range(1f, 8f)] private float beatsAcross = 3.5f;
    [SerializeField, Min(0.05f)] private float sweepsPerSecond = 0.45f;
    [SerializeField, Range(0.5f, 6f)] private float thickness = 2f;
    [SerializeField, Range(0f, 1f)] private float tailAlpha = 0.18f;
    [SerializeField, Range(16, 200)] private int segments = 110;
    private float head;

    public void Configure(float beats, float sweeps, float lineThickness)
    {
        beatsAcross = beats;
        sweepsPerSecond = Mathf.Max(0.05f, sweeps);
        thickness = lineThickness;
        SetVerticesDirty();
    }

    private void Update()
    {
        if (!Application.isPlaying) return;
        head = Mathf.Repeat(head + Time.unscaledDeltaTime * sweepsPerSecond, 1f);
        SetVerticesDirty();
    }

    // one beat, t in 0..1, result about -0.3..1
    private static float Beat(float t)
    {
        float p = Mathf.Exp(-Mathf.Pow((t - 0.18f) / 0.045f, 2f)) * 0.12f;
        float q = -Mathf.Exp(-Mathf.Pow((t - 0.36f) / 0.014f, 2f)) * 0.18f;
        float r = Mathf.Exp(-Mathf.Pow((t - 0.40f) / 0.016f, 2f));
        float s = -Mathf.Exp(-Mathf.Pow((t - 0.44f) / 0.016f, 2f)) * 0.30f;
        float w = Mathf.Exp(-Mathf.Pow((t - 0.66f) / 0.06f, 2f)) * 0.20f;
        return p + q + r + s + w;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 1f || rect.height <= 1f) return;
        float baseY = rect.yMin + rect.height * 0.32f;
        float amp = rect.height * 0.62f;
        float half = thickness * 0.5f;
        float headPos = Application.isPlaying ? head : 0.8f;
        Vector2 prev = Vector2.zero;
        for (int i = 0; i <= segments; i++)
        {
            float x = i / (float)segments;
            Vector2 point = new Vector2(rect.xMin + rect.width * x, baseY + Beat(Mathf.Repeat(x * beatsAcross, 1f)) * amp);
            if (i > 0)
            {
                float behind = Mathf.Repeat(headPos - x, 1f);
                Color32 c = color;
                c.a = (byte)(color.a * 255f * Mathf.Lerp(1f, tailAlpha, Mathf.Clamp01(behind * 1.6f)));
                Vector2 dir = (point - prev).normalized;
                Vector2 n = new Vector2(-dir.y, dir.x) * half;
                int v = vh.currentVertCount;
                vh.AddVert(prev - n, c, Vector2.zero);
                vh.AddVert(prev + n, c, Vector2.zero);
                vh.AddVert(point + n, c, Vector2.zero);
                vh.AddVert(point - n, c, Vector2.zero);
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v, v + 2, v + 3);
            }
            prev = point;
        }
    }
}
