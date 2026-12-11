using System;
using UnityEngine;
using KineticShadow.Combat;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.FluidPhysics
{
    /// <summary>
    /// Conservation-of-Momentum physics weapon with Tactical Pause dual-trajectory rendering.
    /// - Mouse aims in 2D world space.
    /// - During Tactical Pause, renders predicted ballistic LineRenderers for BOTH the bullet
    ///   and the player's resulting recoil trajectory.
    /// - On fire, spawns a high-mass physical projectile and applies an exact opposing impulse
    ///   equal to the bullet's momentum (p_player = -m_bullet * v_bullet), then triggers the
    ///   upper-body Recoil animation layer on PlayerFluidAnimator.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerKineticBody))]
    public sealed class KineticWeapon : MonoBehaviour
    {
        [Header("System References")]
        [SerializeField] private PlayerKineticBody playerBody;
        [SerializeField] private PlayerFluidAnimator fluidAnimator;
        [SerializeField] private TimeController timeController;
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform muzzlePoint;

        [Header("Conservation of Momentum Projectile")]
        [Tooltip("Optional Projectile prefab. Runtime high-mass physical slug is created if unassigned.")]
        [SerializeField] private Projectile projectilePrefab;

        [Tooltip("High physical mass of the fired projectile (kg). Recoil impulse = bulletMass * bulletSpeed.")]
        [Min(0.05f)]
        [SerializeField] private float bulletMass = 0.65f;

        [Tooltip("Launch speed of the projectile (m/s).")]
        [Min(1f)]
        [SerializeField] private float bulletSpeed = 30.0f;

        [SerializeField] private float bulletGravityScale = 0.35f;
        [SerializeField] private float bulletKnockbackMultiplier = 1.0f;
        [Min(0.1f)]
        [SerializeField] private float muzzleSpawnOffset = 0.65f;
        [Min(0.05f)]
        [SerializeField] private float fireCooldown = 0.35f;

        [Header("Tactical Pause Dual Trajectory Preview")]
        [SerializeField] private LineRenderer bulletTrajectoryLine;
        [SerializeField] private LineRenderer recoilTrajectoryLine;

        [Range(8, 60)]
        [SerializeField] private int trajectoryPointCount = 28;

        [Min(0.01f)]
        [SerializeField] private float trajectoryTimeStep = 0.045f;

        [SerializeField] private LayerMask trajectoryObstacleMask = ~0;

        [SerializeField] private Color bulletLineColor = new Color(1f, 0.165f, 0.235f, 0.85f); // Neon Red
        [SerializeField] private Color recoilLineColor = new Color(0f, 0.941f, 1f, 0.85f);     // Neon Cyan

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;

        private float nextFireUnscaledTime;
        private Vector2 aimDirection = Vector2.right;
        private Vector2 aimWorldPosition;

        public Vector2 AimDirection => aimDirection;
        public Vector2 AimWorldPosition => aimWorldPosition;

        public event Action<Vector2, Vector2> OnKineticShotFired; // (bulletMomentum, recoilImpulse)

        private void Awake()
        {
            if (playerBody == null) playerBody = GetComponent<PlayerKineticBody>();
            if (fluidAnimator == null) fluidAnimator = GetComponent<PlayerFluidAnimator>();
            if (timeController == null) timeController = TimeController.Instance;

            EnsureTrajectoryLine(ref bulletTrajectoryLine, "BulletTrajectoryLine", bulletLineColor, 0.04f);
            EnsureTrajectoryLine(ref recoilTrajectoryLine, "RecoilTrajectoryLine", recoilLineColor, 0.05f);
            SetTrajectoriesVisible(false);
        }

        private void Start()
        {
            if (timeController == null)
            {
                timeController = TimeController.Instance;
            }
        }

        private void Update()
        {
            UpdateMouseAim();
            UpdateTacticalTrajectories();

            if (enableBuiltInInput && PollFirePressed())
            {
                Fire();
            }
        }

        /// <summary>
        /// Fires a high-mass projectile and applies an exact equal-and-opposite impulse
        /// to the Player's Rigidbody2D (Conservation of Momentum).
        /// </summary>
        public bool Fire()
        {
            if (Time.unscaledTime < nextFireUnscaledTime || playerBody == null || playerBody.Rigidbody == null)
            {
                return false;
            }

            Vector2 dir = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : Vector2.right;
            Vector2 spawnPos = GetMuzzleOrigin(dir);

            // 1. Compute exact projectile linear momentum: p = m * v
            Vector2 bulletMomentum = dir * (bulletMass * bulletSpeed);
            Vector2 recoilImpulse = -bulletMomentum;

            // 2. Spawn high-mass physical projectile
            Projectile proj = SpawnProjectile(spawnPos);
            proj.Launch(
                dir,
                bulletSpeed,
                bulletMass,
                bulletGravityScale,
                bulletKnockbackMultiplier,
                playerBody.Collider
            );

            // 3. Apply exact opposing Conservation-of-Momentum impulse to Player Rigidbody2D
            playerBody.Rigidbody.AddForce(recoilImpulse, ForceMode2D.Impulse);

            // 4. Blend upper-body Recoil layer seamlessly over the running legs
            if (fluidAnimator != null)
            {
                fluidAnimator.TriggerRecoilAnimation(1.0f);
            }

            nextFireUnscaledTime = Time.unscaledTime + fireCooldown;
            OnKineticShotFired?.Invoke(bulletMomentum, recoilImpulse);
            return true;
        }

        private void UpdateMouseAim()
        {
            Camera cam = aimCamera != null ? aimCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 screenPos = GetMouseScreenPosition();
            screenPos.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
            Vector3 world = cam.ScreenToWorldPoint(screenPos);
            aimWorldPosition = new Vector2(world.x, world.y);

            Vector2 origin = muzzlePoint != null ? (Vector2)muzzlePoint.position : (Vector2)transform.position;
            Vector2 delta = aimWorldPosition - origin;
            if (delta.sqrMagnitude > 0.0001f)
            {
                aimDirection = delta.normalized;
            }

            if (fluidAnimator != null)
            {
                fluidAnimator.SetAimFacing(aimDirection);
            }
        }

        private void UpdateTacticalTrajectories()
        {
            bool showPreview = timeController != null && timeController.IsTacticalPauseActive;
            SetTrajectoriesVisible(showPreview);

            if (!showPreview || playerBody == null || playerBody.Rigidbody == null)
            {
                return;
            }

            Vector2 dir = aimDirection.sqrMagnitude > 0.0001f ? aimDirection.normalized : Vector2.right;
            Vector2 muzzleOrigin = GetMuzzleOrigin(dir);

            // 1. Predicted Bullet Ballistic Arc
            Vector2 bulletVel = dir * bulletSpeed;
            Vector2 bulletGravity = Physics2D.gravity * bulletGravityScale;
            PlotBallisticArc(bulletTrajectoryLine, muzzleOrigin, bulletVel, bulletGravity);

            // 2. Predicted Player Recoil Arc (exact Conservation of Momentum: v' = v0 - p_bullet / m_player)
            Vector2 bulletMomentum = dir * (bulletMass * bulletSpeed);
            Vector2 postShotPlayerVel = playerBody.Velocity + (-bulletMomentum / Mathf.Max(0.05f, playerBody.Rigidbody.mass));
            Vector2 playerGravity = Physics2D.gravity * playerBody.Rigidbody.gravityScale;
            PlotBallisticArc(recoilTrajectoryLine, playerBody.Rigidbody.position, postShotPlayerVel, playerGravity);
        }

        private void PlotBallisticArc(LineRenderer line, Vector2 startPos, Vector2 initialVelocity, Vector2 gravity)
        {
            if (line == null)
            {
                return;
            }

            int count = Mathf.Max(2, trajectoryPointCount);
            line.positionCount = count;

            Vector2 previousPoint = startPos;
            line.SetPosition(0, new Vector3(startPos.x, startPos.y, 0f));

            for (int i = 1; i < count; i++)
            {
                float t = i * trajectoryTimeStep;
                Vector2 point = startPos + initialVelocity * t + 0.5f * gravity * (t * t);

                RaycastHit2D hit = Physics2D.Linecast(previousPoint, point, trajectoryObstacleMask);
                if (hit.collider != null && hit.collider != playerBody.Collider && !hit.collider.isTrigger)
                {
                    line.SetPosition(i, new Vector3(hit.point.x, hit.point.y, 0f));
                    line.positionCount = i + 1;
                    return;
                }

                line.SetPosition(i, new Vector3(point.x, point.y, 0f));
                previousPoint = point;
            }
        }

        private Vector2 GetMuzzleOrigin(Vector2 dir)
        {
            Vector2 origin = muzzlePoint != null ? (Vector2)muzzlePoint.position : (Vector2)transform.position;
            return origin + dir * muzzleSpawnOffset;
        }

        private Projectile SpawnProjectile(Vector2 position)
        {
            if (projectilePrefab != null)
            {
                return Instantiate(projectilePrefab, position, Quaternion.identity);
            }

            GameObject go = new GameObject("KineticSlug");
            go.transform.position = position;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.14f;
            return go.AddComponent<Projectile>();
        }

        private void EnsureTrajectoryLine(ref LineRenderer lr, string childName, Color color, float width)
        {
            if (lr != null)
            {
                return;
            }

            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            lr = child.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.startWidth = width;
            lr.endWidth = width * 0.4f;
            lr.startColor = color;
            lr.endColor = new Color(color.r, color.g, color.b, 0.15f);
            lr.numCapVertices = 2;

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                lr.material = new Material(spriteShader);
            }
        }

        private void SetTrajectoriesVisible(bool visible)
        {
            if (bulletTrajectoryLine != null) bulletTrajectoryLine.enabled = visible;
            if (recoilTrajectoryLine != null) recoilTrajectoryLine.enabled = visible;
        }

        private bool PollFirePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetMouseButtonDown(0)) return true;
#endif
            return false;
        }

        private static Vector3 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 p = mouse.position.ReadValue();
                return new Vector3(p.x, p.y, 0f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.mousePosition;
#else
            return Vector3.zero;
#endif
        }
    }
}
