using System;
using UnityEngine;

// Footsteps that follow a humanoid story actor's animation: one step cue each time a foot comes down,
// so the sound keeps pace with the stride at any walk speed, including steps inside other clips
// (opening a door and walking through it). A looped step recording keeps its own pace instead.
// Put it on the actor's move root (the floor level); the story controller enables it while the actor
// is on the move and disables it afterwards. Each foot is judged against its own last stance: it counts
// as lifted once the ankle rises Lift Height above where it last stood, and as planted when it has come
// most of the way down again and stops falling. No fixed floor height is assumed, so a low pose while
// standing up or a crossfade does not hide later steps.
[DisallowMultipleComponent]
public sealed class HearthActorFootsteps : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Humanoid Animator of the visible model. Found in the children when empty.")]
    [SerializeField] private Animator animator;
    [SerializeField] private HearthSfxCuePlayer cuePlayer;
    [Tooltip("One-shot cue played per step (a cue with several single-step clips picks one at random).")]
    [SerializeField] private string stepCueId = "Wife.Step";

    [Header("Detection (metres, seconds)")]
    [SerializeField, Min(0.01f)] private float liftHeight = 0.05f;
    [Tooltip("Share of Lift Height the foot must come back down from its highest point before a stop counts as a plant.")]
    [SerializeField, Range(0.3f, 1f)] private float descentShare = 0.7f;
    [Tooltip("Per-frame drop (metres) below which the foot counts as no longer falling.")]
    [SerializeField, Min(0f)] private float stopTolerance = 0.0015f;
    [Tooltip("Shortest time between two steps, against double triggers when both feet settle together.")]
    [SerializeField, Min(0f)] private float minimumStepInterval = 0.2f;

    private struct FootState
    {
        public bool primed;
        public bool lifted;
        public float stance;
        public float peak;
        public float previous;
    }

    private Transform leftFoot;
    private Transform rightFoot;
    private FootState left;
    private FootState right;
    private float lastStepTime;

    public int StepCount { get; private set; }
    public float LastStepTime { get { return lastStepTime; } }
    public event Action<bool> Stepped;

    private void OnEnable()
    {
        ResolveFeet();
        left = new FootState();
        right = new FootState();
        lastStepTime = -10f;
    }

    public void Configure(Animator actorAnimator, HearthSfxCuePlayer player, string cueId)
    {
        animator = actorAnimator;
        cuePlayer = player;
        stepCueId = cueId;
        ResolveFeet();
    }

    private void ResolveFeet()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        leftFoot = null;
        rightFoot = null;
        if (animator != null && animator.isHuman)
        {
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
    }

    private void LateUpdate()
    {
        if (leftFoot == null || rightFoot == null)
        {
            return;
        }

        float floor = transform.position.y;
        Track(ref left, leftFoot.position.y - floor, true);
        Track(ref right, rightFoot.position.y - floor, false);
    }

    private void Track(ref FootState foot, float height, bool isLeft)
    {
        if (!foot.primed)
        {
            foot.primed = true;
            foot.stance = height;
            foot.peak = height;
            foot.previous = height;
            return;
        }

        if (!foot.lifted)
        {
            // Standing on it: follow the lowest point of this stance, then wait for the lift.
            if (height < foot.stance)
            {
                foot.stance = height;
            }

            if (height > foot.stance + liftHeight)
            {
                foot.lifted = true;
                foot.peak = height;
            }
        }
        else
        {
            if (height > foot.peak)
            {
                foot.peak = height;
            }

            bool cameDown = height < foot.peak - liftHeight * descentShare;
            bool stoppedFalling = height - foot.previous > -stopTolerance;
            if (cameDown && stoppedFalling)
            {
                foot.lifted = false;
                foot.stance = height;
                Step(isLeft);
            }
        }

        foot.previous = height;
    }

    private void Step(bool isLeft)
    {
        float now = Time.unscaledTime;
        if (now - lastStepTime < minimumStepInterval)
        {
            return;
        }

        lastStepTime = now;
        StepCount++;
        HearthStoryCueService.Play(cuePlayer, stepCueId);
        if (Stepped != null)
        {
            Stepped(isLeft);
        }
    }
}
