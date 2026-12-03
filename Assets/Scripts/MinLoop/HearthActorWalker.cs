using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Shared walking for scripted story actors (17F02 Claire, 17F03 Ava). Put it on the transform that
// moves (the actor's move root); the replay controllers call WalkPath / WalkTo and keep choosing the
// animation states themselves. A route is a list of anchors walked as one continuous movement:
// - the actor speeds up from rest and slows into the last anchor (Acceleration / Deceleration);
// - each corner is rounded within Corner Radius (never more than half of either segment), so the
//   actor passes near, not exactly through, the inner anchors;
// - the actor faces the direction of travel and turns at most Turn Speed degrees per second;
// - over the last Settle Distance the facing blends into the final anchor's rotation, and any turn
//   that is left is finished on the spot. Inner anchors' rotations are not used.
// - with a Cadence Driver, the walk state's playback follows the current speed, so the feet slow
//   down with the body instead of sliding.
// Time comes from the caller (normally HearthGameClock), so walking stops while the game is paused.
[DisallowMultipleComponent]
public sealed class HearthActorWalker : MonoBehaviour
{
    private const int CornerSamples = 8;
    private const float MinimumCreepSpeed = 0.06f;

    [Header("Speed (m/s, m/s²)")]
    [Tooltip("Cruising speed. Match it to the walk cycle (state playback speed x the clip's stride speed).")]
    [SerializeField, Min(0.05f)] private float walkSpeed = 1.1f;
    [SerializeField, Min(0.05f)] private float acceleration = 1.6f;
    [SerializeField, Min(0.05f)] private float deceleration = 1.6f;

    [Header("Turning")]
    [Tooltip("Most the actor turns per second, in degrees.")]
    [SerializeField, Min(10f)] private float turnSpeed = 220f;
    [Tooltip("How far before and after each inner anchor the route starts to bend (metres).")]
    [SerializeField, Min(0f)] private float cornerRadius = 0.3f;
    [Tooltip("Over this last distance the facing blends from the travel direction into the final anchor's rotation.")]
    [SerializeField, Min(0f)] private float settleDistance = 0.5f;

    [Header("Walk Cycle (optional)")]
    [Tooltip("Animator driver that plays the walk state. Its playback follows the walking speed while that state is active.")]
    [SerializeField] private HearthActorAnimatorDriver cadenceDriver;
    [SerializeField] private string walkStateId = "Walk";
    [Tooltip("Lowest playback scale of the walk state while speeding up, slowing down or turning on the spot.")]
    [SerializeField, Range(0.1f, 1f)] private float minimumCadence = 0.4f;

    [Header("Time And Safety")]
    [Tooltip("Used when the caller passes no time source: HearthGameClock (pauses with the game) or scaled Time.deltaTime.")]
    [SerializeField] private bool useGameClock = true;
    [Tooltip("A walk that takes this many times longer than planned (plus two seconds) snaps to its end and logs a warning, so a story flow never hangs.")]
    [SerializeField, Min(1.5f)] private float timeoutFactor = 3f;

    private readonly List<Vector3> routeNodes = new List<Vector3>();
    private readonly List<Vector3> samples = new List<Vector3>();
    private readonly List<float> distances = new List<float>();

    public bool IsWalking { get; private set; }
    public float CurrentSpeed { get; private set; }
    public float WalkSpeed { get { return walkSpeed; } }

    private void OnDisable()
    {
        IsWalking = false;
        CurrentSpeed = 0f;
    }

    // Sets the main values from code (used by the scene tool and by runtime fallbacks).
    public void Configure(float speed, float turnDegreesPerSecond, HearthActorAnimatorDriver driver, string walkState)
    {
        walkSpeed = Mathf.Max(0.05f, speed);
        turnSpeed = Mathf.Max(10f, turnDegreesPerSecond);
        cadenceDriver = driver;
        walkStateId = walkState;
    }

    public IEnumerator WalkTo(Transform anchor, Func<float> deltaTime = null)
    {
        if (anchor == null)
        {
            yield break;
        }

        yield return WalkPath(new[] { anchor }, deltaTime);
    }

