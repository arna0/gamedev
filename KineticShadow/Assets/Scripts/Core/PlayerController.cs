using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Core
{
    public enum PlayerMovementState
    {
        Grounded,
        Airborne,
        WallSliding,
        Dashing
    }

    /// <summary>
    /// Fully physics-driven 2D traversal controller for KINETIC SHADOW.
    /// Uses Dynamic Rigidbody2D (Continuous), force-based horizontal acceleration,
    /// BoxCast ground detection, Raycast wall-sliding/wall-jumping, and state-driven
    /// PhysicsMaterial2D friction so recoil, explosions, and cyberware implants interact authentically.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Horizontal Movement (Force-Based)")]
        [Min(0.5f)]
        [SerializeField] private float maxMoveSpeed = 9.0f;

        [Min(1f)]
        [SerializeField] private float groundAcceleration = 14.0f;

        [Min(1f)]
        [SerializeField] private float groundDeceleration = 18.0f;

        [Min(0.5f)]
        [SerializeField] private float airAcceleration = 8.0f;

        [Min(0.5f)]
        [SerializeField] private float airDeceleration = 3.5f;

        [Tooltip("Maximum horizontal control force so explosions/recoil can overpower player input cleanly.")]
        [Min(1f)]
        [SerializeField] private float maxHorizontalControlForce = 85.0f;

        [Header("Jumping (BoxCast + Impulse)")]
        [Min(1f)]
        [SerializeField] private float jumpImpulse = 13.5f;

        [SerializeField] private LayerMask groundLayerMask = ~0;

        [Min(0.01f)]
        [SerializeField] private float groundCastDistance = 0.08f;

        [Range(0.5f, 0.99f)]
        [SerializeField] private float groundCastWidthFactor = 0.9f;

        [Range(0.1f, 1f)]
        [SerializeField] private float minGroundNormalY = 0.6f;

        [Min(0f)]
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("Wall Sliding & Wall Jumping (Raycast)")]
        [SerializeField] private LayerMask wallLayerMask = ~0;

        [Min(0.02f)]
        [SerializeField] private float wallRayDistance = 0.12f;

        [Tooltip("Linear drag applied while sliding down a wall.")]
        [Min(0f)]
        [SerializeField] private float wallSlideLinearDrag = 6.5f;

        [Tooltip("Default linear drag when not wall-sliding (modifiable at runtime by implants).")]
        [Min(0f)]
        [SerializeField] private float baseLinearDrag = 0.35f;

        [Min(1f)]
        [SerializeField] private float wallJumpHorizontalImpulse = 12.0f;

        [Min(1f)]
        [SerializeField] private float wallJumpVerticalImpulse = 13.0f;

        [Tooltip("Brief window after a wall jump where horizontal input is damped so the operative kicks cleanly off the wall.")]
        [Min(0f)]
        [SerializeField] private float wallJumpControlLockDuration = 0.14f;

        [Header("State-Driven PhysicsMaterial2D")]
        [Min(0f)]
        [SerializeField] private float airborneFriction = 0.0f;

        [Min(0f)]
        [SerializeField] private float movingGroundFriction = 0.15f;

        [Min(0f)]
        [SerializeField] private float stoppingGroundFriction = 2.5f;

        [Range(0f, 1f)]
        [SerializeField] private float baseBounciness = 0.0f;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;

        private Rigidbody2D rb;
        private Collider2D playerCollider;
        private PhysicsMaterial2D runtimePhysicsMaterial;

        private readonly RaycastHit2D[] groundHits = new RaycastHit2D[4];
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];

        private float moveInput;
        private float jumpBufferTimer;
        private float wallJumpLockTimer;
        private float activeFriction = -1f;
        private bool isDashing;

        public PlayerMovementState CurrentState { get; private set; } = PlayerMovementState.Airborne;
        public bool IsGrounded { get; private set; }
        public bool IsTouchingWall { get; private set; }

        /// <summary>+1 when wall is to the left (jump right), -1 when wall is to the right (jump left), 0 if none.</summary>
        public int WallNormalX { get; private set; }

        /// <summary>+1 facing right, -1 facing left.</summary>
        public int FacingDirection { get; private set; } = 1;

        public Rigidbody2D Rigidbody => rb;
        public Collider2D Collider => playerCollider;

        /// <summary>Runtime friction multiplier hook for future IImplant cyberware.</summary>
        public float FrictionMultiplier { get; set; } = 1f;

        /// <summary>Runtime restitution (bounciness) hook for future IImplant cyberware.</summary>
        public float RestitutionOverride
        {
            get => baseBounciness;
            set
            {
                baseBounciness = Mathf.Clamp01(value);
                ApplyPhysicsMaterial(activeFriction < 0f ? airborneFriction : activeFriction, forceRefresh: true);
            }
        }

        public float BaseLinearDrag
        {
            get => baseLinearDrag;
            set => baseLinearDrag = Mathf.Max(0f, value);
        }

        public Vector2 CurrentVelocity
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

        public event Action<PlayerMovementState, PlayerMovementState> OnStateChanged;
        public event Action OnJumped;
        public event Action<int> OnWallJumped;
        public event Action<Collision2D> OnPlayerCollisionEnter2D;

        private void Reset()
        {
            ConfigureRigidbody();
        }

        private void Awake()
        {
            ConfigureRigidbody();

            runtimePhysicsMaterial = new PhysicsMaterial2D("KineticShadow_PlayerRuntimeMat")
            {
                friction = airborneFriction,
                bounciness = baseBounciness
            };
            playerCollider.sharedMaterial = runtimePhysicsMaterial;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            OnPlayerCollisionEnter2D?.Invoke(collision);
        }

        private void OnDestroy()
        {
            if (runtimePhysicsMaterial != null)
            {
                Destroy(runtimePhysicsMaterial);
            }
        }

        private void Update()
        {
            if (enableBuiltInInput)
            {
                PollBuiltInInput();
            }

            if (jumpBufferTimer > 0f)
            {
                jumpBufferTimer -= Time.deltaTime;
            }

            if (wallJumpLockTimer > 0f)
            {
                wallJumpLockTimer -= Time.deltaTime;
            }
        }

        private void FixedUpdate()
        {
            DetectGroundViaBoxCast();
            DetectWallsViaRaycast();

            UpdateStateMachine();
            UpdatePhysicsPropertiesForState();

            if (!isDashing)
            {
                ApplyHorizontalForce();
                ProcessBufferedJump();
            }
        }

        /// <summary>Allows an external input layer to supply horizontal movement in [-1, 1].</summary>
        public void SetMoveInput(float horizontal)
        {
            moveInput = Mathf.Clamp(horizontal, -1f, 1f);
            if (Mathf.Abs(moveInput) > 0.01f)
            {
                FacingDirection = moveInput > 0f ? 1 : -1;
            }
        }

        /// <summary>Queues a jump/wall-jump request to be consumed in FixedUpdate.</summary>
        public void RequestJump()
        {
            jumpBufferTimer = Mathf.Max(jumpBufferTime, Time.fixedDeltaTime * 1.5f);
        }

        /// <summary>Called by DashAbility when a physics dash begins.</summary>
        public void NotifyDashStarted()
        {
            isDashing = true;
            SetState(PlayerMovementState.Dashing);
            UpdatePhysicsPropertiesForState();
        }

        /// <summary>Called by DashAbility when a physics dash ends.</summary>
        public void NotifyDashEnded()
        {
            isDashing = false;
            UpdateStateMachine();
            UpdatePhysicsPropertiesForState();
        }

        private void ConfigureRigidbody()
        {
            rb = GetComponent<Rigidbody2D>();
            playerCollider = GetComponent<Collider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
            SetLinearDrag(baseLinearDrag);
        }

        private void DetectGroundViaBoxCast()
        {
            Bounds bounds = playerCollider.bounds;
            Vector2 castSize = new Vector2(bounds.size.x * groundCastWidthFactor, 0.05f);
            Vector2 castOrigin = new Vector2(bounds.center.x, bounds.min.y + castSize.y * 0.5f + 0.01f);

            int hitCount = Physics2D.BoxCastNonAlloc(
                castOrigin,
                castSize,
                0f,
                Vector2.down,
                groundHits,
                groundCastDistance,
                groundLayerMask
            );

            IsGrounded = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = groundHits[i].collider;
                if (col == null || col == playerCollider || col.isTrigger)
                {
                    continue;
                }

                if (groundHits[i].normal.y >= minGroundNormalY)
                {
                    IsGrounded = true;
                    return;
                }
            }
        }

        private void DetectWallsViaRaycast()
        {
            Bounds bounds = playerCollider.bounds;
            float topY = bounds.center.y + bounds.extents.y * 0.45f;
            float bottomY = bounds.center.y - bounds.extents.y * 0.45f;

            bool hitRight = CastWallRay(new Vector2(bounds.max.x + 0.01f, topY), Vector2.right)
                         || CastWallRay(new Vector2(bounds.max.x + 0.01f, bottomY), Vector2.right);

            bool hitLeft = CastWallRay(new Vector2(bounds.min.x - 0.01f, topY), Vector2.left)
                        || CastWallRay(new Vector2(bounds.min.x - 0.01f, bottomY), Vector2.left);

            if (hitRight && !hitLeft)
            {
                IsTouchingWall = true;
                WallNormalX = -1;
            }
            else if (hitLeft && !hitRight)
            {
                IsTouchingWall = true;
                WallNormalX = 1;
            }
            else if (hitRight && hitLeft)
            {
                IsTouchingWall = true;
                WallNormalX = moveInput >= 0f ? -1 : 1;
            }
            else
            {
                IsTouchingWall = false;
                WallNormalX = 0;
            }
        }

        private bool CastWallRay(Vector2 origin, Vector2 direction)
        {
            int count = Physics2D.RaycastNonAlloc(origin, direction, wallHits, wallRayDistance, wallLayerMask);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = wallHits[i].collider;
                if (col == null || col == playerCollider || col.isTrigger)
                {
                    continue;
                }

                if (Mathf.Abs(wallHits[i].normal.x) >= 0.7f)
                {
                    return true;
                }
            }

            return false;
        }

        private void UpdateStateMachine()
        {
            if (isDashing)
            {
                SetState(PlayerMovementState.Dashing);
                return;
            }

            if (IsGrounded)
            {
                SetState(PlayerMovementState.Grounded);
                return;
            }

            if (IsTouchingWall && CurrentVelocity.y < -0.05f)
            {
                SetState(PlayerMovementState.WallSliding);
                return;
            }

            SetState(PlayerMovementState.Airborne);
        }

        private void SetState(PlayerMovementState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            PlayerMovementState previous = CurrentState;
            CurrentState = nextState;
            OnStateChanged?.Invoke(previous, nextState);
        }

        private void UpdatePhysicsPropertiesForState()
        {
            float targetDrag = CurrentState == PlayerMovementState.WallSliding
                ? wallSlideLinearDrag
                : baseLinearDrag;
            SetLinearDrag(targetDrag);

            float targetFriction;
            switch (CurrentState)
            {
                case PlayerMovementState.Grounded:
                    targetFriction = Mathf.Abs(moveInput) > 0.01f
                        ? movingGroundFriction
                        : stoppingGroundFriction;
                    break;
                case PlayerMovementState.Airborne:
                case PlayerMovementState.WallSliding:
                case PlayerMovementState.Dashing:
                default:
                    targetFriction = airborneFriction;
                    break;
            }

            ApplyPhysicsMaterial(targetFriction * FrictionMultiplier, forceRefresh: false);
        }

        private void ApplyPhysicsMaterial(float friction, bool forceRefresh)
        {
            float clampedFriction = Mathf.Max(0f, friction);
            if (!forceRefresh && Mathf.Approximately(activeFriction, clampedFriction))
            {
                return;
            }

            activeFriction = clampedFriction;
            runtimePhysicsMaterial.friction = clampedFriction;
            runtimePhysicsMaterial.bounciness = baseBounciness;

            // Re-assign sharedMaterial so Box2D immediately updates the fixture's friction coefficient.
            playerCollider.sharedMaterial = runtimePhysicsMaterial;
        }

        private void ApplyHorizontalForce()
        {
            if (wallJumpLockTimer > 0f)
            {
                return;
            }

            float currentX = CurrentVelocity.x;
            float targetSpeed = moveInput * maxMoveSpeed;

            // Preserve excess momentum from explosions, recoil, or dash carry when moving in the same direction.
            if (!IsGrounded && Mathf.Abs(moveInput) > 0.01f && Mathf.Sign(currentX) == Mathf.Sign(targetSpeed) && Mathf.Abs(currentX) > Mathf.Abs(targetSpeed))
            {
                return;
            }

            float speedDiff = targetSpeed - currentX;
            bool accelerating = Mathf.Abs(targetSpeed) > 0.01f;

            float accelRate;
            if (IsGrounded)
            {
                accelRate = accelerating ? groundAcceleration : groundDeceleration;
            }
            else
            {
                accelRate = accelerating ? airAcceleration : airDeceleration;
            }

            float desiredForce = Mathf.Clamp(speedDiff * accelRate * rb.mass, -maxHorizontalControlForce, maxHorizontalControlForce);
            rb.AddForce(Vector2.right * desiredForce, ForceMode2D.Force);
        }

        private void ProcessBufferedJump()
        {
            if (jumpBufferTimer <= 0f)
            {
                return;
            }

            if (IsGrounded)
            {
                ExecuteGroundJump();
                jumpBufferTimer = 0f;
            }
            else if (CurrentState == PlayerMovementState.WallSliding || (IsTouchingWall && !IsGrounded))
            {
                ExecuteWallJump();
                jumpBufferTimer = 0f;
            }
        }

        private void ExecuteGroundJump()
        {
            Vector2 vel = CurrentVelocity;
            if (vel.y < 0f)
            {
                vel.y = 0f;
                SetVelocity(vel);
            }

            rb.AddForce(Vector2.up * jumpImpulse, ForceMode2D.Impulse);
            IsGrounded = false;
            OnJumped?.Invoke();
        }

        private void ExecuteWallJump()
        {
            int launchDirX = WallNormalX != 0 ? WallNormalX : -FacingDirection;
            FacingDirection = launchDirX;

            Vector2 vel = CurrentVelocity;
            if (vel.y < 0f)
            {
                vel.y = 0f;
            }
            vel.x = 0f;
            SetVelocity(vel);

            Vector2 impulse = new Vector2(launchDirX * wallJumpHorizontalImpulse, wallJumpVerticalImpulse);
            rb.AddForce(impulse, ForceMode2D.Impulse);

            wallJumpLockTimer = wallJumpControlLockDuration;
            SetState(PlayerMovementState.Airborne);
            OnWallJumped?.Invoke(launchDirX);
        }

        private void PollBuiltInInput()
        {
            float horizontal = 0f;
            bool jumpPressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
                if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                {
                    jumpPressed = true;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Mathf.Approximately(horizontal, 0f))
            {
                horizontal = Input.GetAxisRaw("Horizontal");
            }

            if (!jumpPressed && (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space)))
            {
                jumpPressed = true;
            }
#endif

            SetMoveInput(horizontal);
            if (jumpPressed)
            {
                RequestJump();
            }
        }

        private void SetVelocity(Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        private void SetLinearDrag(float drag)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = drag;
#else
            rb.drag = drag;
#endif
        }
    }
}
