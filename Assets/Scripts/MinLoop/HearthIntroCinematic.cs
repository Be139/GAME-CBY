using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Opening camera sequence shown before the lobby opening. A dedicated camera moves between pairs of anchors and is shown
/// full-screen through its own overlay canvas. The narration is an ordinary dialogue sequence played through the game's
/// subtitle player, so it uses the same subtitle box, voice channel and advance rules as every other line.
/// The lobby flow waits for <see cref="Play"/> and then runs its own opening unchanged.
/// </summary>
[DisallowMultipleComponent]
public sealed class HearthIntroCinematic : MonoBehaviour
{
    [Serializable]
    public sealed class Shot
    {
        public string label;
        public Transform from;
        public Transform to;
        [Range(10f, 90f)] public float fovFrom = 40f;
        [Range(10f, 90f)] public float fovTo = 40f;
        [Min(0.5f)] public float seconds = 7f;
        public AnimationCurve ease = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Min(0f)] public float fadeInSeconds = 0.6f;
        [Min(0f)] public float fadeOutSeconds = 0.6f;
        public string speaker;
        [TextArea(1, 3)] public string caption;
    }

    [Header("Playback")]
    [SerializeField] private bool playOnStart = true;
    [Tooltip("None = the sequence cannot be skipped.")]
    [SerializeField] private KeyCode skipKey = KeyCode.None;
    [SerializeField, Min(0f)] private float skipHintSeconds = 4f;
    [SerializeField, Min(0f)] private float endBlackHoldSeconds = 0.35f;
    [SerializeField] private Shot[] shots = new Shot[0];

    [Header("Narration (the game's own subtitle system)")]
    [SerializeField] private MinLoopSubtitlePlayer narrationPlayer;
    [SerializeField] private HearthDialogueSequence narration;
    [Tooltip("Stretch or shorten every shot by the same factor so the pictures last as long as the narration.")]
    [SerializeField] private bool fitShotsToNarration = true;
    [SerializeField, Min(0f)] private float narrationLeadSeconds = 1.2f;
    [SerializeField, Min(0f)] private float narrationTailSeconds = 1.6f;
    [Tooltip("Screen fader that is black at startup. It is cleared while the sequence runs, so the subtitle canvas shows, and set back to black at the end.")]
    [SerializeField] private HearthScreenFader faderToHold;

    [Header("Camera")]
    [SerializeField] private Camera introCamera;
    [SerializeField] private Camera[] camerasToSuspend = new Camera[0];

    [Header("Overlay")]
    [SerializeField] private Canvas overlayCanvas;
    [SerializeField] private RawImage screenImage;
    [SerializeField] private CanvasGroup blackFade;
    [SerializeField] private RectTransform letterboxTop;
    [SerializeField] private RectTransform letterboxBottom;
    [SerializeField, Range(0f, 0.2f)] private float letterboxFraction = 0.128f;
    [SerializeField, Min(0f)] private float letterboxOpenSeconds = 1.2f;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private TMP_Text skipHintText;

    [Header("Audio (optional)")]
    [SerializeField] private AudioSource music;

    private RenderTexture renderTexture;
    private bool skipRequested;
    private bool narrationRunning;
    private Coroutine narrationRoutine;
    private bool[] suspendedCameraStates;

    public bool IsPlaying { get; private set; }
    public Shot[] Shots { get { return shots; } }
    public Camera IntroCamera { get { return introCamera; } }

    /// <summary>True when the sequence is set up and should run at startup.</summary>
    public bool ShouldPlay
    {
        get { return playOnStart && isActiveAndEnabled && introCamera != null && overlayCanvas != null && shots != null && shots.Length > 0; }
    }

    /// <summary>Sum of the shot lengths as authored, before any fitting to the narration.</summary>
    public float TotalSeconds
    {
        get
        {
            float total = 0f;
            if (shots != null) foreach (Shot shot in shots) if (shot != null) total += shot.seconds;
            return total;
        }
    }

    /// <summary>Length of the narration as the subtitle player will play it: start delays, voice clips (or hold times) and tails.</summary>
    public float NarrationSeconds
    {
        get
        {
            if (narration == null || !narration.HasLines) return 0f;
            float total = narration.PostSequenceDelay;
            foreach (MinLoopSubtitleLine line in narration.Lines)
            {
                if (line == null) continue;
                total += Mathf.Max(0f, line.startDelay) + Mathf.Max(0f, line.voiceTailSeconds);
                total += line.voiceClip != null ? line.voiceClip.length : Mathf.Max(0f, line.holdSeconds);
            }
            return total;
        }
    }

    /// <summary>Factor applied to every shot length when the shots are fitted to the narration; 1 otherwise.</summary>
    public float ShotTimeScale
    {
        get
        {
            float authored = TotalSeconds;
            float spoken = NarrationSeconds;
            if (!fitShotsToNarration || authored <= 0f || spoken <= 0f || narrationPlayer == null) return 1f;
            return (narrationLeadSeconds + spoken + narrationTailSeconds) / authored;
        }
    }

    private void Awake()
    {
        SetOverlayVisible(false);
        if (introCamera != null) introCamera.enabled = false;
    }

    private void Update()
    {
        if (IsPlaying && skipKey != KeyCode.None && Input.GetKeyDown(skipKey)) skipRequested = true;
    }

    private void OnDisable()
    {
        if (IsPlaying) Finish();
    }

    /// <summary>Ends the sequence at the next frame, through a fade to black. Works even when no skip key is set.</summary>
    public void Skip()
    {
        skipRequested = true;
    }

    /// <summary>Plays every shot in order and returns when the screen is black and the overlay is hidden again.</summary>
    public IEnumerator Play()
    {
        if (!ShouldPlay || IsPlaying) yield break;
        IsPlaying = true;
        skipRequested = false;
        float scale = ShotTimeScale;
        Begin();

        bool hasNarration = narrationPlayer != null && narration != null && narration.HasLines;
        if (hasNarration) narrationRoutine = StartCoroutine(NarrationRoutine());

        float elapsedTotal = 0f;
        for (int i = 0; i < shots.Length && !skipRequested; i++)
        {
            Shot shot = shots[i];
            if (shot == null || shot.from == null || shot.to == null) continue;
            bool last = i == shots.Length - 1;
            float seconds = shot.seconds * scale;
            if (!hasNarration) SetCaption(shot.speaker, shot.caption);
            float t = 0f;
            while (t < seconds && !skipRequested)
            {
                Pose(shot, t / seconds);
                float fade = 0f;
                if (shot.fadeInSeconds > 0f) fade = Mathf.Max(fade, 1f - t / shot.fadeInSeconds);
                // the last shot holds its picture until the narration is done, then fades
                bool holdForVoice = last && narrationRunning;
                if (shot.fadeOutSeconds > 0f && !holdForVoice) fade = Mathf.Max(fade, 1f - (seconds - t) / shot.fadeOutSeconds);
                SetBlack(fade);
                // the bars slide away during the last shot, so the frame opens up into the game's own picture
                float bars = last && letterboxOpenSeconds > 0f ? Mathf.Clamp01((seconds - t) / letterboxOpenSeconds) : 1f;
                SetLetterbox(bars);
                if (skipHintText != null) skipHintText.alpha = skipKey != KeyCode.None && elapsedTotal < skipHintSeconds ? 0.6f : 0f;
                yield return null;
                t += HearthGameClock.UnscaledDeltaTime;
                elapsedTotal += HearthGameClock.UnscaledDeltaTime;
            }
        }

        // voice still going after the last picture: wait on the final frame, then fade
        while (narrationRunning && !skipRequested) yield return null;

        float start = blackFade != null ? blackFade.alpha : 1f;
        if (start < 0.99f)
        {
            for (float t = 0f; t < 0.5f; t += HearthGameClock.UnscaledDeltaTime)
            {
                SetBlack(Mathf.Lerp(start, 1f, t / 0.5f));
                yield return null;
            }
        }

        SetBlack(1f);
        SetCaption(null, null);
        StopNarration();
        if (endBlackHoldSeconds > 0f) yield return HearthGameClock.WaitRealtime(endBlackHoldSeconds);
        Finish();
    }

    private IEnumerator NarrationRoutine()
    {
        narrationRunning = true;
        if (narrationLeadSeconds > 0f) yield return HearthGameClock.WaitRealtime(narrationLeadSeconds);
        yield return narrationPlayer.PlaySequenceAsset(narration);
        narrationRunning = false;
        narrationRoutine = null;
    }

    private void StopNarration()
    {
        if (narrationRoutine != null)
        {
            StopCoroutine(narrationRoutine);
            narrationRoutine = null;
            if (narrationPlayer != null && narrationPlayer.IsPlaying) narrationPlayer.Stop();
        }
        narrationRunning = false;
    }

    /// <summary>Editor preview: places the intro camera where it would be at a time in seconds from the start (fitted times included).</summary>
    public void PoseAtTime(float seconds)
    {
        if (shots == null || introCamera == null) return;
        float scale = ShotTimeScale;
        float remaining = Mathf.Max(0f, seconds);
        for (int i = 0; i < shots.Length; i++)
        {
            Shot shot = shots[i];
            if (shot == null || shot.from == null || shot.to == null) continue;
            float length = shot.seconds * scale;
            if (remaining <= length || i == shots.Length - 1)
            {
                Pose(shot, Mathf.Clamp01(remaining / length));
                return;
            }
            remaining -= length;
        }
    }

    private void Pose(Shot shot, float normalized)
    {
        float k = shot.ease != null && shot.ease.length > 0 ? shot.ease.Evaluate(Mathf.Clamp01(normalized)) : Mathf.Clamp01(normalized);
        Transform cam = introCamera.transform;
        cam.SetPositionAndRotation(
            Vector3.LerpUnclamped(shot.from.position, shot.to.position, k),
            Quaternion.SlerpUnclamped(shot.from.rotation, shot.to.rotation, k));
        introCamera.fieldOfView = Mathf.LerpUnclamped(shot.fovFrom, shot.fovTo, k);
    }

    private void Begin()
    {
        int width = Mathf.Max(16, Screen.width), height = Mathf.Max(16, Screen.height);
        renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        renderTexture.name = "HearthIntroCinematic";
        introCamera.targetTexture = renderTexture;
        introCamera.enabled = true;
        if (screenImage != null) screenImage.texture = renderTexture;

        suspendedCameraStates = new bool[camerasToSuspend != null ? camerasToSuspend.Length : 0];
        for (int i = 0; i < suspendedCameraStates.Length; i++)
        {
            if (camerasToSuspend[i] == null) continue;
            suspendedCameraStates[i] = camerasToSuspend[i].enabled;
            camerasToSuspend[i].enabled = false;
        }

        SetBlack(1f);
        SetLetterbox(1f);
        SetOverlayVisible(true);
        // our own black is up now; clear the startup fader so the subtitle canvas above us can be seen
        if (faderToHold != null) faderToHold.SetImmediate(0f);
        if (music != null && music.clip != null) music.Play();
    }

    private void Finish()
    {
        StopNarration();
        // hand the black screen back to the startup fader before our overlay goes away
        if (faderToHold != null) faderToHold.SetImmediate(1f);

        if (suspendedCameraStates != null)
        {
            for (int i = 0; i < suspendedCameraStates.Length; i++)
                if (camerasToSuspend[i] != null) camerasToSuspend[i].enabled = suspendedCameraStates[i];
            suspendedCameraStates = null;
        }

        if (introCamera != null)
        {
            introCamera.enabled = false;
            introCamera.targetTexture = null;
        }
        if (screenImage != null) screenImage.texture = null;
        if (renderTexture != null)
        {
            renderTexture.Release();
            Destroy(renderTexture);
            renderTexture = null;
        }
        if (music != null && music.isPlaying) music.Stop();
        SetOverlayVisible(false);
        IsPlaying = false;
    }

    private void SetOverlayVisible(bool visible)
    {
        if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(visible);
    }

    private void SetBlack(float alpha)
    {
        if (blackFade != null) blackFade.alpha = Mathf.Clamp01(alpha);
    }

    private void SetLetterbox(float amount)
    {
        float fraction = letterboxFraction * Mathf.Clamp01(amount);
        if (letterboxTop != null)
        {
            letterboxTop.anchorMin = new Vector2(0f, 1f - fraction);
            letterboxTop.anchorMax = new Vector2(1f, 1f);
        }
        if (letterboxBottom != null)
        {
            letterboxBottom.anchorMin = new Vector2(0f, 0f);
            letterboxBottom.anchorMax = new Vector2(1f, fraction);
        }
    }

    private void SetCaption(string speaker, string caption)
    {
        if (speakerText != null) speakerText.text = string.IsNullOrEmpty(speaker) ? string.Empty : speaker;
        if (captionText != null) captionText.text = string.IsNullOrEmpty(caption) ? string.Empty : caption;
    }
}
