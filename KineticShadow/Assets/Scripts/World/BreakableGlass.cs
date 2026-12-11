using System;
using UnityEngine;
using KineticShadow.Combat;
using KineticShadow.Core;

namespace KineticShadow.World
{
    /// <summary>
    /// Physical breakable glass obstacle. Evaluates incoming kinetic energy (mass * velocity^2)
    /// from the Player or a Projectile. If energy exceeds shatterThreshold, disables the wall's
    /// Collider2D, restores the colliding body's pre-impact velocity so momentum is never lost,
    /// and spawns dynamic Rigidbody2D glass shards bursting along the impact vector.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class BreakableGlass : MonoBehaviour
    {
        [Header("Shatter Physics")]
        [Tooltip("Minimum kinetic energy (mass * velocity^2) required to shatter this barrier.")]
        [Min(1f)]
        [SerializeField] private float shatterThreshold = 140.0f;

        [Tooltip("Fraction of pre-impact velocity preserved when bursting through (1.0 = zero momentum loss).")]
        [Range(0.5f, 1f)]
        [SerializeField] private float momentumRetention = 1.0f;

        [Header("Dynamic Glass Shards")]
        [Tooltip("Optional Rigidbody2D shard prefab. If unassigned, runtime physical shards are generated automatically.")]
        [SerializeField] private Rigidbody2D shardPrefab;

        [Range(4, 32)]
        [SerializeField] private int shardCount = 12;

        [Min(0.5f)]
        [SerializeField] private float shardBurstImpulse = 9.0f;

        [Min(0.5f)]
        [SerializeField] private float shardLifetime = 3.0f;

        [SerializeField] private Color shardColor = new Color(0.78f, 0.94f, 1f, 0.85f);

        private Collider2D wallCollider;
        private Renderer[] wallRenderers;
        private bool isShattered;

        public bool IsShattered => isShattered;

        /// <summary>Raised on shatter (impactPoint, impactDirection, kineticEnergy).</summary>
        public event Action<Vector2, Vector2, float> OnGlassShattered;

        private void Awake()
        {
            wallCollider = GetComponent<Collider2D>();
            wallRenderers = GetComponentsInChildren<Renderer>(true);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isShattered || collision == null || collision.rigidbody == null)
            {
                return;
            }

            Rigidbody2D incomingRb = collision.rigidbody;
            bool isEligibleBreaker = incomingRb.GetComponent<PlayerController>() != null
                                  || incomingRb.GetComponent<Projectile>() != null;

            if (!isEligibleBreaker)
            {
                return;
            }

            // Box2D reports relativeVelocity as (other - this) or pre-resolution impact magnitude;
            // compute true incoming velocity before the static wall halted the body.
            Vector2 incomingVelocity = -collision.relativeVelocity;
            float speedSquared = incomingVelocity.sqrMagnitude;
            float kineticEnergy = incomingRb.mass * speedSquared;

            if (kineticEnergy < shatterThreshold)
            {
                return;
            }

            Vector2 impactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : (Vector2)transform.position;

            Shatter(incomingRb, incomingVelocity, impactPoint, kineticEnergy);
        }

        private void Shatter(
            Rigidbody2D breakerBody,
            Vector2 preImpactVelocity,
            Vector2 impactPoint,
            float kineticEnergy)
        {
            isShattered = true;

            // 1. Disable collider immediately so the barrier no longer impedes motion.
            if (wallCollider != null)
            {
                wallCollider.enabled = false;
            }

            // 2. Preserve the breaker's momentum so the player or projectile blasts clean through.
            if (breakerBody != null && breakerBody.bodyType == RigidbodyType2D.Dynamic)
            {
                SetVelocity(breakerBody, preImpactVelocity * momentumRetention);
            }

            // 3. Hide intact glass visuals.
            if (wallRenderers != null)
            {
                for (int i = 0; i < wallRenderers.Length; i++)
                {
                    if (wallRenderers[i] != null)
                    {
                        wallRenderers[i].enabled = false;
                    }
                }
            }

            // 4. Spawn dynamic Rigidbody2D glass shards exploding along impact direction.
            Vector2 impactDir = preImpactVelocity.sqrMagnitude > 0.001f
                ? preImpactVelocity.normalized
                : Vector2.right;

            SpawnPhysicalShards(impactDir, preImpactVelocity.magnitude);

            OnGlassShattered?.Invoke(impactPoint, impactDir, kineticEnergy);
        }

        private void SpawnPhysicalShards(Vector2 impactDirection, float impactSpeed)
        {
            Bounds bounds = wallCollider != null
                ? wallCollider.bounds
                : new Bounds(transform.position, Vector3.one);

            for (int i = 0; i < shardCount; i++)
            {
                Vector2 spawnPos = new Vector2(
                    UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
                    UnityEngine.Random.Range(bounds.min.y, bounds.max.y)
                );

                Rigidbody2D shardRb = CreateShardBody(spawnPos);

                Vector2 scatter = new Vector2(
                    UnityEngine.Random.Range(-0.45f, 0.45f),
                    UnityEngine.Random.Range(-0.55f, 0.75f)
                );
                Vector2 burstDir = (impactDirection + scatter).normalized;
                float impulse = (shardBurstImpulse + impactSpeed * 0.25f) * UnityEngine.Random.Range(0.7f, 1.3f);

                shardRb.AddForce(burstDir * impulse * shardRb.mass, ForceMode2D.Impulse);
                shardRb.AddTorque(UnityEngine.Random.Range(-14f, 14f), ForceMode2D.Impulse);

                Destroy(shardRb.gameObject, shardLifetime);
            }
        }

        private Rigidbody2D CreateShardBody(Vector2 position)
        {
            if (shardPrefab != null)
            {
                return Instantiate(shardPrefab, position, Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f)));
            }

            GameObject shard = new GameObject("GlassShard");
            shard.transform.position = position;
            shard.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            shard.transform.localScale = new Vector3(
                UnityEngine.Random.Range(0.12f, 0.28f),
                UnityEngine.Random.Range(0.18f, 0.42f),
                1f
            );

            BoxCollider2D col = shard.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;

            Rigidbody2D rb = shard.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.mass = 0.15f;
            rb.gravityScale = 1.4f;

            SpriteRenderer sr = shard.AddComponent<SpriteRenderer>();
            sr.color = shardColor;

            return rb;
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
