using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class HearthActorAnimatorDriver : MonoBehaviour
{
    [Serializable]
    public class StateSlot
    {
        public string stateId;
        public string stateName;
        public AnimationClip clip;
        public bool loop = true;
        public bool applyRootMotion;
        public bool stabilizeAnimatorTransform;
        public float fadeSeconds = 0.18f;
        public float playbackSpeed = 1f;
    }

    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("States")]
    [SerializeField] private StateSlot[] states = Array.Empty<StateSlot>();

    [Header("Transitions")]
    [Tooltip("Minimum cross-fade used when changing between two actor states. Individual states can request a longer fade.")]
    [SerializeField, Min(0f)] private float minimumTransitionSeconds = 0.32f;

    [Header("Startup")]
    [SerializeField] private bool playOnEnable;
    [SerializeField] private string playOnEnableStateId;

    private int activeStateHash;
    private string activeStateId;
    private bool currentStabilizeAnimatorTransform;
    private bool hasAnimatorTransformBaseline;
    private Vector3 animatorBaselineLocalPosition;
    private Quaternion animatorBaselineLocalRotation;
    private Vector3 animatorBaselineLocalScale;

    public Animator Animator
    {
        get
        {
            ResolveAnimator();
            return animator;
        }
    }

    public string ActiveStateId
    {
        get { return activeStateId; }
    }

    private void OnEnable()
    {
        ResolveAnimator();
        CaptureAnimatorTransformBaseline();
        if (playOnEnable && !string.IsNullOrEmpty(playOnEnableStateId))
        {
            Play(playOnEnableStateId);
        }
    }

    private void LateUpdate()
    {
        if (currentStabilizeAnimatorTransform)
        {
            RestoreAnimatorTransformNow();
        }
    }

    private void OnDisable()
    {
        if (animator != null)
        {
            animator.speed = 1f;
        }

        RestoreAnimatorTransformNow();
    }

    public float Play(string stateId)
    {
        StateSlot slot = FindState(stateId);
        if (slot == null)
        {
            return 0f;
        }

        return PlayInternal(slot);
    }

    public float PlayLoop(string stateId)
    {
        StateSlot slot = FindState(stateId);
        if (slot == null)
        {
            return 0f;
        }

        slot.loop = true;
        return PlayInternal(slot);
    }

    public float PlayOnce(string stateId)
    {
        StateSlot slot = FindState(stateId);
        if (slot == null)
        {
            return 0f;
        }

        slot.loop = false;
        return PlayInternal(slot);
    }

    public float HoldStateAtStart(string stateId)
    {
        StateSlot slot = FindState(stateId);
        ResolveAnimator();
        if (slot == null || animator == null || string.IsNullOrEmpty(slot.stateName))
        {
            return 0f;
        }

        string statePath = ResolveStatePath(slot.stateName);
        if (string.IsNullOrEmpty(statePath))
        {
            Debug.LogWarning("[HearthActorAnimatorDriver] Animator state was not found: " + slot.stateName, this);
            return 0f;
        }

        animator.enabled = true;
        animator.applyRootMotion = slot.applyRootMotion;
        animator.speed = 1f;
        currentStabilizeAnimatorTransform = StabilizesTransform(slot);
        RestoreRootMotionChildBaseline();
        RestoreAnimatorTransformNow();
        activeStateHash = Animator.StringToHash(statePath);
        activeStateId = slot.stateId;
        animator.Play(activeStateHash, 0, 0f);
        animator.Update(0f);
        RestoreRootMotionChildBaseline();
        RestoreAnimatorTransformNow();
        animator.speed = 0f;
        return GetStateLength(stateId);
    }

    public void ResumePlayback()
    {
        ResolveAnimator();
        if (animator != null)
        {
            StateSlot slot = FindState(activeStateId);
            animator.speed = slot != null ? Mathf.Max(0.01f, slot.playbackSpeed) : 1f;
        }
    }

    // Scales the active state's authored playback speed (1 = as authored) without restarting it.
    // HearthActorWalker uses it so the walk cycle slows down with the body when an actor starts or
    // stops. A held pose (speed 0) stays held; the next Play / PlayLoop / PlayOnce resets the scale.
    public void SetPlaybackScale(float scale)
    {
        ResolveAnimator();
        if (animator == null || animator.speed <= 0f)
        {
            return;
        }

        StateSlot slot = FindState(activeStateId);
        float authoredSpeed = slot != null ? Mathf.Max(0.01f, slot.playbackSpeed) : 1f;
        animator.speed = authoredSpeed * Mathf.Max(0.01f, scale);
    }

    public IEnumerator WaitForStateCompletion(string stateId, bool useUnscaledTime = false)
    {
        float duration = GetStateLength(stateId);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += useUnscaledTime ? HearthGameClock.UnscaledDeltaTime : Time.deltaTime;
            yield return null;
        }
    }

    public void StopAndHold()
    {
        ResolveAnimator();
        if (animator == null)
        {
            return;
        }

        animator.speed = 0f;
        RestoreAnimatorTransformNow();
    }

    public void StopPlayback()
    {
        ResolveAnimator();
        if (animator == null)
        {
            return;
        }

        animator.speed = 0f;
        RestoreAnimatorTransformNow();
    }

    public void SetRootMotion(bool value)
    {
        ResolveAnimator();
        if (animator != null)
        {
            animator.applyRootMotion = value;
        }
    }

    public void SetMinimumTransitionSeconds(float seconds)
    {
        minimumTransitionSeconds = Mathf.Max(0f, seconds);
    }

    public void SetAllStateStabilization(bool value)
    {
        if (states == null)
        {
            return;
        }

        for (int i = 0; i < states.Length; i++)
        {
            if (states[i] != null)
            {
                states[i].stabilizeAnimatorTransform = value;
            }
        }
    }

    public void CaptureAnimatorTransformBaseline()
    {
        ResolveAnimator();
        hasAnimatorTransformBaseline = false;
        if (animator == null || animator.transform == transform)
        {
            return;
        }

        Transform animatorTransform = animator.transform;
        animatorBaselineLocalPosition = animatorTransform.localPosition;
        animatorBaselineLocalRotation = animatorTransform.localRotation;
        animatorBaselineLocalScale = animatorTransform.localScale;
        hasAnimatorTransformBaseline = true;
    }

    public void RestoreAnimatorTransformNow()
    {
        ResolveAnimator();
        if (!hasAnimatorTransformBaseline || animator == null || animator.transform == transform)
        {
            return;
        }

        Transform animatorTransform = animator.transform;
        animatorTransform.localPosition = animatorBaselineLocalPosition;
        animatorTransform.localRotation = animatorBaselineLocalRotation;
        animatorTransform.localScale = animatorBaselineLocalScale;
    }

    public bool HasState(string stateId)
    {
        return FindState(stateId) != null;
    }

    public float GetStateLength(string stateId)
    {
        StateSlot slot = FindState(stateId);
        if (slot == null || slot.clip == null)
        {
            return 0f;
        }

        return slot.clip.length / Mathf.Max(0.01f, slot.playbackSpeed);
    }

    private float PlayInternal(StateSlot slot)
    {
        ResolveAnimator();
        if (animator == null || slot == null || string.IsNullOrEmpty(slot.stateName))
        {
            return 0f;
        }

        string statePath = ResolveStatePath(slot.stateName);
        if (string.IsNullOrEmpty(statePath))
        {
            Debug.LogWarning(
                "[HearthActorAnimatorDriver] Animator state was not found: " + slot.stateName,
                this);
            return 0f;
        }

        animator.enabled = true;
        animator.speed = Mathf.Max(0.01f, slot.playbackSpeed);
        animator.applyRootMotion = slot.applyRootMotion;
        RestoreAnimatorTransformNow();
        currentStabilizeAnimatorTransform = StabilizesTransform(slot);
        RestoreRootMotionChildBaseline();

        int stateHash = Animator.StringToHash(statePath);
        float fade = activeStateHash != 0
            ? Mathf.Max(Mathf.Max(0f, slot.fadeSeconds), minimumTransitionSeconds)
            : 0f;
        if (fade > 0f && activeStateHash != 0)
        {
            animator.CrossFadeInFixedTime(stateHash, fade, 0, 0f);
        }
        else
        {
            animator.Play(stateHash, 0, 0f);
        }

        animator.Update(0f);
        RestoreRootMotionChildBaseline();
        RestoreAnimatorTransformNow();
        activeStateHash = stateHash;
        activeStateId = slot.stateId;
        return slot.clip != null ? slot.clip.length / Mathf.Max(0.01f, slot.playbackSpeed) : 0f;
    }

    // A state that moves the actor through root motion is never pinned: pinning the Animator transform
    // every LateUpdate would cancel the motion before HearthActorRootMotionRelay hands it to the actor root.
    private static bool StabilizesTransform(StateSlot slot)
    {
        return slot.stabilizeAnimatorTransform && !slot.applyRootMotion;
    }

    private string ResolveStatePath(string stateName)
    {
        if (animator == null || string.IsNullOrEmpty(stateName))
        {
            return null;
        }

        string fullPath = "Base Layer." + stateName;
        if (animator.HasState(0, Animator.StringToHash(fullPath)))
        {
            return fullPath;
        }

        if (animator.HasState(0, Animator.StringToHash(stateName)))
        {
            return stateName;
        }

        return null;
    }

    private void RestoreRootMotionChildBaseline()
    {
        if (animator == null)
        {
            return;
        }

        HearthActorRootMotionRelay relay = animator.GetComponent<HearthActorRootMotionRelay>();
        if (relay != null)
        {
            relay.RestoreAnimatorChildBaseline();
        }
    }

    private StateSlot FindState(string stateId)
    {
        if (string.IsNullOrEmpty(stateId) || states == null)
        {
            return null;
        }

        for (int i = 0; i < states.Length; i++)
        {
            StateSlot slot = states[i];
            if (slot != null && string.Equals(slot.stateId, stateId, StringComparison.OrdinalIgnoreCase))
            {
                return slot;
            }
        }

        return null;
    }

    private void ResolveAnimator()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
            if (animator != null && !hasAnimatorTransformBaseline)
            {
                CaptureAnimatorTransformBaseline();
            }
        }
    }
}
