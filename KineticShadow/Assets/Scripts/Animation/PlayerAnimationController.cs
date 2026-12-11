using UnityEngine;
using KineticShadow.Combat;
using KineticShadow.Core;
using KineticShadow.Cyberware;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Animation
{
    /// <summary>
    /// Unified runtime animation controller connecting Rigidbody2D physical forces,
    /// PlayerController state machine, WeaponController/IWeapon firing, and Cyberware implants
    /// directly to the Hooded Runner Animator parameters, sprite facing, and footstep dust hooks.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerAnimationController : MonoBehaviour
    {
        // Cached Animator Parameter Hashes (zero runtime string-hash GC)
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsWallSlidingHash = Animator.StringToHash("IsWallSliding");
        private static readonly int IsSlidingHash = Animator.StringToHash("IsSliding");
        private static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing");
        private static readonly int IsGrapplingHash = Animator.StringToHash("IsGrappling");

        private static readonly int JumpTrigger = Animator.StringToHash("Jump");
        private static readonly int VaultTrigger = Animator.StringToHash("Vault");
        private static readonly int RollTrigger = Animator.StringToHash("Roll");
        private static readonly int FireTrigger = Animator.StringToHash("Fire");
        private static readonly int DensityDropTrigger = Animator.StringToHash("DensityDrop");
        private static readonly int WallKickTrigger = Animator.StringToHash("WallKick");
        private static readonly int HurtTrigger = Animator.StringToHash("Hurt");

        [Header("Component References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private ImplantManager implantManager;
        [SerializeField] private Transform weaponPivot;

        [Header("Ground BoxCast & Parkour Thresholds")]
        [SerializeField] private LayerMask groundLayerMask = ~0;
        [Min(0.01f)]
        [SerializeField] private float groundCheckDistance = 0.08f;

        [Tooltip("Minimum downward impact velocity that triggers an Impact Roll when Roll input is held.")]
        [Min(1f)]
        [SerializeField] private float highFallRollThreshold = 11.0f;

        [Tooltip("Minimum horizontal speed required to enter a parkour Slide.")]
        [Min(0.5f)]
        [SerializeField] private float minSlideSpeed = 4.0f;

        [Tooltip("Seconds a slide remains active before returning to Run/Idle.")]
        [Min(0.1f)]
        [SerializeField] private float slideDuration = 0.45f;

        [Header("Footstep Dust Silhouettes (Run Frames 2 & 5)")]
        [SerializeField] private GameObject footstepDustPrefab;
        [SerializeField] private Transform feetAnchor;
        [SerializeField] private float runCycleFps = 12f;
        [SerializeField] private int runFrameCount = 6;

        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private Collider2D playerCollider;

        private readonly RaycastHit2D[] groundCastBuffer = new RaycastHit2D[4];

        private IWeapon subscribedWeapon;
        private DensityAnchor densityAnchor;

        private Vector3 weaponPivotBaseLocalPos;
        private bool isGroundedBoxCast;
        private bool wasGroundedLastFixed;
        private float peakFallSpeed;
        private bool isSliding;
        private float slideTimer;
        private bool isClimbing;
        private bool isGrappling;
        private bool wasAnchorActive;

        private float runAnimClock;
        private int lastRunFrameIndex = -1;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            playerCollider = GetComponent<Collider2D>();

            if (playerController == null) playerController = GetComponent<PlayerController>();
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
            if (implantManager == null) implantManager = GetComponent<ImplantManager>();

            if (weaponPivot != null)
            {
                weaponPivotBaseLocalPos = weaponPivot.localPosition;
            }
        }

        private void OnEnable()
        {
            if (playerController != null)
            {
                playerController.OnJumped += HandlePlayerJumped;
                playerController.OnWallJumped += HandlePlayerWallJumped;
            }

            if (weaponController != null)
            {
                weaponController.OnWeaponEquipped += BindWeaponEvents;
                BindWeaponEvents(weaponController.CurrentWeapon);
            }
        }

        private void Start()
        {
            if (implantManager != null)
            {
                densityAnchor = implantManager.GetImplant<DensityAnchor>();
            }
            if (densityAnchor == null)
            {
                densityAnchor = GetComponent<DensityAnchor>();
            }
            if (weaponController != null && subscribedWeapon == null)
            {
                BindWeaponEvents(weaponController.CurrentWeapon);
            }
        }

        private void OnDisable()
        {
            if (playerController != null)
            {
                playerController.OnJumped -= HandlePlayerJumped;
                playerController.OnWallJumped -= HandlePlayerWallJumped;
            }

            if (weaponController != null)
            {
                weaponController.OnWeaponEquipped -= BindWeaponEvents;
            }

            UnbindWeaponEvents();
        }

        private void Update()
        {
            Vector2 velocity = GetVelocity();

            // 1. Flip SpriteRenderer based on aim angle (or horizontal velocity fallback) and mirror weapon pivot.
            Vector2 aimDirection = weaponController != null
                ? weaponController.AimDirection
                : (Mathf.Abs(velocity.x) > 0.1f ? new Vector2(Mathf.Sign(velocity.x), 0f) : Vector2.right);

            bool shouldFlip = aimDirection.x < 0f;
            spriteRenderer.flipX = shouldFlip;

            if (weaponPivot != null)
            {
                Vector3 pivotPos = weaponPivotBaseLocalPos;
                pivotPos.x = shouldFlip ? -Mathf.Abs(weaponPivotBaseLocalPos.x) : Mathf.Abs(weaponPivotBaseLocalPos.x);
                weaponPivot.localPosition = pivotPos;
            }

            // 2. Slide input handling
            if (PollSlidePressed() && isGroundedBoxCast && Mathf.Abs(velocity.x) >= minSlideSpeed && !isSliding)
            {
                BeginSlide();
            }

            if (isSliding)
            {
                slideTimer -= Time.deltaTime;
                if (slideTimer <= 0f || !isGroundedBoxCast)
                {
                    isSliding = false;
                }
            }

            // 3. Density Anchor activation trigger
            bool anchorActiveNow = densityAnchor != null && densityAnchor.IsActive;
            if (anchorActiveNow && !wasAnchorActive)
            {
                animator.SetTrigger(DensityDropTrigger);
            }
            wasAnchorActive = anchorActiveNow;

            // 4. Push continuous Animator parameters
            animator.SetFloat(SpeedHash, Mathf.Abs(velocity.x));
            animator.SetFloat(VerticalVelocityHash, velocity.y);
            animator.SetBool(IsGroundedHash, isGroundedBoxCast);
            animator.SetBool(
                IsWallSlidingHash,
                playerController != null && playerController.CurrentState == PlayerMovementState.WallSliding
            );
            animator.SetBool(IsSlidingHash, isSliding);
            animator.SetBool(IsClimbingHash, isClimbing);
            animator.SetBool(IsGrapplingHash, isGrappling);

            // 5. Footstep dust silhouettes on Run cycle frames 2 and 5
            TickFootstepDustFallback(velocity);
        }

        private void FixedUpdate()
        {
            isGroundedBoxCast = PerformGroundBoxCast();
            Vector2 velocity = GetVelocity();

            if (!isGroundedBoxCast && velocity.y < 0f)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, -velocity.y);
            }

            // High-fall landing + Roll input -> Impact Roll trigger
            if (isGroundedBoxCast && !wasGroundedLastFixed)
            {
                if (peakFallSpeed >= highFallRollThreshold && PollRollHeld())
                {
                    animator.SetTrigger(RollTrigger);
                }

                peakFallSpeed = 0f;
            }

            wasGroundedLastFixed = isGroundedBoxCast;
        }

        public void TriggerVault()
        {
            animator.SetTrigger(VaultTrigger);
        }

        public void SetLedgeClimbing(bool climbing)
        {
            isClimbing = climbing;
            animator.SetBool(IsClimbingHash, isClimbing);
        }

        public void SetGrappling(bool grappling)
        {
            isGrappling = grappling;
            animator.SetBool(IsGrapplingHash, isGrappling);
        }

        public void TriggerHurt()
        {
            animator.SetTrigger(HurtTrigger);
        }

        /// <summary>
        /// Animation Event hook callable directly from Run_02 and Run_05 keyframes.
        /// Instantiates a small dust silhouette puff at the runner's feet.
        /// </summary>
        public void OnFootstepDustEvent()
        {
            SpawnFootstepDust();
        }

        private void BeginSlide()
        {
            isSliding = true;
            slideTimer = slideDuration;
            animator.SetBool(IsSlidingHash, true);
            SpawnFootstepDust();
        }

        private void HandlePlayerJumped()
        {
            isSliding = false;
            animator.SetTrigger(JumpTrigger);
            SpawnFootstepDust();
        }

        private void HandlePlayerWallJumped(int _)
        {
            animator.SetTrigger(WallKickTrigger);
            SpawnFootstepDust();
        }

        private void HandleWeaponFired(Vector2 _)
        {
            animator.SetTrigger(FireTrigger);
        }

        private void BindWeaponEvents(IWeapon weapon)
        {
            UnbindWeaponEvents();
            subscribedWeapon = weapon;
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnWeaponFired += HandleWeaponFired;
            }
        }

        private void UnbindWeaponEvents()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnWeaponFired -= HandleWeaponFired;
                subscribedWeapon = null;
            }
        }

        private bool PerformGroundBoxCast()
        {
            if (playerCollider == null)
            {
                return playerController != null && playerController.IsGrounded;
            }

            Bounds b = playerCollider.bounds;
            Vector2 size = new Vector2(b.size.x * 0.88f, 0.05f);
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.03f);

            int hits = Physics2D.BoxCastNonAlloc(origin, size, 0f, Vector2.down, groundCastBuffer, groundCheckDistance, groundLayerMask);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = groundCastBuffer[i].collider;
                if (col != null && col != playerCollider && !col.isTrigger && groundCastBuffer[i].normal.y >= 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        private void TickFootstepDustFallback(Vector2 velocity)
        {
            float absSpeed = Mathf.Abs(velocity.x);
            if (!isGroundedBoxCast || isSliding || absSpeed < 1.2f)
            {
                runAnimClock = 0f;
                lastRunFrameIndex = -1;
                return;
            }

            runAnimClock += Time.deltaTime * runCycleFps * Mathf.Clamp(absSpeed / 7f, 0.6f, 1.6f);
            int frame1Based = (Mathf.FloorToInt(runAnimClock) % Mathf.Max(1, runFrameCount)) + 1;

            if (frame1Based != lastRunFrameIndex)
            {
                lastRunFrameIndex = frame1Based;
                if (frame1Based == 2 || frame1Based == 5)
                {
                    SpawnFootstepDust();
                }
            }
        }

        private void SpawnFootstepDust()
        {
            Vector3 spawnPos = feetAnchor != null
                ? feetAnchor.position
                : (playerCollider != null
                    ? new Vector3(playerCollider.bounds.center.x, playerCollider.bounds.min.y, transform.position.z)
                    : transform.position);

            if (footstepDustPrefab != null)
            {
                GameObject fx = Instantiate(footstepDustPrefab, spawnPos, Quaternion.identity);
                Destroy(fx, 1.2f);
                return;
            }

            // Runtime lightweight silhouette dust particle fallback if prefab is unassigned.
            GameObject puff = new GameObject("FootstepDustSilhouette");
            puff.transform.position = spawnPos;
            ParticleSystem ps = puff.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 1.6f;
            main.startSize = 0.14f;
            main.startColor = new Color(0.05f, 0.06f, 0.08f, 0.75f);
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 5) });

            ps.Play();
        }

        private bool PollSlidePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.LeftControl))
            {
                return true;
            }
#endif
            return false;
        }

        private bool PollRollHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.cKey.isPressed || kb.sKey.isPressed || kb.downArrowKey.isPressed))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
            {
                return true;
            }
#endif
            return false;
        }

        private Vector2 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return rb != null ? rb.linearVelocity : Vector2.zero;
#else
            return rb != null ? rb.velocity : Vector2.zero;
#endif
        }
    }
}
