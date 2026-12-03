using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pause-aware time for story timers. Story scripts that ran on real time (Time.unscaledDeltaTime,
// WaitForSecondsRealtime, Time.unscaledTime) read this clock instead, so a pause freezes voice,
// subtitles and staging together. Pausing also sets Time.timeScale to 0 (scaled timers) and
// AudioListener.pause (all sources except those with ignoreListenerPause, e.g. menu sounds).
public static class HearthGameClock
{
    private static readonly HashSet<UnityEngine.Object> PauseOwners = new HashSet<UnityEngine.Object>();
    private static readonly List<UnityEngine.Object> DeadOwners = new List<UnityEngine.Object>();
    private static float pausedSeconds;
    private static float pauseStartedAt = -1f;
    private static float timeScaleBeforePause = 1f;
    private static int lastChangeFrame = -1;

    // Raised after the pause state flips (true = paused).
    public static event Action<bool> PauseChanged;

    public static bool IsPaused
    {
        get
        {
            PurgeDestroyedOwners();
            return PauseOwners.Count > 0;
        }
    }

    // True while paused and on the frame the pause opened or closed, so the key that toggled
    // the pause is not handled a second time by gameplay input.
    public static bool BlocksGameplayInput
    {
        get { return IsPaused || Time.frameCount == lastChangeFrame; }
    }

    // Real seconds since the last frame, 0 while paused.
    public static float UnscaledDeltaTime
    {
        get { return IsPaused ? 0f : Time.unscaledDeltaTime; }
    }

    // Real time since start-up minus every paused span; stands still while paused.
    public static float UnscaledTime
    {
        get
        {
            float now = pauseStartedAt >= 0f ? pauseStartedAt : Time.unscaledTime;
            return now - pausedSeconds;
        }
    }

    public static bool IsPausedBy(UnityEngine.Object owner)
    {
        return owner != null && PauseOwners.Contains(owner);
    }

    // Input check for a menu that pauses the game itself: its own pause does not block it.
    public static bool BlocksInputFor(UnityEngine.Object owner)
    {
        if (!BlocksGameplayInput)
        {
            return false;
        }

        return !(owner != null && PauseOwners.Count == 1 && PauseOwners.Contains(owner));
    }

    public static void SetPaused(UnityEngine.Object owner, bool paused)
    {
        if (owner == null)
        {
            return;
        }

        bool wasPaused = IsPaused;
        if (paused)
        {
            PauseOwners.Add(owner);
        }
        else
        {
            PauseOwners.Remove(owner);
        }

        ApplyState(wasPaused);
    }

    // Pause-aware replacement for new WaitForSecondsRealtime(seconds).
    public static CustomYieldInstruction WaitRealtime(float seconds)
    {
        return new WaitForGameRealtime(seconds);
    }

    // Clears every pause request (scene reload, quitting).
    public static void ReleaseAll()
    {
        bool wasPaused = PauseOwners.Count > 0;
        PauseOwners.Clear();
        ApplyState(wasPaused);
    }

    private static void ApplyState(bool wasPaused)
    {
        bool paused = PauseOwners.Count > 0;
        if (paused == wasPaused)
        {
            return;
        }

        lastChangeFrame = Time.frameCount;
        if (paused)
        {
            pauseStartedAt = Time.unscaledTime;
            timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }
        else
        {
            if (pauseStartedAt >= 0f)
            {
                pausedSeconds += Mathf.Max(0f, Time.unscaledTime - pauseStartedAt);
            }

            pauseStartedAt = -1f;
            Time.timeScale = timeScaleBeforePause;
            AudioListener.pause = false;
        }

        Action<bool> handler = PauseChanged;
        if (handler != null)
        {
            handler(paused);
        }
    }

    private static void PurgeDestroyedOwners()
    {
        if (PauseOwners.Count == 0)
        {
            return;
        }

        DeadOwners.Clear();
        foreach (UnityEngine.Object owner in PauseOwners)
        {
            if (owner == null)
            {
                DeadOwners.Add(owner);
            }
        }

        if (DeadOwners.Count == 0)
        {
            return;
        }

        for (int i = 0; i < DeadOwners.Count; i++)
        {
            PauseOwners.Remove(DeadOwners[i]);
        }

        DeadOwners.Clear();
        ApplyState(true);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        PauseOwners.Clear();
        pausedSeconds = 0f;
        pauseStartedAt = -1f;
        timeScaleBeforePause = 1f;
        lastChangeFrame = -1;
        PauseChanged = null;
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
        Application.quitting -= ReleaseAll;
        Application.quitting += ReleaseAll;
    }

    private static void HandleSceneUnloaded(Scene scene)
    {
        ReleaseAll();
    }

    private sealed class WaitForGameRealtime : CustomYieldInstruction
    {
        private readonly float endTime;

        public WaitForGameRealtime(float seconds)
        {
            endTime = UnscaledTime + Mathf.Max(0f, seconds);
        }

        public override bool keepWaiting
        {
            get { return UnscaledTime < endTime; }
        }
    }
}
