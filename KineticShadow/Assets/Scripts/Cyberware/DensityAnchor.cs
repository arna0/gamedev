using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Implant 1: "Density Anchor".
    /// Active airborne ability: holding the activation key while airborne multiplies
    /// Rigidbody2D mass by 10x and gravityScale by 5x. Upon slamming into the ground,
    /// triggers Physics2D.OverlapCircle to launch all nearby Dynamic enemies and objects upward.
    /// </summary>
    public sealed class DensityAnchor : CyberwareImplant
    {
        [Header("Mass & Gravity Multipliers")]
        [Min(1f)]
        [SerializeField] private float massMultiplier = 10.0f;

        [Min(1f)]
        [SerializeField] private float gravityMultiplier = 5.0f;

        [Header("Ground Slam Shockwave (OverlapCircle)")]
        [Min(0.5f)]
        [SerializeField] private float slamRadius = 5.5f;

        [Min(1f)]
        [SerializeField] private float slamUpwardImpulse = 22.0f;

        [Min(0f)]
        [SerializeField] private float slamRadialImpulse = 10.0f;

        [Tooltip("Minimum downward impact speed required to detonate the shockwave.")]
        [Min(0.5f)]
        [SerializeField] private float minSlamImpactSpeed = 6.0f;

        [SerializeField] private LayerMask affectedLayers = ~0;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;
        [SerializeField] private KeyCode anchorKey = KeyCode.LeftShift;
        [SerializeField] private KeyCode alternateKey = KeyCode.S;

        private readonly Collider2D[] overlapBuffer = new Collider2D[24];

        private bool isAnchored;
        private bool externalHoldRequested;
        private float savedMass;
        private float savedGravityScale;
        private float peakFallSpeed;

        public override bool IsActive => isAnchored;

        /// <summary>Raised when a Density Anchor ground slam detonates (impactPoint, radius, affectedCount).</summary>
        public event Action<Vector2, float, int> OnAnchorSlam;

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
            DeactivateAnchor();
            if (Context.Player != null)
            {
                Context.Player.OnPlayerCollisionEnter2D -= HandlePlayerCollision;
            }
            base.OnUninstall();
        }

        public void SetAnchorHeld(bool held)
        {
            externalHoldRequested = held;
        }

        public override void TickUpdate(float deltaTime)
        {
            if (!IsInstalled || Context.Player == null || Context.Rigidbody == null)
            {
                return;
            }

            bool keyHeld = externalHoldRequested || (enableBuiltInInput && PollAnchorHeld());
            bool canAnchor = keyHeld && !Context.Player.IsGrounded && (Context.Dash == null || !Context.Dash.IsDashing);

            if (canAnchor && !isAnchored)
            {
                ActivateAnchor();
            }
            else if (!keyHeld && isAnchored)
            {
                DeactivateAnchor();
            }
        }

        public override void TickFixedUpdate(float fixedDeltaTime)
        {
            if (!isAnchored || Context.Rigidbody == null)
            {
                return;
            }

            Vector2 vel = GetVelocity();
            if (vel.y < 0f)
            {
                peakFallSpeed = Mathf.Max(peakFallSpeed, -vel.y);
            }
        }

        private void ActivateAnchor()
        {
            if (isAnchored || Context.Rigidbody == null)
            {
                return;
            }

            savedMass = Context.Rigidbody.mass;
            savedGravityScale = Context.Rigidbody.gravityScale;
            peakFallSpeed = 0f;

            Context.Rigidbody.mass = savedMass * massMultiplier;
            Context.Rigidbody.gravityScale = savedGravityScale * gravityMultiplier;
            isAnchored = true;
        }

        private void DeactivateAnchor()
        {
            if (!isAnchored)
            {
                return;
            }

            if (Context.Rigidbody != null)
            {
                Context.Rigidbody.mass = savedMass;
                Context.Rigidbody.gravityScale = savedGravityScale;
            }

            isAnchored = false;
            peakFallSpeed = 0f;
        }

        private void HandlePlayerCollision(Collision2D collision)
        {
            if (!isAnchored || collision == null || collision.contactCount == 0)
            {
                return;
            }

            ContactPoint2D contact = collision.GetContact(0);
            if (contact.normal.y < 0.5f)
            {
                return;
            }

            float impactSpeed = Mathf.Max(peakFallSpeed, collision.relativeVelocity.magnitude);
            DeactivateAnchor();

            if (impactSpeed >= minSlamImpactSpeed)
            {
                ExecuteSlamShockwave(contact.point);
            }
        }

        private void ExecuteSlamShockwave(Vector2 impactOrigin)
        {
            int hitCount = Physics2D.OverlapCircleNonAlloc(impactOrigin, slamRadius, overlapBuffer, affectedLayers);
            HashSet<Rigidbody2D> affectedBodies = new HashSet<Rigidbody2D>();

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                Rigidbody2D targetRb = col.attachedRigidbody;
                if (targetRb == null || targetRb == Context.Rigidbody || targetRb.bodyType != RigidbodyType2D.Dynamic)
                {
                    continue;
                }

                if (!affectedBodies.Add(targetRb))
                {
                    continue;
                }

                Vector2 toTarget = targetRb.worldCenterOfMass - impactOrigin;
                float distance = toTarget.magnitude;
                float falloff = 1f - Mathf.Clamp01(distance / slamRadius) * 0.5f;

                float horizontalDir = Mathf.Abs(toTarget.x) > 0.05f ? Mathf.Sign(toTarget.x) : 0f;
                Vector2 explosiveImpulse = new Vector2(
                    horizontalDir * slamRadialImpulse * falloff,
                    slamUpwardImpulse * falloff
                );

                targetRb.AddForce(explosiveImpulse, ForceMode2D.Impulse);
            }

            OnAnchorSlam?.Invoke(impactOrigin, slamRadius, affectedBodies.Count);
        }

        private bool PollAnchorHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKey(anchorKey) || Input.GetKey(alternateKey) || Input.GetKey(KeyCode.DownArrow))
            {
                return true;
            }
#endif
            return false;
        }

        private Vector2 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return Context.Rigidbody.linearVelocity;
#else
            return Context.Rigidbody.velocity;
#endif
        }
    }
}
