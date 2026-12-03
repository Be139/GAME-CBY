using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Title screen shown on every fresh scene load, before the intro cinematic: START, SETTINGS,
// QUIT GAME over a live, slowly drifting picture from the intro's first shot (the intro camera
// renders into the Backdrop RawImage). HearthLobbyFlowController waits on Run() before it plays
// the intro; START fades to black and hands over, so the intro opens from the same black.
[DisallowMultipleComponent]
public sealed class HearthTitleScreenController : MonoBehaviour
{
    [Header("Behaviour")]
    [SerializeField] private bool showOnStart = true;
    [SerializeField, Min(0f)] private float fadeInSeconds = 1.4f;
    [SerializeField, Min(0f)] private float fadeOutSeconds = 0.9f;

    [Header("View")]
    [SerializeField] private HearthSystemMenuView view;
    [SerializeField] private CanvasGroup rootGroup;
    [Tooltip("Full-screen black above everything on this canvas; fades out on show and back in on START.")]
    [SerializeField] private CanvasGroup blackCover;
    [SerializeField] private RawImage backdrop;
    [SerializeField] private TMP_Text versionText;

    [Header("Backdrop Camera")]
    [SerializeField] private HearthIntroCinematic introCinematic;
    [Tooltip("Cameras that stop rendering while the title is up (the human view camera).")]
    [SerializeField] private Camera[] camerasToSuspend = new Camera[0];
    [Tooltip("The backdrop drifts between these two moments of the intro, in seconds from its start.")]
    [SerializeField, Min(0f)] private float poseFromSeconds = 1.5f;
    [SerializeField, Min(0f)] private float poseToSeconds = 5.5f;
    [SerializeField, Min(1f)] private float driftPeriodSeconds = 48f;

    [Header("Scene References")]
    [SerializeField] private HearthUiStateCoordinator uiCoordinator;

    private const string MainHint = "UP / DOWN  SELECT        SPACE  CONFIRM";
    private const string SettingsHint = "UP / DOWN  SELECT        LEFT / RIGHT  ADJUST        ESC  BACK";

    private RenderTexture renderTexture;
    private bool[] suspendedStates;
    private bool startRequested;
    private float shownAt;

    public bool IsShowing { get; private set; }
    public bool ShouldShow { get { return showOnStart && view != null && rootGroup != null; } }

    private void Awake()
    {
        if (rootGroup != null)
        {
            rootGroup.alpha = 0f;
            rootGroup.blocksRaycasts = false;
            rootGroup.interactable = false;
        }

        if (view != null)
        {
            view.InputEnabled = false;
        }
    }

    private void Update()
    {
        if (IsShowing)
        {
            Drift();
        }
    }

    private void OnDisable()
    {
        EndBackdrop();
        if (IsShowing && uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, false);
        }

        IsShowing = false;
    }

    // Shows the title and returns after START, with the screen black.
    public IEnumerator Run()
    {
        if (!ShouldShow || IsShowing)
        {
            yield break;
        }

        IsShowing = true;
        startRequested = false;
        shownAt = Time.unscaledTime;
        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (versionText != null)
        {
            versionText.text = "v" + Application.version;
        }

        BeginBackdrop();
        Drift();
        rootGroup.alpha = 1f;
        rootGroup.blocksRaycasts = true;
        rootGroup.interactable = true;
        SetBlack(1f);
        view.SetVisible(true, 0f);
        ShowMain(0);

        yield return FadeBlack(0f, fadeInSeconds);
        view.InputEnabled = true;
        while (!startRequested)
        {
            yield return null;
        }

        view.InputEnabled = false;
        yield return FadeBlack(1f, fadeOutSeconds);

        EndBackdrop();
        rootGroup.alpha = 0f;
        rootGroup.blocksRaycasts = false;
        rootGroup.interactable = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, false);
        }

        IsShowing = false;
    }

    // START (also used by the Play-mode route driver).
    public void StartGame()
    {
        if (IsShowing)
        {
            startRequested = true;
        }
    }

    private void ShowMain(int selected)
    {
        view.ShowPage(
            null,
            null,
            new List<HearthMenuOption>
            {
                new HearthMenuOption("START", StartGame),
                new HearthMenuOption("SETTINGS", ShowSettings),
                new HearthMenuOption("QUIT GAME", HearthSystemActions.QuitGame)
            },
            selected,
            null,
            MainHint);
    }

    private void ShowSettings()
    {
        view.ShowPage(
            "SETTINGS",
            null,
            HearthSystemSettings.BuildOptions(() => ShowMain(1)),
            0,
            () => ShowMain(1),
            SettingsHint);
    }

    private void Drift()
    {
        if (introCinematic == null || renderTexture == null)
        {
            return;
        }

        float phase = (Time.unscaledTime - shownAt) / driftPeriodSeconds * Mathf.PI * 2f;
        float k = 0.5f - 0.5f * Mathf.Cos(phase);
        introCinematic.PoseAtTime(Mathf.Lerp(poseFromSeconds, poseToSeconds, k));
    }

    private void BeginBackdrop()
    {
        Camera camera = introCinematic != null ? introCinematic.IntroCamera : null;
        if (camera == null || backdrop == null)
        {
            return;
        }

        int width = Mathf.Max(16, Screen.width);
        int height = Mathf.Max(16, Screen.height);
        renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        renderTexture.name = "HearthTitleBackdrop";
        camera.targetTexture = renderTexture;
        camera.enabled = true;
        backdrop.texture = renderTexture;

        suspendedStates = new bool[camerasToSuspend != null ? camerasToSuspend.Length : 0];
        for (int i = 0; i < suspendedStates.Length; i++)
        {
            if (camerasToSuspend[i] == null)
            {
                continue;
            }

            suspendedStates[i] = camerasToSuspend[i].enabled;
            camerasToSuspend[i].enabled = false;
        }
    }

    private void EndBackdrop()
    {
        if (suspendedStates != null)
        {
            for (int i = 0; i < suspendedStates.Length; i++)
            {
                if (camerasToSuspend[i] != null)
                {
                    camerasToSuspend[i].enabled = suspendedStates[i];
                }
            }

            suspendedStates = null;
        }

        if (renderTexture == null)
        {
            return;
        }

        Camera camera = introCinematic != null ? introCinematic.IntroCamera : null;
        if (camera != null && camera.targetTexture == renderTexture)
        {
            camera.enabled = false;
            camera.targetTexture = null;
        }

        if (backdrop != null)
        {
            backdrop.texture = null;
        }

        renderTexture.Release();
        Destroy(renderTexture);
        renderTexture = null;
    }

    private IEnumerator FadeBlack(float target, float seconds)
    {
        if (blackCover == null)
        {
            yield break;
        }

        float start = blackCover.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            SetBlack(Mathf.Lerp(start, target, t / seconds));
            yield return null;
        }

        SetBlack(target);
    }

    private void SetBlack(float alpha)
    {
        if (blackCover != null)
        {
            blackCover.alpha = Mathf.Clamp01(alpha);
            blackCover.blocksRaycasts = false;
        }
    }
}
