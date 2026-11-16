using UnityEngine;
using UnityEngine.UI;

/// <summary>Decoration only: slides one rect from A to B again and again (a light sweep across a prompt, a scan line down a list), fading it at both ends.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiSweep : MonoBehaviour
{
    [SerializeField] private RectTransform mover;
    [SerializeField] private Graphic moverGraphic;
    [SerializeField] private Vector2 from;
    [SerializeField] private Vector2 to;
    [SerializeField, Min(0.1f)] private float travelSeconds = 1.6f;
    [SerializeField, Min(0f)] private float pauseSeconds = 1.6f;
    [SerializeField, Range(0f, 1f)] private float peakAlpha = 0.5f;
    private float clock;

    public void Configure(RectTransform target, Graphic graphic, Vector2 start, Vector2 end, float travel, float pause, float alpha)
    {
        mover = target;
        moverGraphic = graphic;
        from = start;
        to = end;
        travelSeconds = Mathf.Max(0.1f, travel);
        pauseSeconds = Mathf.Max(0f, pause);
        peakAlpha = alpha;
    }

    private void OnEnable()
    {
        clock = 0f;
    }

    private void Update()
    {
        if (mover == null) return;
        clock += Time.unscaledDeltaTime;
        float cycle = travelSeconds + pauseSeconds;
        if (clock > cycle) clock -= cycle;
        float k = Mathf.Clamp01(clock / travelSeconds);
        mover.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
        if (moverGraphic != null)
        {
            Color c = moverGraphic.color;
            c.a = peakAlpha * Mathf.Sin(k * Mathf.PI);
            moverGraphic.color = c;
        }
    }
}
