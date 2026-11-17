using TMPro;
using UnityEngine;

/// <summary>Decoration only: keeps the backing of a card as tall as the text it holds, and can pin one extra object beside the line that starts with a keyword
/// (the heartbeat trace beside "Heart"), hiding it when no line starts with that keyword. Runs when the text changes; touches no gameplay state.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiCardFit : MonoBehaviour
{
    [SerializeField] private TMP_Text body;
    [SerializeField] private RectTransform backing;
    [SerializeField, Min(0f)] private float bottomPadding = 18f;
    [SerializeField, Min(0f)] private float minimumHeight = 120f;
    [SerializeField] private RectTransform keywordFollower;
    [SerializeField] private string keyword = "Heart";
    [SerializeField] private Vector2 followerOffset = new Vector2(238f, 6f);

    private string shown;

    public void Configure(TMP_Text bodyText, RectTransform backingRect, float padding, float minHeight, RectTransform follower, string word, Vector2 offset)
    {
        body = bodyText;
        backing = backingRect;
        bottomPadding = Mathf.Max(0f, padding);
        minimumHeight = Mathf.Max(0f, minHeight);
        keywordFollower = follower;
        keyword = word;
        followerOffset = offset;
    }

    private void OnEnable()
    {
        shown = null;
    }

    private void LateUpdate()
    {
        if (body == null) return;
        string current = body.text;
        if (string.Equals(current, shown, System.StringComparison.Ordinal)) return;
        shown = current;
        Fit();
    }

    /// <summary>Recomputes the backing height and the follower position from the current text.</summary>
    public void Fit()
    {
        if (body == null) return;
        body.ForceMeshUpdate();
        RectTransform bodyRect = body.rectTransform;
        RectTransform card = (RectTransform)transform;
        float textHeight = string.IsNullOrEmpty(body.text) ? 0f : body.preferredHeight;

        if (backing != null && backing.parent == card)
        {
            // body and backing share this card as parent; the card and the body are top-anchored
            float contentBottom = -bodyRect.anchoredPosition.y + textHeight + bottomPadding;
            float wanted = Mathf.Max(minimumHeight, contentBottom);
            Vector2 min = backing.offsetMin;
            min.y = card.rect.height - wanted;
            backing.offsetMin = min;
        }

        if (keywordFollower == null) return;
        int line = -1;
        TMP_TextInfo info = body.textInfo;
        if (!string.IsNullOrEmpty(keyword) && info != null)
        {
            for (int i = 0; i < info.lineCount && line < 0; i++)
            {
                TMP_LineInfo li = info.lineInfo[i];
                if (li.characterCount < keyword.Length) continue;
                bool match = true;
                for (int k = 0; k < keyword.Length && match; k++)
                {
                    match = info.characterInfo[li.firstCharacterIndex + k].character == keyword[k];
                }

                if (match) line = i;
            }
        }

        keywordFollower.gameObject.SetActive(line >= 0);
        if (line < 0) return;
        TMP_LineInfo found = info.lineInfo[line];
        // top of that line in the body's local space, converted to "pixels below the card top"
        Vector3 world = bodyRect.TransformPoint(new Vector3(0f, found.ascender, 0f));
        Vector3 inCard = card.InverseTransformPoint(world);
        float topFromCardTop = card.rect.yMax - inCard.y;
        keywordFollower.anchoredPosition = new Vector2(bodyRect.anchoredPosition.x + followerOffset.x, -(topFromCardTop + followerOffset.y));
    }
}
