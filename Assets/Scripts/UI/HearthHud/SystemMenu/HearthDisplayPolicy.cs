using UnityEngine;

// Keeps the player's picture 16:9 (the game's cameras, terminal close-ups and HUD are authored for 1920x1080;
// at other shapes the HUD frame line crosses the screen and the terminal close-ups lose their sides).
// Full screen renders the largest 16:9 size that fits the display; Unity letterboxes the rest.
// Windowed is a fixed-size 16:9 window (1600x900 by default, 84% of the display from the settings toggle; the
// window is not resizable, see Player Settings). If anything else leaves another shape (a size restored from an
// earlier run, the Alt+Enter switch), the watcher fits it back to 16:9 once the size has settled.
// A size passed on the command line (-screen-width / -screen-height) is kept as given (the smoke tests use this);
// the screen canvases use Expand scaling, so even then overlay UI is never cut off.
// Only acts in built players, never in the editor.
public static class HearthDisplayPolicy
{
    private const float TargetAspect = 16f / 9f;
    private const float AspectTolerance = 0.01f;
    private const float SettleSeconds = 0.5f;

    public static bool IsFullscreen
    {
        get { return Screen.fullScreenMode != FullScreenMode.Windowed; }
    }

    public static void SetFullscreen(bool fullscreen)
    {
        if (Application.isEditor)
        {
            return;
        }

        Vector2Int display = DisplaySize();
        if (fullscreen)
        {
            Vector2Int size = Fit(display.x, display.y);
            Screen.SetResolution(size.x, size.y, FullScreenMode.FullScreenWindow);
        }
        else
        {
            // a window that leaves room for the task bar and title bar
            Vector2Int size = Fit(Mathf.RoundToInt(display.x * 0.84f), Mathf.RoundToInt(display.y * 0.84f));
            Screen.SetResolution(size.x, size.y, FullScreenMode.Windowed);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyOnLaunch()
    {
        // A size given on the command line (-screen-width / -screen-height) is the player's own choice: keep it.
        if (Application.isEditor || HasCommandLineSize())
        {
            return;
        }

        Vector2Int size = TargetSize(Screen.width, Screen.height, Screen.fullScreenMode);
        if (Screen.width != size.x || Screen.height != size.y)
        {
            Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
        }

        GameObject host = new GameObject("HearthDisplayPolicy");
        host.hideFlags = HideFlags.HideAndDontSave;
        Object.DontDestroyOnLoad(host);
        host.AddComponent<Watcher>();
    }

    // The size the picture should have in this mode: full screen uses the largest 16:9 size inside the display,
    // a 16:9 window keeps its size, any other window shrinks to the largest 16:9 size inside it.
    private static Vector2Int TargetSize(int width, int height, FullScreenMode mode)
    {
        if (mode == FullScreenMode.Windowed)
        {
            bool isWide = height > 0 && Mathf.Abs((float)width / height - TargetAspect) <= AspectTolerance;
            return isWide ? new Vector2Int(width, height) : Fit(width, height);
        }

        Vector2Int display = DisplaySize();
        return Fit(display.x, display.y);
    }

    // Re-applies the 16:9 size after the mode or size changed by other means. Asks once per change and never
    // repeats a request the system did not honour.
    private sealed class Watcher : MonoBehaviour
    {
        private int seenWidth;
        private int seenHeight;
        private FullScreenMode seenMode;
        private float seenSince;
        private Vector2Int lastRequest;

        private void Update()
        {
            int width = Screen.width;
            int height = Screen.height;
            FullScreenMode mode = Screen.fullScreenMode;
            if (width <= 0 || height <= 0)
            {
                return;
            }

            if (width != seenWidth || height != seenHeight || mode != seenMode)
            {
                if (mode != seenMode)
                {
                    lastRequest = Vector2Int.zero;
                }

                seenWidth = width;
                seenHeight = height;
                seenMode = mode;
                seenSince = Time.unscaledTime;
                return;
            }

            if (Time.unscaledTime - seenSince < SettleSeconds)
            {
                return;
            }

            Vector2Int target = TargetSize(width, height, mode);
            if ((target.x == width && target.y == height) || target == lastRequest)
            {
                return;
            }

            lastRequest = target;
            Debug.Log("[HearthDisplayPolicy] " + width + "x" + height + " " + mode + " -> " + target.x + "x" + target.y);
            Screen.SetResolution(target.x, target.y, mode);
        }
    }

    // Largest 16:9 size inside width x height (even numbers).
    public static Vector2Int Fit(int width, int height)
    {
        width = Mathf.Max(320, width);
        height = Mathf.Max(180, height);
        int fitWidth = width;
        int fitHeight = Mathf.RoundToInt(width / TargetAspect);
        if (fitHeight > height)
        {
            fitHeight = height;
            fitWidth = Mathf.RoundToInt(height * TargetAspect);
        }

        return new Vector2Int(fitWidth & ~1, fitHeight & ~1);
    }

    private static bool HasCommandLineSize()
    {
        foreach (string argument in System.Environment.GetCommandLineArgs())
        {
            if (string.Equals(argument, "-screen-width", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(argument, "-screen-height", System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static Vector2Int DisplaySize()
    {
        // the display the game window is on; falls back to the primary display
        DisplayInfo current = Screen.mainWindowDisplayInfo;
        if (current.width > 0 && current.height > 0)
        {
            return new Vector2Int(current.width, current.height);
        }

        Display main = Display.main;
        int width = main != null && main.systemWidth > 0 ? main.systemWidth : Screen.currentResolution.width;
        int height = main != null && main.systemHeight > 0 ? main.systemHeight : Screen.currentResolution.height;
        return new Vector2Int(width, height);
    }
}
