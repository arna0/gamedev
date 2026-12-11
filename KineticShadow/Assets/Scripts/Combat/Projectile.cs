using System;
using UnityEngine;

namespace KineticShadow.Combat
{
    /// <summary>
    /// Dynamic 2D physics projectile. Caches pre-impact FixedUpdate velocity so collisions
    /// apply accurate momentum-scaled knockback via Rigidbody2D.AddForceAtPosition.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Projectile : MonoBehaviour
    {
        [Header("Lifetime & Knockback")]
        [Min(0.1f)]
        [SerializeField] private float maxLifetime = 4.0f;

        [Tooltip("Multiplier applied to (mass * velocity) when transferring knockback impulse.")]
        [Min(0.05f)]
        [SerializeField] private float knockbackMultiplier = 1.0f;

        [SerializeField] private bool destroyOnImpact = true;

        private Rigidbody2D rb;
        private Collider2D projectileCollider;
        private Action<Projectile, Collision2D> impactCallback;

        private Vector2 cachedFixedVelocity;
        private bool hasImpacted;

        public Rigidbody2D Rigidbody => rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            projectileCollider = GetComponent<Collider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void FixedUpdate()
        {
            cachedFixedVelocity = GetVelocity();
        }

        /// <summary>
        /// Configures physical mass, gravity, owner collision exclusion, and launches
        /// the projectile using a physics impulse.
        /// </summary>
        public void Launch(
            Vector2 direction,
            float speed,
            float mass,
            float gravityScale,
            float impactKnockbackScale,
            Collider2D ownerCollider,
            Action<Projectile, Collision2D> onImpact = null)
        {
            Vector2 normalizedDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

            rb.mass = Mathf.Max(0.01f, mass);
            rb.gravityScale = gravityScale;
            knockbackMultiplier = Mathf.Max(0.05f, impactKnockbackScale);
            impactCallback = onImpact;
            hasImpacted = false;

            if (ownerCollider != null && projectileCollider != null)
            {
                Physics2D.IgnoreCollision(projectileCollider, ownerCollider, true);
            }

            transform.right = normalizedDir;

            SetVelocity(Vector2.zero);
            rb.AddForce(normalizedDir * (speed * rb.mass), ForceMode2D.Impulse);
            cachedFixedVelocity = normalizedDir * speed;

            Destroy(gameObject, maxLifetime);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (hasImpacted)
            {
                return;
            }

            hasImpacted = true;

            Vector2 contactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : rb.position;

            ApplyPhysicalKnockback(collision.rigidbody, contactPoint);

            impactCallback?.Invoke(this, collision);

            if (destroyOnImpact)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyPhysicalKnockback(Rigidbody2D targetBody, Vector2 contactPoint)
        {
            if (targetBody == null || targetBody.bodyType != RigidbodyType2D.Dynamic)
            {
                return;
            }

            Vector2 impactVelocity = cachedFixedVelocity.sqrMagnitude > 0.001f
                ? cachedFixedVelocity
                : GetVelocity();

            // Momentum transfer: J = m * v * knockbackMultiplier applied at the exact contact point.
            Vector2 knockbackImpulse = impactVelocity * (rb.mass * knockbackMultiplier);
            targetBody.AddForceAtPosition(knockbackImpulse, contactPoint, ForceMode2D.Impulse);
        }

        private Vector2 GetVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return rb != null ? rb.linearVelocity : Vector2.zero;
#else
            return rb != null ? rb.velocity : Vector2.zero;
#endif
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
