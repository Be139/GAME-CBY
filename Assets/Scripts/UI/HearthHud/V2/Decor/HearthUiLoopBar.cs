using UnityEngine;

/// <summary>Decoration only: a bar that fills from left to right, holds, and starts again. The bar's pivot must be on its left edge; only its X scale is animated.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiLoopBar : MonoBehaviour
{
    [SerializeField] private RectTransform bar;
    [SerializeField, Range(0f, 1f)] private float startFill = 0.08f;
    [SerializeField, Range(0f, 1f)] private float endFill = 0.82f;
    [SerializeField, Min(0.1f)] private float fillSeconds = 3.2f;
    [SerializeField, Min(0f)] private float holdSeconds = 0.8f;
    private float clock;

    public void Configure(RectTransform target, float start, float end, float fill, float hold)
    {
        bar = target;
        startFill = start;
        endFill = end;
        fillSeconds = Mathf.Max(0.1f, fill);
        holdSeconds = Mathf.Max(0f, hold);
    }

    private void OnEnable()
    {
        clock = 0f;
    }

    private void Update()
    {
        if (bar == null) return;
        clock += Time.unscaledDeltaTime;
        if (clock > fillSeconds + holdSeconds) clock = 0f;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(clock / fillSeconds));
        Vector3 s = bar.localScale;
        s.x = Mathf.Lerp(startFill, endFill, k);
        bar.localScale = s;
    }
}
