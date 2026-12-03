using UnityEngine;
using UnityEngine.SceneManagement;

// Leaving the session from the pause menu, the title screen or the end screen.
public static class HearthSystemActions
{
    // Reloads the game scene; a fresh load always opens on the title screen.
    public static void ReturnToTitle()
    {
        HearthGameClock.ReleaseAll();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void QuitGame()
    {
        HearthGameClock.ReleaseAll();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
