using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// One row of a system menu (title screen, pause menu, end screen).
public sealed class HearthMenuOption
{
    public readonly string label;
    public readonly Func<string> value;
    public readonly Action confirm;
    public readonly Action<int> adjust;

    public HearthMenuOption(string label, Action confirm)
    {
        this.label = label;
        this.confirm = confirm;
    }

    private HearthMenuOption(string label, Func<string> value, Action<int> adjust, Action confirm)
    {
        this.label = label;
        this.value = value;
        this.adjust = adjust;
        this.confirm = confirm;
    }

    // A setting row: Left/Right (or a click on the value) calls adjust with -1/+1.
    public static HearthMenuOption Setting(string label, Func<string> value, Action<int> adjust)
    {
        return new HearthMenuOption(label, value, adjust, null);
    }
}

// Draws a vertical list of HearthMenuOption rows cloned from an authored item template and
// handles keys, hover and clicks. It runs on real time (not HearthGameClock), so it keeps
// working while the game is paused. Text styling comes from the template and HearthUiTypography.
[DisallowMultipleComponent]
public sealed class HearthSystemMenuView : MonoBehaviour
{
    [Header("Layout")]
    [SerializeField] private CanvasGroup group;
    [SerializeField] private TMP_Text heading;
    [SerializeField] private TMP_Text detail;
    [Tooltip("Inactive row template: a TMP_Text label with an optional child TMP_Text named Value.")]
    [SerializeField] private RectTransform itemTemplate;
    [SerializeField, Min(1f)] private float itemStep = 60f;
    [Tooltip("Thin line drawn under the selected label.")]
    [SerializeField] private RectTransform selectionLine;
    [SerializeField] private TMP_Text keyHint;
    [Tooltip("Label alignment for plain rows and for setting rows (label + value).")]
    [SerializeField] private TextAlignmentOptions plainAlignment = TextAlignmentOptions.Center;
    [SerializeField] private TextAlignmentOptions settingAlignment = TextAlignmentOptions.Left;

    [Header("Colours")]
    [SerializeField] private Color normalColor = new Color(0.843f, 0.902f, 0.965f, 0.62f);
    [SerializeField] private Color selectedColor = new Color(0.878f, 0.592f, 0.247f, 1f);

    [Header("Input")]
    [SerializeField] private bool acceptMouse = true;

    [Header("Sound (AudioSource should ignore listener pause)")]
    [SerializeField] private AudioSource uiAudio;
    [SerializeField] private AudioClip moveClip;
    [SerializeField] private AudioClip confirmClip;
    [SerializeField] private AudioClip backClip;

    private sealed class Row
    {
        public RectTransform rect;
        public TMP_Text label;
        public TMP_Text value;
    }

    private readonly List<Row> rows = new List<Row>();
    private IList<HearthMenuOption> options;
    private Action back;
    private int selected;
    private int shownFrame = -1;
    private float lineGrow = 1f;
    private Coroutine fadeRoutine;

    public bool InputEnabled { get; set; }
    public bool IsVisible { get { return group != null && group.alpha > 0.001f; } }
    public int SelectedIndex { get { return selected; } }
    public int OptionCount { get { return options != null ? options.Count : 0; } }
    public CanvasGroup Group { get { return group; } }

    private void Awake()
    {
        if (itemTemplate != null)
        {
            itemTemplate.gameObject.SetActive(false);
        }
    }

    private void Update()
    {
        if (InputEnabled && Time.frameCount > shownFrame)
        {
            ReadKeys();
        }

        AnimateSelectionLine();
    }

    // Replaces the visible rows. The key that opened the page is ignored on this frame.
    public void ShowPage(
        string headingText,
        string detailText,
        IList<HearthMenuOption> pageOptions,
        int selectedIndex,
        Action onBack,
        string hintText)
    {
        options = pageOptions;
        back = onBack;
        shownFrame = Time.frameCount;
        SetText(heading, headingText);
        SetText(detail, detailText);
        SetText(keyHint, hintText);
        BuildRows();
        selected = OptionCount > 0 ? Mathf.Clamp(selectedIndex, 0, OptionCount - 1) : 0;
        RefreshRows();
        lineGrow = 0f;
    }

