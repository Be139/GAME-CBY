using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Look only. While a terminal is open and the Field Unit speaks in the right-hand dialogue box, the terminal picture is scaled down a little and moved left,
/// so the box sits beside the page instead of on top of it (the same side-by-side arrangement as the photo archive in 17F04). It eases back when the line ends.
/// Done on the terminal camera's projection only: nothing in the terminal, the dialogue box or the flow is moved or resized.
/// It also lowers the room colour grade on terminal cameras, so a terminal page shows the same colours as the rest of the UI.
/// </summary>
[DisallowMultipleComponent]
public sealed class HearthTerminalDialogueShift : MonoBehaviour
{
    [SerializeField] private MinLoopSubtitlePlayer subtitlePlayer;
    [Tooltip("Left empty, every terminal in the scene is used.")]
    [SerializeField] private HearthTvTerminalController[] terminals;
    [Header("Picture while the right-hand dialogue box is up")]
    [SerializeField, Range(0.5f, 1f)] private float pictureScale = 0.8f;
    [Tooltip("How far the picture moves left, as a fraction of the screen width.")]
    [SerializeField, Range(0f, 0.4f)] private float shiftLeft = 0.17f;
    [SerializeField, Min(0.01f)] private float easeSeconds = 0.35f;
    [Tooltip("Keeps the picture in place across the short gap between two lines.")]
    [SerializeField, Min(0f)] private float releaseDelay = 0.45f;
    [Header("Room colour grade on terminal cameras")]
    [SerializeField, Range(0f, 1f)] private float terminalGradeWeight = 0.15f;

    private readonly List<Camera> shifted = new List<Camera>();
    private float blend;
    private float lastWantedTime = -10f;

    public float Blend { get { return blend; } }

    public void Configure(MinLoopSubtitlePlayer player, float scale, float shift, float gradeWeight)
    {
        subtitlePlayer = player;
        pictureScale = Mathf.Clamp(scale, 0.5f, 1f);
        shiftLeft = Mathf.Clamp(shift, 0f, 0.4f);
        terminalGradeWeight = Mathf.Clamp01(gradeWeight);
    }

    private void OnEnable()
    {
        if (terminals == null || terminals.Length == 0) terminals = FindObjectsOfType<HearthTvTerminalController>(true);
        if (subtitlePlayer == null)
        {
            MinLoopSubtitlePlayer[] players = FindObjectsOfType<MinLoopSubtitlePlayer>(true);
            for (int i = 0; i < players.Length; i++) if (players[i].name == "MinLoopSubtitlePlayer") subtitlePlayer = players[i];
        }

        ApplyGradeWeight(terminalGradeWeight);
    }

    private void OnDisable()
    {
        ResetAll();
        ApplyGradeWeight(1f);
        blend = 0f;
    }

    private void ApplyGradeWeight(float weight)
    {
        if (terminals == null) return;
        for (int i = 0; i < terminals.Length; i++)
        {
            if (terminals[i] != null && terminals[i].TerminalCamera != null) HearthSpaceGrade.SetCameraScale(terminals[i].TerminalCamera, weight);
        }
    }

    private void LateUpdate()
    {
        Camera open = null;
        if (terminals != null)
        {
            for (int i = 0; i < terminals.Length && open == null; i++)
            {
                HearthTvTerminalController t = terminals[i];
                if (t != null && t.IsOpen && t.TerminalCamera != null && t.TerminalCamera.isActiveAndEnabled) open = t.TerminalCamera;
            }
        }

        bool speaking = subtitlePlayer != null && subtitlePlayer.IsPlaying && subtitlePlayer.ActiveChannel == DialogueChannel.Auxiliary &&
                        !subtitlePlayer.ExternalPresentationSuppressed;
        if (open != null && speaking) lastWantedTime = Time.unscaledTime;
        bool wanted = open != null && Time.unscaledTime - lastWantedTime <= releaseDelay;

        blend = Mathf.MoveTowards(blend, wanted ? 1f : 0f, Time.unscaledDeltaTime / easeSeconds);

        // any camera that is no longer the open terminal goes back to its own projection
        for (int i = shifted.Count - 1; i >= 0; i--)
        {
            Camera c = shifted[i];
            if (c == null) { shifted.RemoveAt(i); continue; }
            if (c != open || blend <= 0.0005f) { c.ResetProjectionMatrix(); shifted.RemoveAt(i); }
        }

        if (open == null || blend <= 0.0005f) return;

        float k = Mathf.SmoothStep(0f, 1f, blend);
        float scale = Mathf.Lerp(1f, pictureScale, k);
        open.ResetProjectionMatrix();
        Matrix4x4 m = open.projectionMatrix;
        m[0, 0] *= scale;
        m[1, 1] *= scale;
        // x_ndc = m00 * x / -z - m02, so a positive m02 moves the picture left; 2 NDC units span the screen width
        m[0, 2] += 2f * shiftLeft * k;
        open.projectionMatrix = m;
        if (!shifted.Contains(open)) shifted.Add(open);
    }

    private void ResetAll()
    {
        for (int i = 0; i < shifted.Count; i++) if (shifted[i] != null) shifted[i].ResetProjectionMatrix();
        shifted.Clear();
    }
}
