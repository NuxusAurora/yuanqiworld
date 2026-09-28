using System;
using UnityEngine;

namespace YuanQi.StowawayBeach
{
    // Owns only presentation movement around a supplied loop. Adventure and
    // battle state remain outside this environmental patrol component.
    public sealed class PortGuardPatrol : MonoBehaviour
    {
        static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        static readonly int WeaponEquipped = Animator.StringToHash("WeaponEquipped");

        [SerializeField] Vector3[] waypoints = Array.Empty<Vector3>();
        [SerializeField] float speed = .8f;
        [SerializeField] float pauseSeconds = .45f;
        [SerializeField] float turnDegreesPerSecond = 240f;

        Animator animator;
        int nextWaypoint;
        float pauseRemaining;

        public int WaypointCount => waypoints?.Length ?? 0;
        public int CompletedLoops { get; private set; }
        public float DistanceTravelled { get; private set; }
        public readonly struct Progress
        {
            public Progress(int next, float pause, int loops, float distance)
            { Next = next; Pause = pause; Loops = loops; Distance = distance; }
            public int Next { get; }
            public float Pause { get; }
            public int Loops { get; }
            public float Distance { get; }
        }
        public Progress CaptureProgress() => new Progress(nextWaypoint, pauseRemaining, CompletedLoops, DistanceTravelled);
        public void RestoreProgress(Progress progress)
        {
            if (waypoints == null || progress.Next < 0 || progress.Next >= waypoints.Length)
                throw new ArgumentOutOfRangeException(nameof(progress));
            nextWaypoint = progress.Next; pauseRemaining = Mathf.Max(0, progress.Pause);
            CompletedLoops = Mathf.Max(0, progress.Loops); DistanceTravelled = Mathf.Max(0, progress.Distance);
        }

        public void Configure(Vector3[] route, float metresPerSecond = .8f, float pause = .45f)
        {
            if (route == null || route.Length < 2)
                throw new ArgumentException("A patrol loop needs at least two waypoints.", nameof(route));
            waypoints = (Vector3[])route.Clone();
            speed = Mathf.Max(.05f, metresPerSecond);
            pauseSeconds = Mathf.Max(0, pause);
            transform.position = waypoints[0];
            nextWaypoint = 1;
            pauseRemaining = 0;
            CompletedLoops = 0;
            DistanceTravelled = 0;
            ResolveAnimator();
            Face(waypoints[nextWaypoint] - transform.position, 360f);
            SetWalking(false);
        }

        void Awake()
        {
            ResolveAnimator();
            // Configure runs in the scene builder, but transient route progress
            // is not serialized. Start loaded scenes toward waypoint one rather
            // than counting waypoint zero as a completed loop.
            if (waypoints != null && waypoints.Length > 1)
            {
                nextWaypoint = 1;
                pauseRemaining = 0;
                Face(waypoints[nextWaypoint] - transform.position, 360f);
                SetWalking(false);
            }
        }

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0 || waypoints == null || waypoints.Length < 2) return;
            ResolveAnimator();
            if (pauseRemaining > 0)
            {
                pauseRemaining -= deltaTime;
                SetWalking(false);
                return;
            }

            Vector3 delta = waypoints[nextWaypoint] - transform.position;
            float distance = delta.magnitude;
            if (distance <= .025f)
            {
                transform.position = waypoints[nextWaypoint];
                nextWaypoint = (nextWaypoint + 1) % waypoints.Length;
                if (nextWaypoint == 1) CompletedLoops++;
                pauseRemaining = pauseSeconds;
                SetWalking(false);
                return;
            }

            Face(delta, turnDegreesPerSecond * deltaTime);
            float step = Mathf.Min(speed * deltaTime, distance);
            transform.position += delta.normalized * step;
            DistanceTravelled += step;
            SetWalking(true);
        }

        void ResolveAnimator()
        {
            if (!animator) animator = GetComponentInChildren<Animator>(true);
            if (animator)
            {
                animator.applyRootMotion = false;
                // The generated guard carries gun and shield in the opposite
                // screen-side convention from Zero's armed-hand variant.
                // Reuse the neutral Walk clip so both attached pieces follow
                // their own bound arms without crossing the torso.
                animator.SetBool(WeaponEquipped, false);
            }
        }

        void Face(Vector3 delta, float maximumDegrees)
        {
            delta.y = 0;
            if (delta.sqrMagnitude < .000001f) return;
            var target = Quaternion.LookRotation(delta.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, maximumDegrees);
        }

        void SetWalking(bool walking)
        {
            if (animator) animator.SetFloat(MoveSpeed, walking ? 1f : 0f);
        }
    }
}
