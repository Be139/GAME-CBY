using TMPro;
using UnityEngine;

/// <summary>Decoration only: shows the text another label holds as an endless upward roll (a data feed), without touching that label's content.
/// The source label keeps receiving text from gameplay code and is only hidden; this copies it twice into its own label and slides that copy.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiStreamRoll : MonoBehaviour
{
    [SerializeField] private TMP_Text source;
    [SerializeField] private TMP_Text roll;
    [SerializeField, Min(0.1f)] private float secondsPerLine = 1.4f;
    [SerializeField, Min(1)] private int minimumLinesToRoll = 3;
    [Header("Optional: keep the window below a title that may wrap")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private RectTransform window;
    [SerializeField] private float windowBottom = 188f;
    [SerializeField] private float titleGap = 4f;

    private string shown;
    private string shownTitle;
    private Vector2 basePosition;
    private bool hasBasePosition;
    private float blockHeight;
    private float lineHeight;
    private float offset;

    public void Configure(TMP_Text sourceText, TMP_Text rollText, float perLineSeconds, int minimumLines)
    {
        source = sourceText;
        roll = rollText;
        secondsPerLine = Mathf.Max(0.1f, perLineSeconds);
        minimumLinesToRoll = Mathf.Max(1, minimumLines);
    }

    public void ConfigureWindow(TMP_Text titleText, RectTransform windowRect, float bottom, float gap)
    {
        title = titleText;
        window = windowRect;
        windowBottom = bottom;
        titleGap = gap;
    }

    private void OnEnable()
    {
        shown = null;
        shownTitle = null;
        offset = 0f;
    }

    private void LateUpdate()
    {
        if (source == null || roll == null) return;
        if (!hasBasePosition)
        {
            basePosition = roll.rectTransform.anchoredPosition;
            hasBasePosition = true;
        }

        // the source label only feeds this one; keep it unseen even if something resets its group alpha
        source.canvasRenderer.SetAlpha(0f);
        if (title != null && window != null)
        {
            string titleNow = title.text;
            if (!string.Equals(titleNow, shownTitle, System.StringComparison.Ordinal))
            {
                // a long title wraps to two lines at runtime; the rolling window starts under whatever height it really takes
                shownTitle = titleNow;
                title.ForceMeshUpdate();
                float top = -title.rectTransform.anchoredPosition.y + (string.IsNullOrEmpty(titleNow) ? 0f : title.preferredHeight) + titleGap;
                window.anchoredPosition = new Vector2(window.anchoredPosition.x, -top);
                window.sizeDelta = new Vector2(window.sizeDelta.x, Mathf.Max(40f, windowBottom - top));
            }
        }

        string current = source.text;
        if (!string.Equals(current, shown, System.StringComparison.Ordinal)) Rebuild(current);

        if (blockHeight <= 0f)
        {
            roll.rectTransform.anchoredPosition = basePosition;
            return;
        }

        offset += Time.unscaledDeltaTime * lineHeight / secondsPerLine;
        if (offset >= blockHeight) offset -= blockHeight;
        roll.rectTransform.anchoredPosition = new Vector2(basePosition.x, basePosition.y + offset);
    }

    private void Rebuild(string text)
    {
        shown = text;
        offset = 0f;
        blockHeight = 0f;
        lineHeight = 0f;
        roll.color = source.color;

        if (string.IsNullOrEmpty(text))
        {
            roll.text = string.Empty;
            return;
        }

        // one copy first, to learn how many lines it really takes after wrapping
        roll.text = text;
        roll.ForceMeshUpdate();
        int lines = roll.textInfo.lineCount;
        if (lines < minimumLinesToRoll) return;

        roll.text = text + "\n" + text;
        roll.ForceMeshUpdate();
        if (roll.textInfo.lineCount < lines * 2) return;
        blockHeight = roll.textInfo.lineInfo[0].baseline - roll.textInfo.lineInfo[lines].baseline;
        lineHeight = blockHeight / lines;
        if (blockHeight <= 0f)
        {
            roll.text = text;
            blockHeight = 0f;
        }
    }
}
