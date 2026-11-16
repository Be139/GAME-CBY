using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Decoration only: a few vertical bars that move while a voice is heard. With an AudioSource assigned the bars follow its output level and rest when it is silent;
/// without one they move gently on their own. Can sit just after a text (a speaker name) and take that text's colour.
/// </summary>
[RequireComponent(typeof(CanvasRenderer)), DisallowMultipleComponent]
public sealed class HearthUiWaveBars : MaskableGraphic
{
    [SerializeField] private AudioSource source;
    [SerializeField] private TMP_Text followText;
    [SerializeField] private float followGap = 14f;
    [SerializeField] private bool matchTextColor = true;
    [SerializeField, Range(3, 12)] private int bars = 5;
    [SerializeField, Range(0.1f, 0.9f)] private float barWidthFraction = 0.45f;
    [SerializeField, Range(0f, 1f)] private float restHeight = 0.18f;
    [SerializeField, Min(1f)] private float gain = 26f;
    private readonly float[] samples = new float[64];
    private float[] heights;
    private float level;

    public void Configure(AudioSource audioSource, TMP_Text text, float gap)
    {
        source = audioSource;
        followText = text;
        followGap = gap;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        if (heights == null || heights.Length != bars) heights = new float[bars];
        float target;
        if (source != null)
        {
            if (source.isPlaying)
            {
                source.GetOutputData(samples, 0);
                float sum = 0f;
                for (int i = 0; i < samples.Length; i++) sum += samples[i] * samples[i];
                target = Mathf.Clamp01(Mathf.Sqrt(sum / samples.Length) * gain);
            }
            else
            {
                target = 0f;
            }
        }
        else
        {
            target = 0.45f;
        }

        level = Mathf.Lerp(level, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f));
        for (int i = 0; i < bars; i++)
        {
            float wobble = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * (6.5f + i * 1.7f) + i * 1.3f);
            float goal = Mathf.Max(restHeight, level * wobble);
            heights[i] = Mathf.Lerp(heights[i], goal, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
        }

        if (followText != null)
        {
            bool show = followText.gameObject.activeInHierarchy && !string.IsNullOrEmpty(followText.text);
            if (show)
            {
                if (matchTextColor)
                {
                    Color c = followText.color;
                    if (c != color) color = c;
                }
                // after the name; for a right-aligned name (speaker tab on the right) before it, so the bars stay inside the tab
                Bounds bounds = followText.textBounds;
                bool rightAligned = ((int)followText.alignment & 0x4) != 0;  // TMP horizontal flag: Right
                RectTransform self = rectTransform;
                float edge = rightAligned ? bounds.min.x : bounds.max.x;
                Vector3 local = self.parent.InverseTransformPoint(followText.rectTransform.TransformPoint(new Vector3(edge, bounds.center.y, 0f)));
                float x = rightAligned
                    ? local.x - followGap - self.rect.width * (1f - self.pivot.x)
                    : local.x + followGap + self.rect.width * self.pivot.x;
                self.localPosition = new Vector3(x, local.y, 0f);
            }
            canvasRenderer.SetAlpha(show ? 1f : 0f);
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 1f || rect.height <= 1f) return;
        float slot = rect.width / bars;
        float w = slot * barWidthFraction;
        bool live = Application.isPlaying && heights != null;
        for (int i = 0; i < bars; i++)
        {
            float h01 = live && i < heights.Length ? heights[i] : 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(i * 1.9f + 0.6f));
            float h = Mathf.Max(2f, rect.height * Mathf.Clamp01(h01));
            float x0 = rect.xMin + slot * i + (slot - w) * 0.5f;
            float y0 = rect.center.y - h * 0.5f;
            int v = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0), color, Vector2.zero);
            vh.AddVert(new Vector3(x0, y0 + h), color, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0 + h), color, Vector2.zero);
            vh.AddVert(new Vector3(x0 + w, y0), color, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
