using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CurvePlatformer.Core
{
    /// <summary>
    /// Dynamic 2D physics player controller with subtle automatic rightward propulsion
    /// and impulse-based jumping. Preserves external kinetic energy transferred by
    /// curve-driven kinematic platforms.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Auto-Movement (Core Physics)")]
        [Tooltip("Constant subtle rightward force applied in FixedUpdate.")]
        [SerializeField] private float autoMoveForce = 8f;

        [Tooltip("Auto-move force stops pushing once horizontal speed reaches this threshold, preserving higher speeds gained from platform launches.")]
        [SerializeField] private float maxAutoMoveSpeed = 5f;

        [Header("Jump (Impulse)")]
        [Tooltip("Upward impulse applied when jumping.")]
        [SerializeField] private float jumpImpulse = 9.5f;

        [Tooltip("Layers considered valid jump surfaces.")]
        [SerializeField] private LayerMask groundLayers = ~0;

        [Tooltip("Downward cast distance below the BoxCollider2D to detect ground.")]
        [SerializeField] private float groundCheckDistance = 0.08f;

        [Tooltip("Minimum surface normal Y component required to count as ground.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float minGroundNormalY = 0.5f;

        [Header("Input")]
        [Tooltip("Enable built-in W / Up Arrow polling. Disable if driven by an external Input/UI layer.")]
        [SerializeField] private bool enableBuiltInJumpInput = true;

        private Rigidbody2D rb;
        private BoxCollider2D boxCollider;
        private ContactFilter2D groundContactFilter;
        private readonly RaycastHit2D[] groundCastHits = new RaycastHit2D[4];

        private bool jumpRequested;

        /// <summary>
        /// Raised on 2D physics collision enter so Visuals (e.g., ImpactCameraShake)
        /// can react without coupling Core Mechanics to camera or VFX components.
        /// </summary>
        public event Action<Collision2D> OnPlayerCollisionEnter2D;

        public bool IsGrounded { get; private set; }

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

        private void Reset()
        {
            ConfigurePhysicsComponents();
        }

        private void Awake()
        {
            ConfigurePhysicsComponents();

            groundContactFilter = new ContactFilter2D
            {
                useTriggers = false,
                useLayerMask = true
            };
            groundContactFilter.SetLayerMask(groundLayers);
        }

        private void Update()
        {
            if (enableBuiltInJumpInput && PollBuiltInJumpInput())
            {
                RequestJump();
            }
        }

        private void FixedUpdate()
        {
            IsGrounded = CheckGrounded();

            ApplyAutoMoveForce();

            if (jumpRequested)
            {
                if (IsGrounded)
                {
                    Jump();
                }

                jumpRequested = false;
            }
        }

        /// <summary>
        /// Queues a jump to be executed on the next FixedUpdate physics step.
        /// Can be invoked by an external Input/UI controller.
        /// </summary>
        public void RequestJump()
        {
            jumpRequested = true;
        }

        /// <summary>
        /// Executes an immediate upward impulse on the Dynamic Rigidbody2D.
        /// Preserves existing horizontal and upward platform-imparted momentum.
        /// </summary>
        public void Jump()
        {
            if (rb == null)
            {
                return;
            }

            Vector2 velocity = CurrentVelocity;
            if (velocity.y < 0f)
            {
                velocity.y = 0f;
                SetVelocity(velocity);
            }

            rb.AddForce(Vector2.up * jumpImpulse, ForceMode2D.Impulse);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            OnPlayerCollisionEnter2D?.Invoke(collision);
        }

        private void ConfigurePhysicsComponents()
        {
            rb = GetComponent<Rigidbody2D>();
            boxCollider = GetComponent<BoxCollider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void ApplyAutoMoveForce()
        {
            if (CurrentVelocity.x < maxAutoMoveSpeed)
            {
                rb.AddForce(Vector2.right * autoMoveForce, ForceMode2D.Force);
            }
        }

        private bool CheckGrounded()
        {
            groundContactFilter.SetLayerMask(groundLayers);
            int hitCount = boxCollider.Cast(Vector2.down, groundContactFilter, groundCastHits, groundCheckDistance);

            for (int i = 0; i < hitCount; i++)
            {
                if (groundCastHits[i].normal.y >= minGroundNormalY)
                {
                    return true;
                }
            }

            return false;
        }

        private bool PollBuiltInJumpInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                return true;
            }
#endif
            return false;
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
