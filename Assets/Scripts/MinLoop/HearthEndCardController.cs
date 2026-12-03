using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// End screen. After the 17F04 epilogue the screen stays black and this card fades in with the title,
/// a thank-you line and a two-item menu: RETURN TO TITLE (reloads the scene, which opens on the title
/// screen) and QUIT GAME. The menu is the shared HearthSystemMenuView (keys, hover and click), styled
/// with the game's UI font like the title and pause menus.
/// Hearth17F04FinaleController calls Show(); with no card assigned the finale keeps its old return to the corridor.
/// The card registers itself with HearthUiStateCoordinator as an external modal and turns off the human HUD keys,
/// so Tab / Esc cannot open menus underneath it; the pause menu stays closed while it is visible.
/// </summary>
[DisallowMultipleComponent]
public sealed class HearthEndCardController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Canvas group on the card root. Starts hidden (alpha 0).")]
    [SerializeField] private CanvasGroup cardGroup;
    [Tooltip("Menu with RETURN TO TITLE and QUIT GAME.")]
    [SerializeField] private HearthSystemMenuView menu;
    [Tooltip("Optional; found automatically.")]
    [SerializeField] private HearthUiStateCoordinator uiCoordinator;
    [Tooltip("Optional; found automatically. Its keys are turned off while the card is up.")]
    [SerializeField] private HearthFirstPersonHudInput humanHudInput;

    [Header("Timing (real time)")]
    [SerializeField, Min(0f)] private float fadeInSeconds = 1.5f;
    [Tooltip("The menu ignores input for this long after the card starts to appear, so a held key from the epilogue cannot skip it.")]
    [SerializeField, Min(0f)] private float inputDelaySeconds = 1.5f;

    [Header("Events")]
    [SerializeField] private UnityEvent onShown = new UnityEvent();
    [Tooltip("Invoked when RETURN TO TITLE is chosen, before the scene reloads.")]
    [SerializeField] private UnityEvent onPlayAgain = new UnityEvent();
    [SerializeField] private UnityEvent onQuit = new UnityEvent();

    private const string MenuHint = "UP / DOWN  SELECT        SPACE  CONFIRM";

    private bool isVisible;
    private bool isLeaving;
    private Coroutine fadeRoutine;

    public bool IsVisible
    {
        get { return isVisible; }
    }

    public UnityEvent OnShown
    {
        get { return onShown; }
    }

    private void Awake()
    {
        ResolveReferences();
        ApplyHidden();
    }

    private void OnDisable()
    {
        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, false);
        }
    }

    public void Show()
    {
        if (isVisible)
        {
            return;
        }

        ResolveReferences();
        isVisible = true;
        isLeaving = false;

        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, true);
        }

        if (humanHudInput != null)
        {
            humanHudInput.SetKeyboardInputEnabled(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (menu != null)
        {
            menu.InputEnabled = false;
            menu.ShowPage(
                null,
                null,
                new List<HearthMenuOption>
                {
                    new HearthMenuOption("RETURN TO TITLE", PlayAgain),
                    new HearthMenuOption("QUIT GAME", Quit)
                },
                0,
                null,
                MenuHint);
        }

        if (cardGroup != null)
        {
            cardGroup.gameObject.SetActive(true);
            cardGroup.interactable = true;
            cardGroup.blocksRaycasts = true;
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
            }

            fadeRoutine = StartCoroutine(FadeIn());
        }

        onShown.Invoke();
    }

    // RETURN TO TITLE (kept under its old name for existing callers and the route driver).
    public void PlayAgain()
    {
        if (!isVisible || isLeaving)
        {
            return;
        }

        isLeaving = true;
        onPlayAgain.Invoke();
        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, false);
        }

        HearthSystemActions.ReturnToTitle();
    }

    public void Quit()
    {
        if (!isVisible || isLeaving)
        {
            return;
        }

        isLeaving = true;
        onQuit.Invoke();
        HearthSystemActions.QuitGame();
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        while (elapsed < Mathf.Max(fadeInSeconds, inputDelaySeconds))
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeInSeconds));
            cardGroup.alpha = t * t * (3f - 2f * t);
            yield return null;
        }

        cardGroup.alpha = 1f;
        if (menu != null && !isLeaving)
        {
            menu.InputEnabled = true;
        }

        fadeRoutine = null;
    }

    private void ApplyHidden()
    {
        isVisible = false;
        if (menu != null)
        {
            menu.InputEnabled = false;
        }

        if (cardGroup != null)
        {
            cardGroup.alpha = 0f;
            cardGroup.interactable = false;
            cardGroup.blocksRaycasts = false;
        }
    }

    private void ResolveReferences()
    {
        if (cardGroup == null)
        {
            cardGroup = GetComponent<CanvasGroup>();
        }

        if (menu == null)
        {
            menu = GetComponentInChildren<HearthSystemMenuView>(true);
        }

        if (uiCoordinator == null)
        {
            uiCoordinator = FindObjectOfType<HearthUiStateCoordinator>();
        }

        if (humanHudInput == null)
        {
            humanHudInput = FindObjectOfType<HearthFirstPersonHudInput>();
        }
    }
}
