using UnityEngine;

namespace CurvePlatformer.Core
{
    /// <summary>
    /// Kinematic 2D platform driven directly by an AnimationCurve evaluated in FixedUpdate.
    /// Moves strictly via Rigidbody2D.MovePosition so Box2D computes accurate platform
    /// velocity and transfers kinetic energy to colliding Dynamic bodies.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CurvePlatform : MonoBehaviour
    {
        [Header("Trajectory Endpoints")]
        public Transform startPoint;
        public Transform endPoint;

        [Header("Curve Playback")]
        [Min(0.05f)]
        public float duration = 2f;

        public AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public float currentTime = 0f;
        public bool isPlaying = true;

        private Rigidbody2D rb;
        private Vector2 previousPosition;
        private Vector2 previousVelocity;

        /// <summary>Normalized ping-pong time in [0, 1] used to sample movementCurve.</summary>
        public float NormalizedTime { get; private set; }

        /// <summary>Last evaluated value returned by movementCurve.</summary>
        public float EvaluatedCurveValue { get; private set; }

        /// <summary>Computed world-space velocity (units/sec) from the latest FixedUpdate step.</summary>
        public Vector2 CurrentVelocity { get; private set; }

        /// <summary>Computed world-space acceleration (units/sec^2) from the latest FixedUpdate step.</summary>
        public Vector2 CurrentAcceleration { get; private set; }

        private void Reset()
        {
            ConfigurePhysicsComponents();
        }

        private void Awake()
        {
            ConfigurePhysicsComponents();

            if (movementCurve == null || movementCurve.length == 0)
            {
                movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            }
        }

        private void Start()
        {
            if (startPoint != null && endPoint != null && duration > 0f)
            {
                Vector2 initialPos = EvaluateTargetPosition(currentTime);
                rb.position = initialPos;
                previousPosition = initialPos;
            }
            else
            {
                previousPosition = rb.position;
            }

            previousVelocity = Vector2.zero;
            CurrentVelocity = Vector2.zero;
            CurrentAcceleration = Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (!isPlaying || startPoint == null || endPoint == null || duration <= 0f)
            {
                CurrentVelocity = Vector2.zero;
                CurrentAcceleration = Vector2.zero;
                previousVelocity = Vector2.zero;
                previousPosition = rb.position;
                return;
            }

            float dt = Time.fixedDeltaTime;
            float fullCycleDuration = duration * 2f;

            currentTime += dt;
            if (currentTime >= fullCycleDuration)
            {
                currentTime %= fullCycleDuration;
            }

            Vector2 targetPos = EvaluateTargetPosition(currentTime);

            // CRITICAL: Use Rigidbody2D.MovePosition so Unity's 2D physics engine derives
            // the platform's real step velocity and transfers momentum on collision.
            rb.MovePosition(targetPos);

            Vector2 stepVelocity = dt > 0f ? (targetPos - previousPosition) / dt : Vector2.zero;
            CurrentAcceleration = dt > 0f ? (stepVelocity - previousVelocity) / dt : Vector2.zero;
            CurrentVelocity = stepVelocity;

            previousVelocity = stepVelocity;
            previousPosition = targetPos;
        }

        /// <summary>
        /// Replaces the active AnimationCurve at runtime (intended for the Input/UI DevTools layer).
        /// </summary>
        public void SetMovementCurve(AnimationCurve newCurve)
        {
            if (newCurve == null || newCurve.length == 0)
            {
                return;
            }

            movementCurve = new AnimationCurve(newCurve.keys);
        }

        /// <summary>
        /// Toggles playback state at runtime without coupling UI directly to physics state.
        /// </summary>
        public void SetPlaying(bool playing)
        {
            isPlaying = playing;
        }

        /// <summary>
        /// Resets cycle playback to time zero and snaps the kinematic body to the start position.
        /// </summary>
        public void ResetCycle()
        {
            currentTime = 0f;
            previousVelocity = Vector2.zero;
            CurrentVelocity = Vector2.zero;
            CurrentAcceleration = Vector2.zero;

            if (rb != null && startPoint != null && endPoint != null && duration > 0f)
            {
                Vector2 initialPos = EvaluateTargetPosition(0f);
                rb.position = initialPos;
                previousPosition = initialPos;
            }
        }

        private Vector2 EvaluateTargetPosition(float time)
        {
            // PingPong maps [0..duration] -> [0..duration] and [duration..2*duration] -> [duration..0],
            // looping smoothly back and forth without velocity discontinuities at the turnaround.
            float pingPongTime = Mathf.PingPong(time, duration);
            NormalizedTime = pingPongTime / duration;
            EvaluatedCurveValue = movementCurve.Evaluate(NormalizedTime);

            return Vector2.Lerp(
                (Vector2)startPoint.position,
                (Vector2)endPoint.position,
                EvaluatedCurveValue
            );
        }

        private void ConfigurePhysicsComponents()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }
}
