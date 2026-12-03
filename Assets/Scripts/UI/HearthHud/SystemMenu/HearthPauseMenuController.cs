using System.Collections.Generic;
using UnityEngine;

// Esc / P pause menu: RESUME, SETTINGS, RETURN TO TITLE, QUIT GAME. Opening it pauses the game
// through HearthGameClock (story timers, Time.timeScale and the audio listener), registers an
// external modal with HearthUiStateCoordinator, locks player controls and frees the cursor.
// Esc only pauses where it has no other meaning (an open HUD page, a terminal that closes on
// Esc, the 17F03 recall view, the running shutdown challenge); P pauses anywhere pausable.
// Runs before other scripts so the key that opens the menu is not handled twice.
[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public sealed class HearthPauseMenuController : MonoBehaviour
{
    [Header("View")]
    [SerializeField] private HearthSystemMenuView view;
    [SerializeField, Min(0f)] private float fadeSeconds = 0.15f;

    [Header("Scene References")]
    [SerializeField] private HearthUiStateCoordinator uiCoordinator;
    [SerializeField] private HearthPlayerControlLock playerControlLock;
    [SerializeField] private HearthFirstPersonHudController humanHud;
    [SerializeField] private Hearth17F03InspectionPanel inspectionPanel;
    [SerializeField] private HearthVirusPopupShutdownChallenge shutdownChallenge;
    [SerializeField] private HearthTitleScreenController titleScreen;
    [SerializeField] private HearthEndCardController endCard;

    [Header("Input")]
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;
    [SerializeField] private KeyCode alternatePauseKey = KeyCode.P;
    [Tooltip("Built players open the menu when the window loses focus.")]
    [SerializeField] private bool pauseOnFocusLoss = true;

    private const string MainHint = "UP / DOWN  SELECT        SPACE  CONFIRM        ESC  RESUME";
    private const string SettingsHint = "UP / DOWN  SELECT        LEFT / RIGHT  ADJUST        ESC  BACK";
    private const string ConfirmHint = "UP / DOWN  SELECT        SPACE  CONFIRM        ESC  BACK";

    private CursorLockMode savedLockState;
    private bool savedCursorVisible;
    private int openedFrame = -1;

    public bool IsOpen { get; private set; }

    private void Awake()
    {
        ResolveReferences();
        if (view != null)
        {
            view.InputEnabled = false;
            view.SetVisible(false, 0f);
        }
    }

    private void OnDisable()
    {
        if (IsOpen)
        {
            Close();
        }
    }

    private void Update()
    {
        if (IsOpen)
        {
            if (alternatePauseKey != KeyCode.None &&
                Input.GetKeyDown(alternatePauseKey) &&
                Time.frameCount > openedFrame)
            {
                Resume();
            }

            return;
        }

        bool escape = Input.GetKeyDown(pauseKey);
        bool alternate = alternatePauseKey != KeyCode.None && Input.GetKeyDown(alternatePauseKey);
        if ((escape || alternate) && CanPause(escape && !alternate))
        {
            Open();
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            PauseForFocusLoss();
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused)
        {
            PauseForFocusLoss();
        }
    }

    // Opens the menu if the game can be paused now. Returns false when it cannot.
    public bool TryOpen()
    {
        if (IsOpen || !CanPause(false))
        {
            return false;
        }

        Open();
        return true;
    }

    public void Resume()
    {
        if (IsOpen)
        {
            Close();
        }
    }

    public bool CanPause(bool viaEscape)
    {
        ResolveReferences();
        if (view == null || HearthGameClock.IsPaused)
        {
            return false;
        }

        if ((titleScreen != null && titleScreen.IsShowing) ||
            (endCard != null && endCard.IsVisible))
        {
            return false;
        }

        if (!viaEscape)
        {
            return true;
        }

        if (humanHud != null)
        {
            HearthFirstPersonHudPageId page = humanHud.CurrentPageId;
            if (page != HearthFirstPersonHudPageId.None &&
                page != HearthFirstPersonHudPageId.Slide01PersistentHud &&
                page != HearthFirstPersonHudPageId.Slide02TrustDelta)
            {
                return false;
            }
        }

        if (HearthTvTerminalController.AnyOpenTerminalUsesEscape)
        {
            return false;
        }

        if (inspectionPanel != null && inspectionPanel.UsesEscape)
        {
            return false;
        }

        return shutdownChallenge == null || !shutdownChallenge.UsesEscape;
    }

    private void PauseForFocusLoss()
    {
        if (pauseOnFocusLoss && !Application.isEditor && !IsOpen && CanPause(false))
        {
            Open();
        }
    }

    private void Open()
    {
        IsOpen = true;
        openedFrame = Time.frameCount;
        HearthGameClock.SetPaused(this, true);
        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, true);
        }

        if (playerControlLock != null)
        {
            playerControlLock.SetControlsLocked(this, true);
        }

        savedLockState = Cursor.lockState;
        savedCursorVisible = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowMain(0);
        view.InputEnabled = true;
        view.SetVisible(true, fadeSeconds);
    }

    private void Close()
    {
        IsOpen = false;
        if (view != null)
        {
            view.InputEnabled = false;
            view.SetVisible(false, fadeSeconds);
        }

        Cursor.lockState = savedLockState;
        Cursor.visible = savedCursorVisible;
        if (playerControlLock != null)
        {
            playerControlLock.SetControlsLocked(this, false);
        }

        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, false);
        }

        HearthGameClock.SetPaused(this, false);
    }

    private void ShowMain(int selected)
    {
        view.ShowPage(
            "PAUSED",
            null,
            new List<HearthMenuOption>
            {
                new HearthMenuOption("RESUME", Resume),
                new HearthMenuOption("SETTINGS", ShowSettings),
                new HearthMenuOption("RETURN TO TITLE", () => ShowConfirm(
                    "RETURN TO TITLE?",
                    "Progress since the start of this session will be lost.",
                    "RETURN TO TITLE",
                    HearthSystemActions.ReturnToTitle,
                    2)),
                new HearthMenuOption("QUIT GAME", () => ShowConfirm(
                    "QUIT GAME?",
                    "Progress since the start of this session will be lost.",
                    "QUIT GAME",
                    HearthSystemActions.QuitGame,
                    3))
            },
            selected,
            Resume,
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

    private void ShowConfirm(string heading, string detail, string action, System.Action confirm, int returnIndex)
    {
        view.ShowPage(
            heading,
            detail,
            new List<HearthMenuOption>
            {
                new HearthMenuOption("CANCEL", () => ShowMain(returnIndex)),
                new HearthMenuOption(action, confirm)
            },
            0,
            () => ShowMain(returnIndex),
            ConfirmHint);
    }

    private void ResolveReferences()
    {
        if (uiCoordinator == null)
        {
            uiCoordinator = FindObjectOfType<HearthUiStateCoordinator>(true);
        }

        if (playerControlLock == null)
        {
            playerControlLock = FindObjectOfType<HearthPlayerControlLock>(true);
        }

        if (humanHud == null)
        {
            humanHud = FindObjectOfType<HearthFirstPersonHudController>(true);
        }
    }
}
