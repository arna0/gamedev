using System;
using UnityEngine;
using KineticShadow.Combat;

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Implant 2: "Momentum Capacitor".
    /// Passive ability: absorbs kinetic energy (incoming velocity magnitude) from hard falls
    /// or blocked high-velocity projectiles, then discharges the stored energy as bonus
    /// ForceMode2D.Impulse on the player's next Jump or Dash before resetting to zero.
    /// </summary>
    public sealed class MomentumCapacitor : CyberwareImplant
    {
        [Header("Kinetic Energy Storage")]
        [Tooltip("Minimum fall impact speed that charges the capacitor (fall damage threshold).")]
        [Min(1f)]
        [SerializeField] private float fallChargeThreshold = 10.0f;

        [Tooltip("Minimum incoming projectile speed required to charge the capacitor on block/collision.")]
        [Min(1f)]
        [SerializeField] private float projectileChargeThreshold = 8.0f;

        [Tooltip("Fraction of incoming velocity magnitude converted into stored impulse energy.")]
        [Range(0.1f, 2f)]
        [SerializeField] private float chargeEfficiency = 0.75f;

        [Tooltip("Maximum bonus impulse energy the capacitor can store.")]
        [Min(1f)]
        [SerializeField] private float maxStoredEnergy = 18.0f;

        [Header("Discharge Scaling")]
        [Tooltip("Multiplier applied to stored energy when discharged on a Jump.")]
        [Min(0.1f)]
        [SerializeField] private float jumpDischargeMultiplier = 0.85f;

        [Tooltip("Multiplier applied to stored energy when discharged on a Dash.")]
        [Min(0.1f)]
        [SerializeField] private float dashDischargeMultiplier = 1.0f;

        private float storedEnergy;

        public override bool IsActive => storedEnergy > 0.01f;
        public float StoredEnergy => storedEnergy;
        public float MaxStoredEnergy => maxStoredEnergy;
        public float ChargeNormalized => maxStoredEnergy > 0f ? Mathf.Clamp01(storedEnergy / maxStoredEnergy) : 0f;

        public event Action<float, float> OnEnergyStored;
        public event Action<float, Vector2> OnEnergyDischarged;

        public override void OnInstall(ImplantContext context)
        {
            base.OnInstall(context);

            if (Context.Player != null)
            {
                Context.Player.OnPlayerCollisionEnter2D += HandlePlayerCollision;
                Context.Player.OnJumped += HandlePlayerGroundJump;
                Context.Player.OnWallJumped += HandlePlayerWallJump;
            }

            if (Context.Dash != null)
            {
                Context.Dash.OnDash += HandlePlayerDash;
            }
        }

        public override void OnUninstall()
        {
            if (Context.Player != null)
            {
                Context.Player.OnPlayerCollisionEnter2D -= HandlePlayerCollision;
                Context.Player.OnJumped -= HandlePlayerGroundJump;
                Context.Player.OnWallJumped -= HandlePlayerWallJump;
            }

            if (Context.Dash != null)
            {
                Context.Dash.OnDash -= HandlePlayerDash;
            }

            storedEnergy = 0f;
            base.OnUninstall();
        }

        /// <summary>
        /// Explicitly feeds incoming kinetic velocity magnitude into the capacitor
        /// (callable by parry/block mechanics or automated test harnesses).
        /// </summary>
        public void AbsorbKineticEnergy(float incomingVelocityMagnitude)
        {
            if (incomingVelocityMagnitude <= 0f)
            {
                return;
            }

            float addedEnergy = incomingVelocityMagnitude * chargeEfficiency;
            storedEnergy = Mathf.Min(maxStoredEnergy, storedEnergy + addedEnergy);
            OnEnergyStored?.Invoke(addedEnergy, storedEnergy);
        }

        private void HandlePlayerCollision(Collision2D collision)
        {
            if (collision == null)
            {
                return;
            }

            float relativeSpeed = collision.relativeVelocity.magnitude;

            // Case 1: Blocked / impacted by a high-velocity Projectile
            Projectile projectile = collision.collider != null
                ? collision.collider.GetComponentInParent<Projectile>()
                : null;

            if (projectile != null && relativeSpeed >= projectileChargeThreshold)
            {
                AbsorbKineticEnergy(relativeSpeed);
                return;
            }

            // Case 2: Heavy fall impact onto a surface (fall damage velocity threshold)
            if (collision.contactCount > 0 && collision.GetContact(0).normal.y >= 0.5f && relativeSpeed >= fallChargeThreshold)
            {
                AbsorbKineticEnergy(relativeSpeed);
            }
        }

        private void HandlePlayerGroundJump()
        {
            DischargeInDirection(Vector2.up, jumpDischargeMultiplier);
        }

        private void HandlePlayerWallJump(int wallNormalX)
        {
            Vector2 dir = new Vector2(wallNormalX * 0.65f, 1f).normalized;
            DischargeInDirection(dir, jumpDischargeMultiplier);
        }

        private void HandlePlayerDash(Vector2 dashDirection)
        {
            Vector2 dir = dashDirection.sqrMagnitude > 0.001f ? dashDirection.normalized : Vector2.right;
            DischargeInDirection(dir, dashDischargeMultiplier);
        }

        private void DischargeInDirection(Vector2 direction, float multiplier)
        {
            if (storedEnergy <= 0.01f || Context.Rigidbody == null)
            {
                return;
            }

            float bonusImpulse = storedEnergy * multiplier;
            storedEnergy = 0f;

            Context.Rigidbody.AddForce(direction * bonusImpulse, ForceMode2D.Impulse);
            OnEnergyDischarged?.Invoke(bonusImpulse, direction);
        }
    }
}
