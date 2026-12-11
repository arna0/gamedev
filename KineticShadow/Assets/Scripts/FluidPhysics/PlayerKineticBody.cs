using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.FluidPhysics
{
    /// <summary>
    /// Pure force-driven 2D physics anchor for KINETIC SHADOW.
    /// - Horizontal movement strictly via Rigidbody2D.AddForce + counter-drag speed capping
    ///   (never hard-clamping velocity so recoil and explosion impulses decay naturally).
    /// - Dynamic PhysicsMaterial2D friction (0 airborne/sliding, high when stopping/turning).
    /// - Timed OverrideMass(newMass, duration) API for implants such as Density Anchor.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class PlayerKineticBody : MonoBehaviour
    {
        [Header("Force-Based Movement & Counter-Drag")]
        [Tooltip("Horizontal force applied on ground via ForceMode2D.Force.")]
        [Min(1f)]
        [SerializeField] private float groundMoveForce = 68.0f;

        [Tooltip("Horizontal control force while airborne.")]
        [Min(1f)]
        [SerializeField] private float airMoveForce = 28.0f;

        [Tooltip("Dynamic target speed cap; velocities above maxSpeed experience smooth counter-drag.")]
        [Min(0.5f)]
        [SerializeField] private float maxSpeed = 9.5f;

        [Tooltip("Counter-drag strength applied when |velocity.x| exceeds maxSpeed on ground.")]
        [Min(0.5f)]
        [SerializeField] private float groundCounterDrag = 8.5f;

        [Tooltip("Gentle counter-drag applied in mid-air so recoil launches retain strong carry.")]
        [Min(0f)]
        [SerializeField] private float airCounterDrag = 1.4f;

        [Tooltip("Braking counter-force when grounded and stopping or reversing direction.")]
        [Min(0f)]
        [SerializeField] private float stoppingBrakingDrag = 10.0f;

        [Header("Jump & Slide")]
        [Min(1f)]
        [SerializeField] private float jumpImpulse = 13.5f;

        [SerializeField] private LayerMask groundLayerMask = ~0;

        [Min(0.01f)]
        [SerializeField] private float groundCheckDistance = 0.08f;

        [Range(0.1f, 1f)]
        [SerializeField] private float minGroundNormalY = 0.55f;

        [Min(0.1f)]
        [SerializeField] private float slideBoostImpulse = 4.5f;

        [Header("Dynamic PhysicsMaterial2D Friction")]
        [SerializeField] private float airborneOrSlideFriction = 0.0f;
        [SerializeField] private float runningFriction = 0.2f;
        [SerializeField] private float stoppingOrTurningFriction = 2.6f;
        [Range(0f, 1f)]
        [SerializeField] private float materialBounciness = 0.0f;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;

        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private PhysicsMaterial2D runtimeMaterial;
        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];

        private float baseMass;
        private Coroutine massOverrideCoroutine;
        private float activeFriction = -1f;

        private float moveInput;
        private bool jumpQueued;
        private bool isSliding;
        private bool wasGrounded;
        private float peakFallSpeed;

        public Rigidbody2D Rigidbody => rb;
        public Collider2D Collider => bodyCollider;

        public float MaxSpeed
        {
            get => maxSpeed;
            set => maxSpeed = Mathf.Max(0.5f, value);
        }

        public float BaseMass => baseMass;
        public float CurrentMass => rb != null ? rb.mass : baseMass;
        public bool IsMassOverridden => massOverrideCoroutine != null;
        public bool IsGrounded { get; private set; }
        public bool IsSliding => isSliding;
        public float HorizontalInput => moveInput;
        public int FacingDirection { get; private set; } = 1;

        public Vector2 Velocity
        {
            get
            {
#if UNITY_6000_0_OR_NEWER
                return rb != null ? rb.linearVelocity : Vector2.zero;
#else
                return rb != null ? rb.velocity : Vector2.zero;
#endif
            }
        }

        public event Action<float> OnMassChanged;
        public event Action<float, float> OnHeavyGroundImpact; // (impactSpeed, massAtImpact)

        private void Reset()
        {
            ConfigureBody();
        }

        private void Awake()
        {
            ConfigureBody();
            baseMass = rb.mass;

            runtimeMaterial = new PhysicsMaterial2D("PlayerKineticBody_RuntimeMat")
            {
                friction = airborneOrSlideFriction,
                bounciness = materialBounciness
            };
            bodyCollider.sharedMaterial = runtimeMaterial;
        }

        private void OnDisable()
        {
            RestoreBaseMassImmediate();
        }

        private void OnDestroy()
        {
            RestoreBaseMassImmediate();
            if (runtimeMaterial != null)
            {
                Destroy(runtimeMaterial);
            }
        }

        private void Update()
        {
            if (enableBuiltInInput)
            {
                PollBuiltInInput();
            }
        }

        private void FixedUpdate()
        {
            UpdateGroundDetection();
            UpdateDynamicFriction();
            ApplyHorizontalForcesAndCounterDrag();
            ProcessQueuedJump();
            TrackHeavyLandingImpact();
        }

        /// <summary>Sets horizontal movement input in [-1, 1] from an external controller.</summary>
        public void SetMoveInput(float horizontal)
        {
            moveInput = Mathf.Clamp(horizontal, -1f, 1f);
            if (Mathf.Abs(moveInput) > 0.05f)
            {
                FacingDirection = moveInput > 0f ? 1 : -1;
            }
        }

        public void RequestJump()
        {
            jumpQueued = true;
        }

        public void SetSliding(bool sliding)
        {
            if (sliding && !isSliding && IsGrounded && Mathf.Abs(Velocity.x) > 2.5f)
            {
                isSliding = true;
                rb.AddForce(Vector2.right * (Mathf.Sign(Velocity.x) * slideBoostImpulse), ForceMode2D.Impulse);
            }
            else if (!sliding)
            {
                isSliding = false;
            }
        }

        /// <summary>
        /// Dynamically overrides the player's physical Rigidbody2D mass for a fixed duration
        /// (e.g., Density Anchor mid-air drop), then cleanly restores the original base mass.
        /// </summary>
        public void OverrideMass(float newMass, float duration)
        {
            if (rb == null)
            {
                return;
            }

            if (massOverrideCoroutine != null)
            {
                StopCoroutine(massOverrideCoroutine);
            }

            rb.mass = Mathf.Max(0.05f, newMass);
            OnMassChanged?.Invoke(rb.mass);

            if (duration > 0f)
            {
                massOverrideCoroutine = StartCoroutine(RestoreMassAfterDuration(duration));
            }
            else
            {
                massOverrideCoroutine = null;
            }
        }

        public void RestoreBaseMassImmediate()
        {
            if (massOverrideCoroutine != null)
            {
                StopCoroutine(massOverrideCoroutine);
                massOverrideCoroutine = null;
            }

            if (rb != null && baseMass > 0f && !Mathf.Approximately(rb.mass, baseMass))
            {
                rb.mass = baseMass;
                OnMassChanged?.Invoke(rb.mass);
            }
        }

        private IEnumerator RestoreMassAfterDuration(float duration)
        {
            yield return new WaitForSeconds(duration);
            massOverrideCoroutine = null;

            if (rb != null)
            {
                rb.mass = baseMass;
                OnMassChanged?.Invoke(rb.mass);
            }
        }

        private void ConfigureBody()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void UpdateGroundDetection()
        {
            Bounds bounds = bodyCollider.bounds;
            Vector2 boxSize = new Vector2(bounds.size.x * 0.88f, 0.05f);
            Vector2 boxOrigin = new Vector2(bounds.center.x, bounds.min.y + 0.03f);

            int hitCount = Physics2D.BoxCastNonAlloc(
                boxOrigin,
                boxSize,
                0f,
                Vector2.down,
                groundHits,
                groundCheckDistance,
                groundLayerMask
            );

            IsGrounded = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = groundHits[i].collider;
                if (col == null || col == bodyCollider || col.isTrigger)
                {
                    continue;
                }

                if (groundHits[i].normal.y >= minGroundNormalY)
                {
                    IsGrounded = true;
                    break;
                }
            }

            if (!IsGrounded && isSliding)
            {
                isSliding = false;
            }
        }

        private void UpdateDynamicFriction()
        {
            Vector2 vel = Velocity;
            float targetFriction;

            if (!IsGrounded || isSliding)
            {
                // Zero friction when airborne or sliding to preserve physical momentum.
                targetFriction = airborneOrSlideFriction;
            }
            else
            {
                bool stopping = Mathf.Abs(moveInput) < 0.05f;
                bool turning = !stopping && Mathf.Abs(vel.x) > 0.4f && Mathf.Sign(moveInput) != Mathf.Sign(vel.x);
                targetFriction = (stopping || turning) ? stoppingOrTurningFriction : runningFriction;
            }

            if (!Mathf.Approximately(activeFriction, targetFriction))
            {
                activeFriction = targetFriction;
                runtimeMaterial.friction = targetFriction;
                runtimeMaterial.bounciness = materialBounciness;
                bodyCollider.sharedMaterial = runtimeMaterial;
            }
        }

        private void ApplyHorizontalForcesAndCounterDrag()
        {
            Vector2 vel = Velocity;
            float absVelX = Mathf.Abs(vel.x);

            // 1. Apply directional propulsion force (disabled while sliding so slide coasts cleanly)
            if (!isSliding && Mathf.Abs(moveInput) > 0.01f)
            {
                float forceMagnitude = IsGrounded ? groundMoveForce : airMoveForce;
                bool pushingPastCap = absVelX >= maxSpeed && Mathf.Sign(moveInput) == Mathf.Sign(vel.x);

                if (!pushingPastCap)
                {
                    rb.AddForce(Vector2.right * (moveInput * forceMagnitude * rb.mass), ForceMode2D.Force);
                }
            }

            // 2. Cap maximum speed smoothly via opposing counter-drag force (preserves inertia!)
            if (absVelX > maxSpeed)
            {
                float excessSpeed = absVelX - maxSpeed;
                float dragCoeff = IsGrounded && !isSliding ? groundCounterDrag : airCounterDrag;
                float counterForce = -Mathf.Sign(vel.x) * excessSpeed * dragCoeff * rb.mass;
                rb.AddForce(Vector2.right * counterForce, ForceMode2D.Force);
            }

            // 3. Crisp stopping / turning drag on ground
            if (IsGrounded && !isSliding && Mathf.Abs(moveInput) < 0.05f && absVelX > 0.05f)
            {
                float brakeForce = -vel.x * stoppingBrakingDrag * rb.mass;
                rb.AddForce(Vector2.right * brakeForce, ForceMode2D.Force);
            }
        }

        private void ProcessQueuedJump()
        {
            if (!jumpQueued)
            {
                return;
            }

            if (IsGrounded)
            {
                isSliding = false;
                Vector2 vel = Velocity;
                if (vel.y < 0f)
                {
                    vel.y = 0f;
                    SetVelocity(vel);
                }

                rb.AddForce(Vector2.up * jumpImpulse, ForceMode2D.Impulse);
                IsGrounded = false;
            }

            jumpQueued = false;
        }

        private void TrackHeavyLandingImpact()
        {
            Vector2 vel = Velocity;
            if (!IsGrounded && vel.y < 0f)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, -vel.y);
            }
            else if (IsGrounded && !wasGrounded)
            {
                if (peakFallSpeed >= 8.0f)
                {
                    OnHeavyGroundImpact?.Invoke(peakFallSpeed, rb.mass);
                }

                peakFallSpeed = 0f;
            }

            wasGrounded = IsGrounded;
        }

        private void PollBuiltInInput()
        {
            float horizontal = 0f;
            bool jumpPressed = false;
            bool slideHeld = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) horizontal -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) horizontal += 1f;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) jumpPressed = true;
                if (kb.cKey.isPressed || kb.leftCtrlKey.isPressed) slideHeld = true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Mathf.Approximately(horizontal, 0f))
            {
                horizontal = Input.GetAxisRaw("Horizontal");
            }

            if (!jumpPressed && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)))
            {
                jumpPressed = true;
            }

            if (!slideHeld && (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl)))
            {
                slideHeld = true;
            }
#endif

            SetMoveInput(horizontal);
            if (jumpPressed) RequestJump();
            SetSliding(slideHeld);
        }

        private void SetVelocity(Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }
    }
}
