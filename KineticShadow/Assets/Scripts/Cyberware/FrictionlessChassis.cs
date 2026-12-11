using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Implant 3: "Frictionless Chassis".
    /// Toggle ability: sets the Player's PhysicsMaterial2D friction to absolute 0, raises
    /// bounciness (restitution) near elastic, and lowers drag so the operative turns into
    /// a lethal bouncing kinetic projectile.
    /// </summary>
    public sealed class FrictionlessChassis : CyberwareImplant
    {
        [Header("Physical Constant Overrides")]
        [Tooltip("Restitution (bounciness) applied to the Player's PhysicsMaterial2D while active.")]
        [Range(0.1f, 1f)]
        [SerializeField] private float activeBounciness = 0.95f;

        [Tooltip("Reduced linear drag while chassis is frictionless to preserve ricochet speed.")]
        [Min(0f)]
        [SerializeField] private float activeLinearDrag = 0.03f;

        [Header("Lethal Bouncing Projectile Ram")]
        [Tooltip("Minimum speed required to impart bonus ramming knockback to Dynamic targets on collision.")]
        [Min(1f)]
        [SerializeField] private float lethalImpactSpeedThreshold = 8.0f;

        [Min(0.1f)]
        [SerializeField] private float ramKnockbackMultiplier = 1.35f;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F;

        private bool isToggledOn;
        private float savedFrictionMultiplier = 1f;
        private float savedRestitution;
        private float savedBaseLinearDrag = 0.35f;

        public override bool IsActive => isToggledOn;

        public event Action<bool> OnChassisToggled;

        public override void OnInstall(ImplantContext context)
        {
            base.OnInstall(context);
            if (Context.Player != null)
            {
                Context.Player.OnPlayerCollisionEnter2D += HandlePlayerCollision;
            }
        }

        public override void OnUninstall()
        {
            SetChassisActive(false);
            if (Context.Player != null)
            {
                Context.Player.OnPlayerCollisionEnter2D -= HandlePlayerCollision;
            }
            base.OnUninstall();
        }

        public override void TickUpdate(float deltaTime)
        {
            if (!IsInstalled || !enableBuiltInInput)
            {
                return;
            }

            if (PollTogglePressed())
            {
                Toggle();
            }
        }

        public void Toggle()
        {
            SetChassisActive(!isToggledOn);
        }

        public void SetChassisActive(bool active)
        {
            if (isToggledOn == active || Context.Player == null)
            {
                return;
            }

            if (active)
            {
                savedFrictionMultiplier = Context.Player.FrictionMultiplier;
                savedRestitution = Context.Player.RestitutionOverride;
                savedBaseLinearDrag = Context.Player.BaseLinearDrag;

                Context.Player.FrictionMultiplier = 0f;
                Context.Player.RestitutionOverride = activeBounciness;
                Context.Player.BaseLinearDrag = activeLinearDrag;
            }
            else
            {
                Context.Player.FrictionMultiplier = savedFrictionMultiplier;
                Context.Player.RestitutionOverride = savedRestitution;
                Context.Player.BaseLinearDrag = savedBaseLinearDrag;
            }

            isToggledOn = active;
            OnChassisToggled?.Invoke(isToggledOn);
        }

        private void HandlePlayerCollision(Collision2D collision)
        {
            if (!isToggledOn || collision == null || collision.rigidbody == null)
            {
                return;
            }

            Rigidbody2D targetRb = collision.rigidbody;
            if (targetRb.bodyType != RigidbodyType2D.Dynamic || Context.Rigidbody == null)
            {
                return;
            }

            float impactSpeed = collision.relativeVelocity.magnitude;
            if (impactSpeed < lethalImpactSpeedThreshold)
            {
                return;
            }

            Vector2 contactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : targetRb.position;

            Vector2 ramDirection = (targetRb.worldCenterOfMass - Context.Rigidbody.worldCenterOfMass).normalized;
            Vector2 impulse = ramDirection * (impactSpeed * Context.Rigidbody.mass * ramKnockbackMultiplier);
            targetRb.AddForceAtPosition(impulse, contactPoint, ForceMode2D.Impulse);
        }

        private bool PollTogglePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.fKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(toggleKey))
            {
                return true;
            }
#endif
            return false;
        }
    }
}
