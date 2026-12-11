using System;
using System.Collections;
using UnityEngine;
using KineticShadow.Combat;
using KineticShadow.Core;

namespace KineticShadow.Animation
{
    public enum KineticObjectKind
    {
        KineticCatapult,
        KineticLift,
        BreakableBarrier
    }

    /// <summary>
    /// Unified Animator + 2D Physics handler for interactive kinetic level objects from Row 5
    /// of REFF45B007.png:
    /// - KineticCatapult: fires Launch trigger & physical impulse on Rigidbody2D contact, auto-resets.
    /// - KineticLift: fires Ascend trigger & upward lift impulse on Rigidbody2D contact, auto-resets.
    /// - BreakableBarrier: checks kinetic energy (mass * v^2), spawns shatter particles, disables
    ///   Collider2D, and preserves incoming momentum.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class KineticObjectAnimator : MonoBehaviour
    {
        private static readonly int LaunchTrigger = Animator.StringToHash("Launch");
        private static readonly int AscendTrigger = Animator.StringToHash("Ascend");
        private static readonly int ResetTrigger = Animator.StringToHash("Reset");
        private static readonly int ShatterTrigger = Animator.StringToHash("Shatter");

        [Header("Object Type")]
        [SerializeField] private KineticObjectKind objectKind = KineticObjectKind.KineticCatapult;

        [Header("Catapult & Lift Physics")]
        [SerializeField] private Vector2 launchDirection = new Vector2(0.55f, 1.0f);
        [Min(1f)]
        [SerializeField] private float launchImpulse = 22.0f;
        [Min(0.1f)]
        [SerializeField] private float autoResetDelay = 1.4f;

        [Header("Breakable Barrier Physics")]
        [Min(1f)]
        [SerializeField] private float shatterEnergyThreshold = 140.0f;
        [SerializeField] private GameObject shatterParticlesPrefab;
        [Range(4, 24)]
        [SerializeField] private int fallbackShardCount = 12;

        private Animator animator;
        private Collider2D objectCollider;
        private SpriteRenderer spriteRenderer;

        private bool isTriggered;
        private Coroutine resetCoroutine;

        public event Action<KineticObjectKind> OnKineticTriggered;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            objectCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnDisable()
        {
            if (resetCoroutine != null)
            {
                StopCoroutine(resetCoroutine);
                resetCoroutine = null;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (isTriggered || collision == null || collision.rigidbody == null)
            {
                return;
            }

            Rigidbody2D incomingRb = collision.rigidbody;
            if (incomingRb.bodyType != RigidbodyType2D.Dynamic)
            {
                return;
            }

            switch (objectKind)
            {
                case KineticObjectKind.KineticCatapult:
                    TriggerLaunchMechanism(incomingRb, launchDirection.normalized, LaunchTrigger);
                    break;

                case KineticObjectKind.KineticLift:
                    TriggerLaunchMechanism(incomingRb, Vector2.up, AscendTrigger);
                    break;

                case KineticObjectKind.BreakableBarrier:
                    EvaluateBarrierShatter(incomingRb, collision);
                    break;
            }
        }

        private void TriggerLaunchMechanism(Rigidbody2D targetBody, Vector2 direction, int animTriggerHash)
        {
            isTriggered = true;

            Vector2 vel = GetVelocity(targetBody);
            if (vel.y < 0f)
            {
                vel.y = 0f;
                SetVelocity(targetBody, vel);
            }

            targetBody.AddForce(direction * launchImpulse, ForceMode2D.Impulse);

            if (animator != null)
            {
                animator.SetTrigger(animTriggerHash);
            }

            OnKineticTriggered?.Invoke(objectKind);
            resetCoroutine = StartCoroutine(AutoResetRoutine());
        }

        private void EvaluateBarrierShatter(Rigidbody2D incomingRb, Collision2D collision)
        {
            bool eligible = incomingRb.GetComponent<PlayerController>() != null
                         || incomingRb.GetComponent<Projectile>() != null;
            if (!eligible)
            {
                return;
            }

            Vector2 preImpactVelocity = -collision.relativeVelocity;
            float kineticEnergy = incomingRb.mass * preImpactVelocity.sqrMagnitude;
            if (kineticEnergy < shatterEnergyThreshold)
            {
                return;
            }

            isTriggered = true;

            if (objectCollider != null)
            {
                objectCollider.enabled = false;
            }

            // Preserve momentum cleanly through the shattered barrier
            SetVelocity(incomingRb, preImpactVelocity);

            if (animator != null)
            {
                animator.SetTrigger(ShatterTrigger);
            }
            else if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            SpawnShatterParticles(
                collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position,
                preImpactVelocity
            );

            OnKineticTriggered?.Invoke(KineticObjectKind.BreakableBarrier);
        }

        private void SpawnShatterParticles(Vector2 origin, Vector2 impactVelocity)
        {
            if (shatterParticlesPrefab != null)
            {
                GameObject fx = Instantiate(shatterParticlesPrefab, origin, Quaternion.identity);
                Destroy(fx, 3.0f);
                return;
            }

            Vector2 dir = impactVelocity.sqrMagnitude > 0.01f ? impactVelocity.normalized : Vector2.right;
            for (int i = 0; i < fallbackShardCount; i++)
            {
                GameObject shard = new GameObject("BarrierShard");
                shard.transform.position = origin + UnityEngine.Random.insideUnitCircle * 0.35f;
                shard.transform.localScale = new Vector3(
                    UnityEngine.Random.Range(0.1f, 0.24f),
                    UnityEngine.Random.Range(0.14f, 0.32f),
                    1f
                );

                shard.AddComponent<BoxCollider2D>();
                Rigidbody2D sRb = shard.AddComponent<Rigidbody2D>();
                sRb.mass = 0.15f;
                sRb.gravityScale = 1.4f;

                Vector2 burst = (dir + new Vector2(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-0.3f, 0.7f))).normalized;
                sRb.AddForce(burst * UnityEngine.Random.Range(6f, 13f) * sRb.mass, ForceMode2D.Impulse);
                sRb.AddTorque(UnityEngine.Random.Range(-12f, 12f), ForceMode2D.Impulse);

                Destroy(shard, 2.5f);
            }
        }

        private IEnumerator AutoResetRoutine()
        {
            yield return new WaitForSeconds(autoResetDelay);
            isTriggered = false;
            if (animator != null)
            {
                animator.SetTrigger(ResetTrigger);
            }
            resetCoroutine = null;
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
