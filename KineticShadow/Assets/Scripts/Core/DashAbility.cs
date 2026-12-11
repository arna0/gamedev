using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Core
{
    /// <summary>
    /// Modular physics-based horizontal Dash ability for KINETIC SHADOW.
    /// Zeroes current velocity, applies a massive horizontal ForceMode2D.Impulse,
    /// enforces cooldown, and exposes the OnDash event hook for neon visual trails.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PlayerController))]
    public sealed class DashAbility : MonoBehaviour
    {
        [Header("Physics Dash Parameters")]
        [Tooltip("Horizontal impulse applied after zeroing current velocity.")]
        [Min(1f)]
        [SerializeField] private float dashImpulse = 26.0f;

        [Tooltip("Duration (seconds) the player remains in the Dashing state with suppressed gravity.")]
        [Min(0.03f)]
        [SerializeField] private float dashDuration = 0.16f;

        [Tooltip("Brief cooldown (seconds) before the next dash can trigger.")]
        [Min(0.05f)]
        [SerializeField] private float dashCooldown = 0.75f;

        [Tooltip("Gravity scale applied during the dash window (restores original gravityScale afterward).")]
        [SerializeField] private float dashGravityScale = 0.0f;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;

        private Rigidbody2D rb;
        private PlayerController playerController;

        private Coroutine activeDashCoroutine;
        private float cooldownTimer;
        private float savedGravityScale;
        private bool hasSavedGravity;

        public bool IsDashing { get; private set; }
        public bool IsOnCooldown => cooldownTimer > 0f;
        public float CooldownRemaining => Mathf.Max(0f, cooldownTimer);
        public float CooldownNormalized => dashCooldown > 0f ? Mathf.Clamp01(cooldownTimer / dashCooldown) : 0f;

        /// <summary>
        /// Event hook invoked when the dash triggers, passing the normalized horizontal dash direction.
        /// Visual trail controllers subscribe here without coupling physics to rendering.
        /// </summary>
        public event Action<Vector2> OnDash;

        /// <summary>Event hook invoked when the active dash window concludes.</summary>
        public event Action OnDashEnded;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            playerController = GetComponent<PlayerController>();
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
            {
                cooldownTimer = Mathf.Max(0f, cooldownTimer - Time.deltaTime);
            }

            if (enableBuiltInInput && PollDashInput())
            {
                TryDash();
            }
        }

        private void OnDisable()
        {
            if (activeDashCoroutine != null)
            {
                StopCoroutine(activeDashCoroutine);
                activeDashCoroutine = null;
            }

            RestoreGravityIfNeeded();

            if (IsDashing)
            {
                IsDashing = false;
                if (playerController != null)
                {
                    playerController.NotifyDashEnded();
                }
            }
        }

        /// <summary>
        /// Attempts to execute a physics-based horizontal dash in the facing (or wall-away) direction.
        /// Returns true if the dash fired.
        /// </summary>
        public bool TryDash(int? directionOverride = null)
        {
            if (IsDashing || IsOnCooldown || rb == null || playerController == null)
            {
                return false;
            }

            int dirX;
            if (directionOverride.HasValue && directionOverride.Value != 0)
            {
                dirX = directionOverride.Value > 0 ? 1 : -1;
            }
            else if (playerController.CurrentState == PlayerMovementState.WallSliding && playerController.WallNormalX != 0)
            {
                dirX = playerController.WallNormalX;
            }
            else
            {
                dirX = playerController.FacingDirection != 0 ? playerController.FacingDirection : 1;
            }

            Vector2 dashDirection = new Vector2(dirX, 0f);
            activeDashCoroutine = StartCoroutine(DashRoutine(dashDirection));
            return true;
        }

        private IEnumerator DashRoutine(Vector2 dashDirection)
        {
            IsDashing = true;
            cooldownTimer = dashCooldown;

            savedGravityScale = rb.gravityScale;
            hasSavedGravity = true;
            rb.gravityScale = dashGravityScale;

            playerController.NotifyDashStarted();

            // CRITICAL: Zero out current velocity, then apply a massive horizontal impulse force.
            SetVelocity(Vector2.zero);
            rb.AddForce(dashDirection * dashImpulse, ForceMode2D.Impulse);

            OnDash?.Invoke(dashDirection);

            yield return new WaitForSeconds(dashDuration);

            RestoreGravityIfNeeded();
            IsDashing = false;
            activeDashCoroutine = null;

            playerController.NotifyDashEnded();
            OnDashEnded?.Invoke();
        }

        private void RestoreGravityIfNeeded()
        {
            if (hasSavedGravity && rb != null)
            {
                rb.gravityScale = savedGravityScale;
            }

            hasSavedGravity = false;
        }

        private bool PollDashInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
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