    // Walks through the non-null anchors in order and ends exactly on the last one.
    public IEnumerator WalkPath(IList<Transform> anchors, Func<float> deltaTime = null)
    {
        routeNodes.Clear();
        Transform last = null;
        if (anchors != null)
        {
            for (int i = 0; i < anchors.Count; i++)
            {
                if (anchors[i] != null)
                {
                    routeNodes.Add(anchors[i].position);
                    last = anchors[i];
                }
            }
        }

        if (last == null)
        {
            yield break;
        }

        Vector3 endPosition = last.position;
        Quaternion endRotation = last.rotation;
        float total = BuildRoute(transform.position, routeNodes);
        float planned = total / walkSpeed + walkSpeed / acceleration + walkSpeed / deceleration + 180f / turnSpeed;
        float limit = planned * timeoutFactor + 2f;
        float travelled = 0f;
        float speed = 0f;
        float elapsed = 0f;
        int segment = 0;
        IsWalking = true;

        while (travelled < total)
        {
            float dt = NextDelta(deltaTime);
            if (dt <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += dt;
            if (elapsed > limit)
            {
                Debug.LogWarning(
                    "[HearthActorWalker] " + name + " did not reach " + last.name + " in time; snapping to it so the scene can continue.",
                    this);
                break;
            }

            float remaining = total - travelled;
            float target = Mathf.Min(walkSpeed, Mathf.Sqrt(2f * deceleration * remaining));
            speed = speed < target ? Mathf.Min(target, speed + acceleration * dt) : target;
            speed = Mathf.Max(speed, MinimumCreepSpeed);
            travelled = Mathf.Min(total, travelled + speed * dt);

            Vector3 tangent;
            Vector3 position = Evaluate(travelled, ref segment, out tangent);
            tangent.y = 0f;
            Quaternion desired = tangent.sqrMagnitude > 1e-8f
                ? Quaternion.LookRotation(tangent.normalized, Vector3.up)
                : transform.rotation;
            float toEnd = total - travelled;
            if (settleDistance > 0f && toEnd < settleDistance)
            {
                float k = 1f - toEnd / settleDistance;
                desired = Quaternion.Slerp(desired, endRotation, k * k * (3f - 2f * k));
            }

            transform.SetPositionAndRotation(
                position,
                Quaternion.RotateTowards(transform.rotation, desired, turnSpeed * dt));
            CurrentSpeed = speed;
            ApplyCadence(speed);
            yield return null;
        }

        // Finish what is left of the turn on the spot.
        while (Quaternion.Angle(transform.rotation, endRotation) > 0.5f && elapsed <= limit)
        {
            float dt = NextDelta(deltaTime);
            if (dt <= 0f)
            {
                yield return null;
                continue;
            }

            elapsed += dt;
            transform.SetPositionAndRotation(
                endPosition,
                Quaternion.RotateTowards(transform.rotation, endRotation, turnSpeed * dt));
            CurrentSpeed = 0f;
            ApplyCadence(0f);
            yield return null;
        }

        transform.SetPositionAndRotation(endPosition, endRotation);
        CurrentSpeed = 0f;
        IsWalking = false;
    }

    private float NextDelta(Func<float> deltaTime)
    {
        if (deltaTime != null)
        {
            return deltaTime();
        }

        return useGameClock ? HearthGameClock.UnscaledDeltaTime : Time.deltaTime;
    }

    private void ApplyCadence(float speed)
    {
        if (cadenceDriver == null ||
            string.IsNullOrEmpty(walkStateId) ||
            !string.Equals(cadenceDriver.ActiveStateId, walkStateId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        cadenceDriver.SetPlaybackScale(Mathf.Clamp(speed / walkSpeed, minimumCadence, 1f));
    }

    // Builds the route as a dense polyline (straight runs plus a quadratic curve at each corner)
    // and returns its length.
    private float BuildRoute(Vector3 start, List<Vector3> nodes)
    {
        samples.Clear();
        distances.Clear();

        List<Vector3> points = new List<Vector3>(nodes.Count + 1) { start };
        for (int i = 0; i < nodes.Count; i++)
        {
            if ((nodes[i] - points[points.Count - 1]).sqrMagnitude > 1e-6f)
            {
                points.Add(nodes[i]);
            }
        }

        AddSample(points[0]);
        for (int i = 1; i < points.Count - 1; i++)
        {
            Vector3 corner = points[i];
            Vector3 incoming = corner - points[i - 1];
            Vector3 outgoing = points[i + 1] - corner;
            float inLength = incoming.magnitude;
            float outLength = outgoing.magnitude;
            incoming /= inLength;
            outgoing /= outLength;
            float radius = Mathf.Min(cornerRadius, inLength * 0.5f, outLength * 0.5f);
            if (radius < 0.005f || Vector3.Angle(incoming, outgoing) < 2f)
            {
                AddSample(corner);
                continue;
            }

            Vector3 entry = corner - incoming * radius;
            Vector3 exit = corner + outgoing * radius;
            AddSample(entry);
            for (int k = 1; k <= CornerSamples; k++)
            {
                float t = k / (float)CornerSamples;
                float u = 1f - t;
                AddSample(u * u * entry + 2f * u * t * corner + t * t * exit);
            }
        }

        if (points.Count > 1)
        {
            AddSample(points[points.Count - 1]);
        }

        return distances[distances.Count - 1];
    }

    private void AddSample(Vector3 point)
    {
        if (samples.Count == 0)
        {
            samples.Add(point);
            distances.Add(0f);
            return;
        }

        float step = Vector3.Distance(samples[samples.Count - 1], point);
        if (step < 1e-5f)
        {
            return;
        }

        samples.Add(point);
        distances.Add(distances[distances.Count - 1] + step);
    }

    private Vector3 Evaluate(float distance, ref int segment, out Vector3 tangent)
    {
        if (samples.Count < 2)
        {
            tangent = Vector3.zero;
            return samples.Count > 0 ? samples[0] : transform.position;
        }

        while (segment < samples.Count - 2 && distances[segment + 1] < distance)
        {
            segment++;
        }

        Vector3 a = samples[segment];
        Vector3 b = samples[segment + 1];
        float length = distances[segment + 1] - distances[segment];
        float t = length > 1e-6f ? Mathf.Clamp01((distance - distances[segment]) / length) : 1f;
        tangent = b - a;
        return Vector3.LerpUnclamped(a, b, t);
    }
}
