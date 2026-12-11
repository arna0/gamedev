using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace KineticShadow.Combat
{
    /// <summary>
    /// Weapon 2: "Grav-Tether Rifle".
    /// Fires a zero-gravity projectile. On impact, spawns a temporary Static anchor and
    /// attaches SpringJoint2D tethers to surrounding Dynamic Rigidbody2D objects,
    /// aggressively pulling them inward into a localized black-hole vortex.
    /// </summary>
    public sealed class GravRifle : MonoBehaviour, IWeapon
    {
        [Header("Identity & Ammo")]
        [SerializeField] private string weaponName = "Grav-Tether Rifle";

        [Min(1)]
        [SerializeField] private int maxAmmo = 4;

        [Min(0.05f)]
        [SerializeField] private float fireCooldown = 0.55f;

        [Min(0.1f)]
        [SerializeField] private float reloadDuration = 1.4f;

        [Header("Zero-G Projectile Physics")]
        [Tooltip("Optional Projectile prefab. If unassigned, a runtime zero-G projectile is instantiated automatically.")]
        [SerializeField] private Projectile projectilePrefab;

        [Min(1f)]
        [SerializeField] private float projectileSpeed = 24.0f;

        [Min(0.05f)]
        [SerializeField] private float projectileMass = 0.6f;

        [Min(0.05f)]
        [SerializeField] private float knockbackMultiplier = 0.35f;

        [Min(0.1f)]
        [SerializeField] private float muzzleOffset = 0.7f;

        [Tooltip("Subtle physical recoil applied to the owner upon discharge.")]
        [Min(0f)]
        [SerializeField] private float recoilImpulse = 4.5f;

        [Header("Black-Hole SpringJoint2D Singularity")]
        [Min(0.5f)]
        [SerializeField] private float vortexRadius = 6.5f;

        [Min(0.2f)]
        [SerializeField] private float vortexDuration = 2.2f;

        [Tooltip("SpringJoint2D oscillation frequency (higher = more aggressive pull).")]
        [Min(0.5f)]
        [SerializeField] private float springFrequency = 3.5f;

        [Range(0f, 1f)]
        [SerializeField] private float springDampingRatio = 0.25f;

        [Min(0.01f)]
        [SerializeField] private float targetJointDistance = 0.15f;

        [SerializeField] private LayerMask pullLayerMask = ~0;

        [Tooltip("Whether the player's own Dynamic Rigidbody2D can be pulled by their own singularity.")]
        [SerializeField] private bool pullOwner = false;

        private readonly Collider2D[] overlapBuffer = new Collider2D[24];

        private Rigidbody2D ownerRigidbody;
        private Collider2D ownerCollider;
        private Transform muzzlePoint;

        private int currentAmmo;
        private float nextFireTime;
        private bool isReloading;
        private Coroutine reloadCoroutine;

        public string WeaponName => weaponName;
        public int CurrentAmmo => currentAmmo;
        public int MaxAmmo => maxAmmo;
        public bool IsReloading => isReloading;
        public bool CanFire => !isReloading && currentAmmo > 0 && Time.time >= nextFireTime;

        public event Action<Vector2> OnWeaponFired;
        public event Action OnWeaponReloaded;

        /// <summary>Event hook for Visuals to render neon cyan singularity rings/tethers.</summary>
        public event Action<Vector2, float, float> OnSingularitySpawned;

        private void Awake()
        {
            currentAmmo = maxAmmo;
        }

        private void OnDisable()
        {
            if (reloadCoroutine != null)
            {
                StopCoroutine(reloadCoroutine);
                reloadCoroutine = null;
                isReloading = false;
            }
        }

        public void Initialize(Rigidbody2D ownerBody, Collider2D ownerCol, Transform muzzleTransform)
        {
            ownerRigidbody = ownerBody;
            ownerCollider = ownerCol;
            muzzlePoint = muzzleTransform != null ? muzzleTransform : transform;
            currentAmmo = maxAmmo;
        }

        public void Fire(Vector2 direction)
        {
            if (!CanFire)
            {
                if (!isReloading && currentAmmo <= 0)
                {
                    Reload();
                }

                return;
            }

            Vector2 fireDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            Vector2 spawnOrigin = GetSpawnOrigin(fireDir);

            Projectile projectile = SpawnProjectile(spawnOrigin);
            projectile.Launch(
                fireDir,
                projectileSpeed,
                projectileMass,
                0f, // Ignores gravity completely
                knockbackMultiplier,
                ownerCollider,
                HandleProjectileImpact
            );

            if (ownerRigidbody != null && recoilImpulse > 0f)
            {
                ownerRigidbody.AddForce(-fireDir * recoilImpulse, ForceMode2D.Impulse);
            }

            currentAmmo--;
            nextFireTime = Time.time + fireCooldown;
            OnWeaponFired?.Invoke(fireDir);

            if (currentAmmo <= 0)
            {
                Reload();
            }
        }

        public void Reload()
        {
            if (isReloading || currentAmmo >= maxAmmo)
            {
                return;
            }

            reloadCoroutine = StartCoroutine(ReloadRoutine());
        }

        private void HandleProjectileImpact(Projectile projectile, Collision2D collision)
        {
            Vector2 impactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : (projectile != null && projectile.Rigidbody != null ? projectile.Rigidbody.position : (Vector2)transform.position);

            CreateGravSingularity(impactPoint);
        }

        private void CreateGravSingularity(Vector2 centerPoint)
        {
            GameObject anchorObj = new GameObject("GravTetherSingularity");
            anchorObj.transform.position = centerPoint;

            Rigidbody2D anchorRb = anchorObj.AddComponent<Rigidbody2D>();
            anchorRb.bodyType = RigidbodyType2D.Static;

            int hitCount = Physics2D.OverlapCircleNonAlloc(centerPoint, vortexRadius, overlapBuffer, pullLayerMask);
            HashSet<Rigidbody2D> uniqueBodies = new HashSet<Rigidbody2D>();
            List<SpringJoint2D> createdJoints = new List<SpringJoint2D>();

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = overlapBuffer[i];
                if (col == null)
                {
                    continue;
                }

                Rigidbody2D targetRb = col.attachedRigidbody;
                if (targetRb == null || targetRb.bodyType != RigidbodyType2D.Dynamic)
                {
                    continue;
                }

                if (!pullOwner && targetRb == ownerRigidbody)
                {
                    continue;
                }

                if (!uniqueBodies.Add(targetRb))
                {
                    continue;
                }

                SpringJoint2D joint = targetRb.gameObject.AddComponent<SpringJoint2D>();
                joint.connectedBody = anchorRb;
                joint.autoConfigureConnectedAnchor = false;
                joint.connectedAnchor = Vector2.zero;
                joint.autoConfigureDistance = false;
                joint.distance = targetJointDistance;
                joint.frequency = springFrequency;
                joint.dampingRatio = springDampingRatio;
                joint.enableCollision = true;

                createdJoints.Add(joint);
            }

            OnSingularitySpawned?.Invoke(centerPoint, vortexRadius, vortexDuration);
            StartCoroutine(CleanupSingularityRoutine(anchorObj, createdJoints, vortexDuration));
        }

        private IEnumerator CleanupSingularityRoutine(
            GameObject anchorObj,
            List<SpringJoint2D> joints,
            float lifetime)
        {
            yield return new WaitForSeconds(lifetime);

            for (int i = 0; i < joints.Count; i++)
            {
                if (joints[i] != null)
                {
                    Destroy(joints[i]);
                }
            }

            if (anchorObj != null)
            {
                Destroy(anchorObj);
            }
        }

        private Vector2 GetSpawnOrigin(Vector2 fireDir)
        {
            Vector2 basePos = muzzlePoint != null ? (Vector2)muzzlePoint.position : (Vector2)transform.position;
            return basePos + fireDir * muzzleOffset;
        }

        private Projectile SpawnProjectile(Vector2 position)
        {
            if (projectilePrefab != null)
            {
                return Instantiate(projectilePrefab, position, Quaternion.identity);
            }

            GameObject go = new GameObject("GravTetherBolt");
            go.transform.position = position;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.12f;
            return go.AddComponent<Projectile>();
        }

        private IEnumerator ReloadRoutine()
        {
            isReloading = true;
            yield return new WaitForSeconds(reloadDuration);
            currentAmmo = maxAmmo;
            isReloading = false;
            reloadCoroutine = null;
            OnWeaponReloaded?.Invoke();
        }
    }
}