    // Re-reads the value text of every row (after a setting changed).
    public void RefreshRows()
    {
        // A page with any setting row lines every row up on the setting alignment (so BACK sits under the labels).
        bool settingPage = false;
        for (int i = 0; options != null && i < options.Count; i++)
        {
            settingPage |= options[i].value != null;
        }

        for (int i = 0; i < rows.Count; i++)
        {
            Row row = rows[i];
            bool active = options != null && i < options.Count;
            row.rect.gameObject.SetActive(active);
            if (!active)
            {
                continue;
            }

            HearthMenuOption option = options[i];
            row.label.text = option.label;
            row.label.alignment = settingPage ? settingAlignment : plainAlignment;
            row.label.color = i == selected ? selectedColor : normalColor;
            if (row.value != null)
            {
                SetValueText(row.value, option.value != null ? option.value() : string.Empty);
                row.value.color = row.label.color;
            }
        }

        PlaceSelectionLine();
    }

    public void SetVisible(bool visible, float fadeSeconds)
    {
        if (group == null)
        {
            return;
        }

        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        group.blocksRaycasts = visible;
        group.interactable = visible;
        if (!isActiveAndEnabled || fadeSeconds <= 0f)
        {
            group.alpha = visible ? 1f : 0f;
            return;
        }

        fadeRoutine = StartCoroutine(Fade(visible ? 1f : 0f, fadeSeconds));
    }

    public IEnumerator FadeTo(float alpha, float seconds)
    {
        if (fadeRoutine != null)
        {
            StopCoroutine(fadeRoutine);
            fadeRoutine = null;
        }

        yield return Fade(alpha, seconds);
    }

    public void Move(int direction)
    {
        if (OptionCount == 0)
        {
            return;
        }

        int next = (selected + direction + OptionCount) % OptionCount;
        Select(next, true);
    }

    public void Adjust(int direction)
    {
        if (options == null || selected >= options.Count || options[selected].adjust == null)
        {
            return;
        }

        options[selected].adjust(direction);
        Play(moveClip);
        RefreshRows();
    }

    public void ConfirmSelected()
    {
        if (options == null || selected >= options.Count)
        {
            return;
        }

        HearthMenuOption option = options[selected];
        if (option.confirm != null)
        {
            Play(confirmClip);
            option.confirm();
        }
        else if (option.adjust != null)
        {
            Adjust(1);
        }
    }

    public void Back()
    {
        if (back == null)
        {
            return;
        }

        Play(backClip);
        back();
    }

    internal void PointerEntered(int index)
    {
        if (acceptMouse && InputEnabled && index != selected && index < OptionCount)
        {
            Select(index, true);
        }
    }

    internal void PointerClicked(int index, bool onValue, bool rightHalf)
    {
        if (!acceptMouse || !InputEnabled || index >= OptionCount || Time.frameCount <= shownFrame)
        {
            return;
        }

        if (index != selected)
        {
            Select(index, false);
        }

        HearthMenuOption option = options[index];
        if (onValue && option.adjust != null)
        {
            Adjust(rightHalf ? 1 : -1);
            return;
        }

        ConfirmSelected();
    }

