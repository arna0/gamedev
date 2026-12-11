using System;
using System.Collections;
using UnityEngine;

namespace KineticShadow.Combat
{
    /// <summary>
    /// Weapon 1: "Kinetic Handcannon".
    /// Fires a high-velocity, high-mass physical projectile and applies a massive opposite
    /// ForceMode2D.Impulse recoil to the owner's Dynamic Rigidbody2D for combat traversal.
    /// </summary>
    public sealed class Handcannon : MonoBehaviour, IWeapon
    {
        [Header("Identity & Ammo")]
        [SerializeField] private string weaponName = "Kinetic Handcannon";

        [Min(1)]
        [SerializeField] private int maxAmmo = 6;

        [Min(0.05f)]
        [SerializeField] private float fireCooldown = 0.35f;

        [Min(0.1f)]
        [SerializeField] private float reloadDuration = 1.1f;

        [Header("Projectile Physics")]
        [Tooltip("Optional Projectile prefab. If unassigned, a runtime physics projectile is instantiated automatically.")]
        [SerializeField] private Projectile projectilePrefab;

        [Min(1f)]
        [SerializeField] private float projectileSpeed = 32.0f;

        [Min(0.1f)]
        [SerializeField] private float projectileMass = 2.5f;

        [SerializeField] private float projectileGravityScale = 0.35f;

        [Min(0.1f)]
        [SerializeField] private float knockbackMultiplier = 0.65f;

        [Min(0.1f)]
        [SerializeField] private float muzzleOffset = 0.65f;

        [Header("Recoil Traversal Mechanic")]
        [Tooltip("Opposite impulse force applied to the player's Rigidbody2D on each shot.")]
        [Min(1f)]
        [SerializeField] private float recoilImpulse = 19.5f;

        [Tooltip("Cancel downward fall speed before applying upward recoil when shooting downwards.")]
        [SerializeField] private bool cancelFallOnDownwardRecoil = true;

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
                projectileGravityScale,
                knockbackMultiplier,
                ownerCollider
            );

            ApplyRecoilToOwner(fireDir);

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

        private void ApplyRecoilToOwner(Vector2 fireDirection)
        {
            if (ownerRigidbody == null)
            {
                return;
            }

            Vector2 recoilDirection = -fireDirection;

            // If shooting sharply downward mid-fall, zero downward velocity so rocket-jumping feels crisp.
            if (cancelFallOnDownwardRecoil && recoilDirection.y > 0.35f)
            {
                Vector2 vel = GetOwnerVelocity();
                if (vel.y < 0f)
                {
                    vel.y = 0f;
                    SetOwnerVelocity(vel);
                }
            }

            ownerRigidbody.AddForce(recoilDirection * recoilImpulse, ForceMode2D.Impulse);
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

            GameObject go = new GameObject("HandcannonSlug");
            go.transform.position = position;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.14f;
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

        private Vector2 GetOwnerVelocity()
        {
#if UNITY_6000_0_OR_NEWER
            return ownerRigidbody.linearVelocity;
#else
            return ownerRigidbody.velocity;
#endif
        }

        private void SetOwnerVelocity(Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            ownerRigidbody.linearVelocity = velocity;
#else
            ownerRigidbody.velocity = velocity;
#endif
        }
    }
}
