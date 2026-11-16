using TMPro;
using UnityEngine;

/// <summary>
/// Decoration only: keeps a keycap frame around the first word of a prompt text ("E  ACCESS TERMINAL" becomes a box around E), whatever the text is set to.
/// The prompt's string and the code that writes it stay as they are; only the drawn glyphs are nudged apart so the frame has room
/// (the key moves left, the rest moves right, by half the gap each). Hides the frame when the first word is too long to be a key.
/// </summary>
[DisallowMultipleComponent]
public sealed class HearthUiKeycapFollower : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private RectTransform keycap;
    [SerializeField] private Vector2 padding = new Vector2(9f, 4f);
    [Tooltip("Extra room opened between the key and the rest of the line, in the text's own units.")]
    [SerializeField, Min(0f)] private float extraGap = 16f;
    [SerializeField, Range(1, 12)] private int maxKeyCharacters = 5;
    private bool applying;
    private bool pending;

    public void Configure(TMP_Text promptText, RectTransform frame, Vector2 pad, float gap)
    {
        text = promptText;
        keycap = frame;
        padding = pad;
        extraGap = Mathf.Max(0f, gap);
        pending = true;
    }

    private void OnEnable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
        pending = true;
    }

    private void OnDisable()
    {
        TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
    }

    // TMP rebuilds the glyphs whenever the string, size or rect changes; the nudge has to be put back each time
    private void OnTextChanged(Object changed)
    {
        if (!applying && changed == text) pending = true;
    }

    private void LateUpdate()
    {
        if (!pending || text == null || keycap == null) return;
        pending = false;
        Apply(false);
    }

    /// <summary>Recomputes the frame now. Also used by edit-mode preview renders.</summary>
    public void Refresh()
    {
        if (text == null || keycap == null) return;
        Apply(true);
    }

    private void Apply(bool rebuild)
    {
        applying = true;
        try
        {
            if (!text.gameObject.activeInHierarchy) return;
            if (rebuild) text.ForceMeshUpdate();
            TMP_TextInfo info = text.textInfo;
            if (info == null) return;
            int end = -1;
            for (int i = 0; i < info.characterCount; i++)
            {
                if (char.IsWhiteSpace(info.characterInfo[i].character)) break;
                end = i;
            }

            bool show = end >= 0 && end < maxKeyCharacters && info.characterCount > end + 1;
            keycap.gameObject.SetActive(show);
            if (!show) return;

            float half = extraGap * 0.5f;
            if (half > 0f)
            {
                for (int i = 0; i < info.characterCount; i++)
                {
                    TMP_CharacterInfo c = info.characterInfo[i];
                    if (!c.isVisible) continue;
                    Vector3[] vertices = info.meshInfo[c.materialReferenceIndex].vertices;
                    float dx = i <= end ? -half : half;
                    for (int v = 0; v < 4; v++) vertices[c.vertexIndex + v].x += dx;
                }
                text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
            }

            Vector3 min = info.characterInfo[0].bottomLeft;
            Vector3 max = info.characterInfo[end].topRight;
            float ascender = info.characterInfo[0].ascender;
            float descender = info.characterInfo[0].descender;
            Transform from = text.rectTransform;
            Transform to = keycap.parent;
            Vector3 a = to.InverseTransformPoint(from.TransformPoint(new Vector3(min.x - half, descender, 0f)));
            Vector3 b = to.InverseTransformPoint(from.TransformPoint(new Vector3(max.x - half, ascender, 0f)));
            keycap.pivot = new Vector2(0.5f, 0.5f);
            keycap.localPosition = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
            keycap.sizeDelta = new Vector2(Mathf.Abs(b.x - a.x) + padding.x * 2f, Mathf.Abs(b.y - a.y) + padding.y * 2f);
        }
        finally
        {
            applying = false;
        }
    }
}