    private void ReadKeys()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
        {
            Move(-1);
        }
        else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            Move(1);
        }
        else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
        {
            Adjust(-1);
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
        {
            Adjust(1);
        }
        else if (Input.GetKeyDown(KeyCode.Space) ||
                 Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ConfirmSelected();
        }
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
        {
            Back();
        }
    }

    private void Select(int index, bool playSound)
    {
        selected = index;
        lineGrow = 0f;
        RefreshRows();
        if (playSound)
        {
            Play(moveClip);
        }
    }

    private void BuildRows()
    {
        if (itemTemplate == null)
        {
            return;
        }

        int needed = OptionCount;
        while (rows.Count < needed)
        {
            int index = rows.Count;
            RectTransform clone = Instantiate(itemTemplate, itemTemplate.parent, false);
            clone.name = "Item" + (index + 1).ToString("00");
            clone.gameObject.SetActive(true);
            clone.anchoredPosition = itemTemplate.anchoredPosition + new Vector2(0f, -itemStep * index);
            Row row = new Row
            {
                rect = clone,
                label = clone.GetComponent<TMP_Text>()
            };
            Transform valueTransform = clone.Find("Value");
            row.value = valueTransform != null ? valueTransform.GetComponent<TMP_Text>() : null;
            AddPointer(row.label, index, false);
            AddPointer(row.value, index, true);
            rows.Add(row);
        }
    }

    private void AddPointer(TMP_Text text, int index, bool isValue)
    {
        if (text == null)
        {
            return;
        }

        text.raycastTarget = acceptMouse;
        HearthMenuItemPointer pointer = text.GetComponent<HearthMenuItemPointer>();
        if (pointer == null)
        {
            pointer = text.gameObject.AddComponent<HearthMenuItemPointer>();
        }

        pointer.Bind(this, index, isValue);
    }

    private void PlaceSelectionLine()
    {
        if (selectionLine == null)
        {
            return;
        }

        bool show = options != null && selected < options.Count && selected < rows.Count;
        selectionLine.gameObject.SetActive(show);
        if (!show)
        {
            return;
        }

        TMP_Text label = rows[selected].label;
        label.ForceMeshUpdate();
        Bounds bounds = label.textBounds;
        RectTransform labelRect = label.rectTransform;
        selectionLine.SetParent(labelRect, false);
        selectionLine.anchorMin = labelRect.pivot;
        selectionLine.anchorMax = labelRect.pivot;
        selectionLine.pivot = new Vector2(0.5f, 0.5f);
        selectionLine.anchoredPosition = new Vector2(bounds.center.x, bounds.min.y - 7f);
        selectionLine.localScale = new Vector3(lineGrow, 1f, 1f);
        selectionLine.sizeDelta = new Vector2(Mathf.Max(8f, bounds.size.x + 12f), selectionLine.sizeDelta.y);
    }

    private void AnimateSelectionLine()
    {
        if (selectionLine == null || lineGrow >= 1f)
        {
            return;
        }

        lineGrow = Mathf.MoveTowards(lineGrow, 1f, Time.unscaledDeltaTime / 0.14f);
        selectionLine.localScale = new Vector3(lineGrow, 1f, 1f);
    }

    private IEnumerator Fade(float target, float seconds)
    {
        float start = group.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(start, target, t / seconds);
            yield return null;
        }

        group.alpha = target;
        fadeRoutine = null;
    }

    private void Play(AudioClip clip)
    {
        if (uiAudio != null && clip != null)
        {
            uiAudio.PlayOneShot(clip);
        }
    }

    // Setting values arrive as "<    value    >". Shown as written, the arrows move with the value's width,
    // so they sat on different columns from row to row (WINDOWED against 80). Here the left arrow sits on
    // the left edge of the value box, the right arrow on its right edge and the value is centred between.
    private static void SetValueText(TMP_Text target, string value)
    {
        string text = value ?? string.Empty;
        if (text.Length < 2 || text[0] != '<' || text[text.Length - 1] != '>')
        {
            target.text = text;
            return;
        }

        string inner = text.Substring(1, text.Length - 2).Trim();
        float box = Mathf.Max(1f, target.rectTransform.rect.width);
        float innerWidth = target.GetPreferredValues(inner).x;
        float arrowWidth = target.GetPreferredValues(">").x;
        float innerStart = Mathf.Max(0f, (box - innerWidth) * 0.5f) / box * 100f;
        float arrowStart = Mathf.Max(0f, box - arrowWidth) / box * 100f;
        target.alignment = TextAlignmentOptions.Left;
        target.text = "<noparse><</noparse><pos=" +
            innerStart.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%>" + inner +
            "<pos=" + arrowStart.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%>>";
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text == null)
        {
            return;
        }

        text.text = value ?? string.Empty;
        text.gameObject.SetActive(!string.IsNullOrEmpty(value));
    }
}
