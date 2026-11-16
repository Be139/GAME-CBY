using UnityEngine;
using UnityEngine.UI;

/// <summary>Decoration only: breathes the alpha of one graphic (or a whole CanvasGroup) between two values. No gameplay state.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiPulse : MonoBehaviour
{
    [SerializeField] private Graphic target;
    [SerializeField] private CanvasGroup group;
    [SerializeField, Range(0f, 1f)] private float minAlpha = 0.25f;
    [SerializeField, Range(0f, 1f)] private float maxAlpha = 1f;
    [SerializeField, Min(0.1f)] private float periodSeconds = 1.6f;
    [SerializeField] private float phaseOffsetSeconds;

    public void Configure(Graphic graphic, float min, float max, float period)
    {
        target = graphic;
        minAlpha = min;
        maxAlpha = max;
        periodSeconds = Mathf.Max(0.1f, period);
    }

    private void Update()
    {
        float k = 0.5f - 0.5f * Mathf.Cos((Time.unscaledTime + phaseOffsetSeconds) / periodSeconds * Mathf.PI * 2f);
        float alpha = Mathf.Lerp(minAlpha, maxAlpha, k);
        if (group != null)
        {
            group.alpha = alpha;
            return;
        }
        if (target == null) return;
        Color c = target.color;
        if (!Mathf.Approximately(c.a, alpha))
        {
            c.a = alpha;
            target.color = c;
        }
    }
}
