using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Decoration only: a frame or chip that should exist only while a text has something to show. Hides its graphic when the text is empty or inactive,
/// and (optionally) keeps the graphic centred on the text, because some pages move the text to another row at runtime and the frame must go with it.</summary>
[DisallowMultipleComponent]
public sealed class HearthUiShowWithText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private Graphic graphic;
    [SerializeField] private bool followTextPosition = true;

    public void Configure(TMP_Text watchedText, Graphic shownGraphic)
    {
        text = watchedText;
        graphic = shownGraphic;
    }

    public void Configure(TMP_Text watchedText, Graphic shownGraphic, bool follow)
    {
        text = watchedText;
        graphic = shownGraphic;
        followTextPosition = follow;
    }

    private void LateUpdate()
    {
        if (graphic == null) return;
        bool show = text != null && text.gameObject.activeInHierarchy && text.enabled && !string.IsNullOrWhiteSpace(text.text);
        if (graphic.enabled != show) graphic.enabled = show;
        if (!show || !followTextPosition) return;

        RectTransform textRect = text.rectTransform;
        RectTransform frame = graphic.rectTransform;
        Vector3 textCentre = textRect.TransformPoint(textRect.rect.center);
        Vector3 frameCentre = frame.TransformPoint(frame.rect.center);
        Vector3 delta = textCentre - frameCentre;
        if (delta.sqrMagnitude > 0.0001f) frame.position += delta;
    }
}
