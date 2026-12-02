using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// End of the demo. After the 17F04 epilogue the screen stays black and this card fades in with the title,
/// a thank-you line and two keys: play again (reloads the scene from the opening) or quit.
/// Hearth17F04FinaleController calls Show(); with no card assigned the finale keeps its old return to the corridor.
/// The card registers itself with HearthUiStateCoordinator as an external modal and turns off the human HUD keys,
/// so Tab / Esc cannot open menus underneath it.
/// </summary>
[DisallowMultipleComponent]
public sealed class HearthEndCardController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Canvas group on the card root. Starts hidden (alpha 0).")]
    [SerializeField] private CanvasGroup cardGroup;
    [Tooltip("Optional; found automatically.")]
    [SerializeField] private HearthUiStateCoordinator uiCoordinator;
    [Tooltip("Optional; found automatically. Its keys are turned off while the card is up.")]
    [SerializeField] private HearthFirstPersonHudInput humanHudInput;

    [Header("Keys")]
    [SerializeField] private KeyCode playAgainKey = KeyCode.Space;
    [SerializeField] private KeyCode playAgainAlternateKey = KeyCode.Return;
    [SerializeField] private KeyCode quitKey = KeyCode.Escape;

    [Header("Timing (real time)")]
    [SerializeField, Min(0f)] private float fadeInSeconds = 1.5f;
    [Tooltip("Keys are ignored for this long after the card starts to appear, so a held key from the epilogue cannot skip it.")]
    [SerializeField, Min(0f)] private float inputDelaySeconds = 1.5f;

    [Header("Events")]
    [SerializeField] private UnityEvent onShown = new UnityEvent();
    [SerializeField] private UnityEvent onPlayAgain = new UnityEvent();
    [SerializeField] private UnityEvent onQuit = new UnityEvent();

    private bool isVisible;
    private bool isLeaving;
    private float shownAtRealtime;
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
        shownAtRealtime = Time.unscaledTime;

        if (uiCoordinator != null)
        {
            uiCoordinator.SetExternalModalRequest(this, true);
        }

        if (humanHudInput != null)
        {
            humanHudInput.SetKeyboardInputEnabled(false);
        }

        if (cardGroup != null)
        {
            cardGroup.gameObject.SetActive(true);
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
            }

            fadeRoutine = StartCoroutine(FadeIn());
        }

        onShown.Invoke();
    }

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

        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0)
        {
            SceneManager.LoadScene(scene.buildIndex);
        }
        else
        {
            SceneManager.LoadScene(scene.name);
        }
    }

    public void Quit()
    {
        if (!isVisible || isLeaving)
        {
            return;
        }

        isLeaving = true;
        onQuit.Invoke();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Update()
    {
        if (!isVisible || isLeaving || Time.unscaledTime - shownAtRealtime < inputDelaySeconds)
        {
            return;
        }

        if (Input.GetKeyDown(playAgainKey) || Input.GetKeyDown(playAgainAlternateKey))
        {
            PlayAgain();
        }
        else if (Input.GetKeyDown(quitKey))
        {
            Quit();
        }
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        while (elapsed < fadeInSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeInSeconds));
            cardGroup.alpha = t * t * (3f - 2f * t);
            yield return null;
        }

        cardGroup.alpha = 1f;
        fadeRoutine = null;
    }

    private void ApplyHidden()
    {
        isVisible = false;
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
