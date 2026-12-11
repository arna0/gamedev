using UnityEngine;
using KineticShadow.Combat;
using KineticShadow.Core;

namespace KineticShadow.Animation
{
    public enum EnforcerAIState
    {
        PatrolIdle,
        ChaseSprint,
        Shoot,
        BatonStrike,
        Knockback
    }

    /// <summary>
    /// Physics-driven Tactical Enforcer Chaser controller and Animator driver.
    /// Switches smoothly between Patrol_Idle, ChaseSprint, Shoot, and BatonStrike based on
    /// distance to the Player, and triggers Knockback when hit by physics recoil or projectiles.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class EnforcerAnimationController : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int ShootTrigger = Animator.StringToHash("Shoot");
        private static readonly int BatonStrikeTrigger = Animator.StringToHash("BatonStrike");
        private static readonly int KnockbackTrigger = Animator.StringToHash("Knockback");

        [Header("Target Detection")]
        [SerializeField] private Transform playerTarget;
        [Min(1f)]
        [SerializeField] private float detectionRange = 14.0f;
        [Min(1f)]
        [SerializeField] private float shootRange = 8.5f;
        [Min(0.5f)]
        [SerializeField] private float batonRange = 2.0f;

        [Header("Physics Chase Movement")]
        [Min(1f)]
        [SerializeField] private float chaseSpeed = 6.5f;
        [Min(1f)]
        [SerializeField] private float chaseForce = 45.0f;

        [Header("Combat Cooldowns & Knockback")]
        [Min(0.2f)]
        [SerializeField] private float shootCooldown = 1.25f;
        [Min(0.2f)]
        [SerializeField] private float batonCooldown = 0.85f;
        [Min(1f)]
        [SerializeField] private float batonKnockbackImpulse = 11.0f;
        [Min(1f)]
        [SerializeField] private float knockbackDamageSpeedThreshold = 6.5f;
        [Min(0.1f)]
        [SerializeField] private float knockbackStunDuration = 0.45f;

        [Header("Ranged Projectile")]
        [SerializeField] private Projectile enemyProjectilePrefab;
        [SerializeField] private Transform muzzlePoint;
        [Min(5f)]
        [SerializeField] private float projectileSpeed = 20.0f;

        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private Rigidbody2D rb;
        private Collider2D enforcerCollider;

        private float attackCooldownTimer;
        private float knockbackTimer;

        public EnforcerAIState CurrentState { get; private set; } = EnforcerAIState.PatrolIdle;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            rb = GetComponent<Rigidbody2D>();
            enforcerCollider = GetComponent<Collider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints |= RigidbodyConstraints2D.FreezeRotation;
        }

        private void Start()
        {
            ResolvePlayerTarget();
        }

        private void Update()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }

            if (knockbackTimer > 0f)
            {
                knockbackTimer -= Time.deltaTime;
                CurrentState = EnforcerAIState.Knockback;
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

            if (playerTarget == null)
            {
                ResolvePlayerTarget();
                CurrentState = EnforcerAIState.PatrolIdle;
                animator.SetFloat(SpeedHash, 0f);
                return;
            }

            Vector2 toPlayer = (Vector2)playerTarget.position - rb.position;
            float distance = toPlayer.magnitude;

            if (distance > detectionRange)
            {
                CurrentState = EnforcerAIState.PatrolIdle;
            }
            else if (distance <= batonRange)
            {
                CurrentState = EnforcerAIState.BatonStrike;
                FaceDirection(toPlayer.x);
                if (attackCooldownTimer <= 0f)
                {
                    ExecuteBatonStrike(toPlayer.normalized);
                }
            }
            else if (distance <= shootRange)
            {
                CurrentState = EnforcerAIState.Shoot;
                FaceDirection(toPlayer.x);
                if (attackCooldownTimer <= 0f)
                {
                    ExecuteRangedShot(toPlayer.normalized);
                }
            }
            else
            {
                CurrentState = EnforcerAIState.ChaseSprint;
                FaceDirection(toPlayer.x);
            }

            animator.SetFloat(SpeedHash, Mathf.Abs(GetVelocity().x));
        }

        private void FixedUpdate()
        {
            if (knockbackTimer > 0f || playerTarget == null)
            {
                return;
            }

            if (CurrentState == EnforcerAIState.ChaseSprint)
            {
                float dirX = Mathf.Sign(playerTarget.position.x - rb.position.x);
                float speedDiff = (dirX * chaseSpeed) - GetVelocity().x;
                float force = Mathf.Clamp(speedDiff * 10f * rb.mass, -chaseForce, chaseForce);
                rb.AddForce(Vector2.right * force, ForceMode2D.Force);
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null)
            {
                return;
            }

            bool hitByProjectile = collision.collider != null && collision.collider.GetComponentInParent<Projectile>() != null;
            float impactSpeed = collision.relativeVelocity.magnitude;

            if (hitByProjectile || impactSpeed >= knockbackDamageSpeedThreshold)
            {
                Vector2 pushDir = collision.contactCount > 0
                    ? collision.GetContact(0).normal
                    : Vector2.up;

                TriggerKnockback(pushDir, impactSpeed * 0.55f);
            }
        }

        public void TriggerKnockback(Vector2 impulseDirection, float impulseMagnitude)
        {
            knockbackTimer = knockbackStunDuration;
            CurrentState = EnforcerAIState.Knockback;

            if (impulseMagnitude > 0.01f)
            {
                Vector2 dir = impulseDirection.sqrMagnitude > 0.001f ? impulseDirection.normalized : Vector2.up;
                rb.AddForce(dir * impulseMagnitude, ForceMode2D.Impulse);
            }

            animator.SetTrigger(KnockbackTrigger);
        }

        private void ExecuteBatonStrike(Vector2 direction)
        {
            attackCooldownTimer = batonCooldown;
            animator.SetTrigger(BatonStrikeTrigger);

            Rigidbody2D playerRb = playerTarget != null ? playerTarget.GetComponent<Rigidbody2D>() : null;
            if (playerRb != null && playerRb.bodyType == RigidbodyType2D.Dynamic)
            {
                Vector2 strikeImpulse = (direction + Vector2.up * 0.35f).normalized * batonKnockbackImpulse;
                playerRb.AddForce(strikeImpulse, ForceMode2D.Impulse);
            }
        }

        private void ExecuteRangedShot(Vector2 direction)
        {
            attackCooldownTimer = shootCooldown;
            animator.SetTrigger(ShootTrigger);

            Vector2 origin = muzzlePoint != null
                ? (Vector2)muzzlePoint.position
                : rb.position + direction * 0.7f;

            Projectile proj;
            if (enemyProjectilePrefab != null)
            {
                proj = Instantiate(enemyProjectilePrefab, origin, Quaternion.identity);
            }
            else
            {
                GameObject go = new GameObject("EnforcerBolt");
                go.transform.position = origin;
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.1f;
                proj = go.AddComponent<Projectile>();
            }

            proj.Launch(direction, projectileSpeed, 0.45f, 0f, 0.5f, enforcerCollider);
        }

        private void FaceDirection(float deltaX)
        {
            if (Mathf.Abs(deltaX) > 0.05f)
            {
                spriteRenderer.flipX = deltaX < 0f;
            }
        }

        private void ResolvePlayerTarget()
        {
#if UNITY_2023_1_OR_NEWER
            PlayerController pc = FindFirstObjectByType<PlayerController>();
#else
            PlayerController pc = FindObjectOfType<PlayerController>();
#endif
            if (pc != null)
            {
                playerTarget = pc.transform;
            }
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
