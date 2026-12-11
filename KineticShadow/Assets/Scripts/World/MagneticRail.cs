using System;
using System.Collections.Generic;
using UnityEngine;
using KineticShadow.Core;
using KineticShadow.Cyberware;

namespace KineticShadow.World
{
    /// <summary>
    /// Interactive electromagnetic rail. When the Player mounts the rail, gravity is disabled,
    /// Y-axis velocity is locked to zero, and extreme horizontal force propels them down the track.
    /// Activating the Density Anchor implant while riding causes an explosive derailment blast.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class MagneticRail : MonoBehaviour
    {
        [Header("Rail Propulsion")]
        [Tooltip("+1 accelerates right, -1 accelerates left (or auto-uses incoming horizontal direction if 0).")]
        [Range(-1, 1)]
        [SerializeField] private int railDirectionSign = 1;

        [Tooltip("Extreme horizontal ForceMode2D.Force applied continuously while locked onto the rail.")]
        [Min(10f)]
        [SerializeField] private float horizontalPropulsionForce = 120.0f;

        [Tooltip("Maximum horizontal speed attainable on the magnetic rail.")]
        [Min(5f)]
        [SerializeField] private float maxRailSpeed = 28.0f;

        [Tooltip("Vertical offset above the rail collider top edge where the player rides.")]
        [SerializeField] private float rideOffsetY = 0.55f;

        [Tooltip("Brief cooldown after dismounting so the player does not immediately snap back onto the rail.")]
        [Min(0.05f)]
        [SerializeField] private float remountCooldown = 0.3f;

        [Header("Density Anchor Explosive Derailment")]
        [Min(1f)]
        [SerializeField] private float derailDownwardImpulse = 26.0f;

        [Min(0f)]
        [SerializeField] private float derailForwardImpulse = 10.0f;

        [Min(1f)]
        [SerializeField] private float derailBlastRadius = 6.5f;

        [Min(1f)]
        [SerializeField] private float derailBlastImpulse = 24.0f;

        [SerializeField] private LayerMask blastAffectedLayers = ~0;

        private readonly Collider2D[] blastBuffer = new Collider2D[24];

        private Collider2D railCollider;
        private PlayerController ridingPlayer;
        private Rigidbody2D ridingRb;
        private DensityAnchor ridingAnchor;

        private float savedGravityScale = 1f;
        private int activeDirection = 1;
        private float remountLockUntilTime;

        public bool HasRider => ridingPlayer != null;

        public event Action<PlayerController> OnRailMounted;
        public event Action<PlayerController> OnRailDismounted;
        public event Action<Vector2, float> OnExplosiveDerail;

        private void Awake()
        {
            railCollider = GetComponent<Collider2D>();
        }

        private void OnDisable()
        {
            if (ridingPlayer != null)
            {
                DismountPlayer();
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null || collision.collider == null)
            {
                return;
            }

            TryMountCollider(collision.collider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryMountCollider(other);
        }

        private void FixedUpdate()
        {
            if (ridingPlayer == null || ridingRb == null)
            {
                return;
            }

            // 1. Check Density Anchor activation while on the rail -> explosive derailment!
            if (ridingAnchor != null && ridingAnchor.IsActive)
            {
                ExplosiveDerail();
                return;
            }

            // 2. Check if rider has exited horizontal rail span
            Bounds railBounds = railCollider.bounds;
            if (ridingRb.position.x < railBounds.min.x - 0.15f || ridingRb.position.x > railBounds.max.x + 0.15f)
            {
                DismountPlayer();
                return;
            }

            // 3. Enforce zero gravity, lock Y-axis velocity to 0, and apply extreme horizontal force
            ridingRb.gravityScale = 0f;

            Vector2 vel = GetVelocity(ridingRb);
            vel.y = 0f;
            SetVelocity(ridingRb, vel);

            if (Mathf.Sign(vel.x) != activeDirection || Mathf.Abs(vel.x) < maxRailSpeed)
            {
                ridingRb.AddForce(Vector2.right * (activeDirection * horizontalPropulsionForce), ForceMode2D.Force);
            }
        }

        private void TryMountCollider(Collider2D col)
        {
            if (ridingPlayer != null || Time.time < remountLockUntilTime || col == null)
            {
                return;
            }

            PlayerController player = col.GetComponentInParent<PlayerController>();
            if (player == null || player.Rigidbody == null)
            {
                return;
            }

            // Ensure the player is approaching from above or level with the rail
            Bounds railBounds = railCollider.bounds;
            if (player.Rigidbody.position.y < railBounds.min.y - 0.1f)
            {
                return;
            }

            MountPlayer(player);
        }

        private void MountPlayer(PlayerController player)
        {
            ridingPlayer = player;
            ridingRb = player.Rigidbody;

            ImplantManager manager = player.GetComponent<ImplantManager>();
            ridingAnchor = manager != null ? manager.GetImplant<DensityAnchor>() : player.GetComponent<DensityAnchor>();

            savedGravityScale = ridingRb.gravityScale;
            ridingRb.gravityScale = 0f;

            Vector2 vel = GetVelocity(ridingRb);
            if (railDirectionSign != 0)
            {
                activeDirection = railDirectionSign;
            }
            else
            {
                activeDirection = Mathf.Abs(vel.x) > 0.2f ? (int)Mathf.Sign(vel.x) : player.FacingDirection;
            }

            // Lock Y velocity immediately and align gently onto rail plane
            vel.y = 0f;
            SetVelocity(ridingRb, vel);

            Vector2 snappedPos = ridingRb.position;
            snappedPos.y = railCollider.bounds.max.y + rideOffsetY;
            ridingRb.position = snappedPos;

            ridingPlayer.OnJumped += HandleRiderJumped;
            OnRailMounted?.Invoke(ridingPlayer);
        }

        private void HandleRiderJumped()
        {
            DismountPlayer();
        }

        private void DismountPlayer()
        {
            if (ridingPlayer == null)
            {
                return;
            }

            PlayerController previous = ridingPlayer;
            previous.OnJumped -= HandleRiderJumped;

            if (ridingRb != null)
            {
                ridingRb.gravityScale = savedGravityScale;
            }

            ridingPlayer = null;
            ridingRb = null;
            ridingAnchor = null;
            remountLockUntilTime = Time.time + remountCooldown;

            OnRailDismounted?.Invoke(previous);
        }

        private void ExplosiveDerail()
        {
            Vector2 blastCenter = ridingRb.position;
            Rigidbody2D playerBody = ridingRb;
            int dir = activeDirection;

            DismountPlayer();

            // Launch player explosively off the rail downward/forward
            Vector2 derailImpulse = new Vector2(dir * derailForwardImpulse, -derailDownwardImpulse);
            playerBody.AddForce(derailImpulse, ForceMode2D.Impulse);

            // Detonate surrounding dynamic bodies within derailBlastRadius
            int count = Physics2D.OverlapCircleNonAlloc(blastCenter, derailBlastRadius, blastBuffer, blastAffectedLayers);
            HashSet<Rigidbody2D> hitBodies = new HashSet<Rigidbody2D>();

            for (int i = 0; i < count; i++)
            {
                Collider2D col = blastBuffer[i];
                if (col == null)
                {
                    continue;
                }

                Rigidbody2D targetRb = col.attachedRigidbody;
                if (targetRb == null || targetRb == playerBody || targetRb.bodyType != RigidbodyType2D.Dynamic)
                {
                    continue;
                }

                if (!hitBodies.Add(targetRb))
                {
                    continue;
                }

                Vector2 away = targetRb.worldCenterOfMass - blastCenter;
                float dist = Mathf.Max(0.25f, away.magnitude);
                float falloff = 1f - Mathf.Clamp01(dist / derailBlastRadius) * 0.5f;
                Vector2 push = (away.normalized + Vector2.up * 0.5f).normalized * (derailBlastImpulse * falloff);
                targetRb.AddForce(push, ForceMode2D.Impulse);
            }

            OnExplosiveDerail?.Invoke(blastCenter, derailBlastRadius);
        }

        private static Vector2 GetVelocity(Rigidbody2D body)
        {
#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }

        private static void SetVelocity(Rigidbody2D body, Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = velocity;
#else
            body.velocity = velocity;
#endif
        }
    }
}
