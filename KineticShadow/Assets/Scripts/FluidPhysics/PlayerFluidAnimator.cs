using UnityEngine;

namespace KineticShadow.FluidPhysics
{
    /// <summary>
    /// Vector-inspired fluid BlendTree animation driver.
    /// Continuously maps Rigidbody2D velocity (X and Y) through Mathf.Lerp procedural smoothing
    /// into 1D Blend Tree parameters (Speed: Idle -> Walk -> Jog -> Sprint; VerticalVelocity:
    /// Ascent -> Apex -> Fall) and smoothly blends an upper-body Recoil layer over running legs.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(PlayerKineticBody))]
    public sealed class PlayerFluidAnimator : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsSlidingHash = Animator.StringToHash("IsSliding");
        private static readonly int RecoilTriggerHash = Animator.StringToHash("Recoil");

        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform weaponPivot;

        [Header("1D BlendTree Normalization (Idle -> Walk -> Jog -> Sprint)")]
        [Tooltip("Horizontal speed mapped to Speed = 1.0 in the Blend Tree (or leave unnormalized if Blend Tree thresholds use raw m/s).")]
        [SerializeField] private bool normalizeSpeedToMaxSpeed = false;

        [Header("Procedural Smoothing (Mathf.Lerp)")]
        [Tooltip("Smoothing rate for horizontal Speed sent to the Animator Blend Tree.")]
        [Min(1f)]
        [SerializeField] private float speedSmoothRate = 12.0f;

        [Tooltip("Smoothing rate for VerticalVelocity sent to the Jump/Apex/Fall Blend Tree.")]
        [Min(1f)]
        [SerializeField] private float verticalSmoothRate = 16.0f;

        [Header("Upper-Body Recoil Layer Blending")]
        [Tooltip("Animator layer index configured as Additive or Upper-Body Mask for gunshot recoil.")]
        [SerializeField] private int recoilLayerIndex = 1;

        [Tooltip("How rapidly the Recoil layer weight decays back to 0 after a shot.")]
        [Min(1f)]
        [SerializeField] private float recoilWeightDecayRate = 7.5f;

        private Animator animator;
        private PlayerKineticBody kineticBody;

        private float smoothedSpeed;
        private float smoothedVerticalVelocity;
        private float currentRecoilLayerWeight;
        private Vector3 weaponPivotBaseLocalPos;

        public float SmoothedSpeed => smoothedSpeed;
        public float SmoothedVerticalVelocity => smoothedVerticalVelocity;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            kineticBody = GetComponent<PlayerKineticBody>();

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (weaponPivot != null)
            {
                weaponPivotBaseLocalPos = weaponPivot.localPosition;
            }
        }

        private void Update()
        {
            Vector2 velocity = kineticBody.Velocity;

            // 1. Horizontal Speed -> 1D Blend Tree (Idle -> Walk -> Jog -> Sprint)
            float rawSpeed = Mathf.Abs(velocity.x);
            if (normalizeSpeedToMaxSpeed && kineticBody.MaxSpeed > 0.01f)
            {
                rawSpeed = Mathf.Clamp01(rawSpeed / kineticBody.MaxSpeed);
            }

            float dt = Time.unscaledDeltaTime;
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, rawSpeed, Mathf.Clamp01(dt * speedSmoothRate));

            // 2. Vertical Dynamics -> Smooth Ascent / Apex / Fall Blend Tree
            smoothedVerticalVelocity = Mathf.Lerp(
                smoothedVerticalVelocity,
                velocity.y,
                Mathf.Clamp01(dt * verticalSmoothRate)
            );

            animator.SetFloat(SpeedHash, smoothedSpeed);
            animator.SetFloat(VerticalVelocityHash, smoothedVerticalVelocity);
            animator.SetBool(IsGroundedHash, kineticBody.IsGrounded);
            animator.SetBool(IsSlidingHash, kineticBody.IsSliding);

            // 3. Smoothly decay Recoil upper-body layer weight so legs keep running uninterrupted
            if (recoilLayerIndex >= 0 && recoilLayerIndex < animator.layerCount)
            {
                currentRecoilLayerWeight = Mathf.Lerp(
                    currentRecoilLayerWeight,
                    0f,
                    Mathf.Clamp01(dt * recoilWeightDecayRate)
                );

                if (currentRecoilLayerWeight < 0.005f)
                {
                    currentRecoilLayerWeight = 0f;
                }

                animator.SetLayerWeight(recoilLayerIndex, currentRecoilLayerWeight);
            }
        }

        /// <summary>
        /// Aligns SpriteRenderer facing and mirrors weapon pivot X cleanly from aim direction.
        /// </summary>
        public void SetAimFacing(Vector2 aimDirection)
        {
            if (Mathf.Abs(aimDirection.x) < 0.02f)
            {
                return;
            }

            bool faceLeft = aimDirection.x < 0f;
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = faceLeft;
            }

            if (weaponPivot != null)
            {
                Vector3 pos = weaponPivotBaseLocalPos;
                pos.x = faceLeft ? -Mathf.Abs(weaponPivotBaseLocalPos.x) : Mathf.Abs(weaponPivotBaseLocalPos.x);
                weaponPivot.localPosition = pos;
            }
        }

        /// <summary>
        /// Triggers the upper-body Recoil animation layer so the torso snaps back while the
        /// base Blend Tree keeps the legs smoothly running.
        /// </summary>
        public void TriggerRecoilAnimation(float layerWeight = 1.0f)
        {
            if (animator == null)
            {
                return;
            }

            currentRecoilLayerWeight = Mathf.Clamp01(layerWeight);

            if (recoilLayerIndex >= 0 && recoilLayerIndex < animator.layerCount)
            {
                animator.SetLayerWeight(recoilLayerIndex, currentRecoilLayerWeight);
            }

            animator.SetTrigger(RecoilTriggerHash);
        }
    }
}
