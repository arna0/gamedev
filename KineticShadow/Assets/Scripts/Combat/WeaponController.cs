using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.Combat
{
    /// <summary>
    /// Equips modular IWeapon components on the Player, aims continuously toward
    /// the mouse cursor in 2D world space, and dispatches Fire / Reload / weapon switching.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Aiming & Muzzle")]
        [Tooltip("Camera used to convert mouse screen position into 2D world space. Falls back to Camera.main.")]
        [SerializeField] private Camera aimCamera;

        [Tooltip("Optional weapon pivot transform rotated toward the mouse cursor.")]
        [SerializeField] private Transform weaponPivot;

        [Tooltip("Optional muzzle transform passed to equipped IWeapon instances.")]
        [SerializeField] private Transform muzzleTransform;

        [Header("Loadout")]
        [Tooltip("Explicit MonoBehaviour references implementing IWeapon. If empty, auto-discovers IWeapon components on this GameObject and children.")]
        [SerializeField] private MonoBehaviour[] weaponComponents;

        [SerializeField] private bool enableBuiltInInput = true;

        private readonly List<IWeapon> weapons = new List<IWeapon>();

        private Rigidbody2D ownerRigidbody;
        private Collider2D ownerCollider;
        private int currentWeaponIndex = -1;

        public IWeapon CurrentWeapon => currentWeaponIndex >= 0 && currentWeaponIndex < weapons.Count
            ? weapons[currentWeaponIndex]
            : null;

        public int CurrentWeaponIndex => currentWeaponIndex;
        public int WeaponCount => weapons.Count;
        public Vector2 AimDirection { get; private set; } = Vector2.right;
        public Vector2 AimWorldPosition { get; private set; }

        public event Action<IWeapon> OnWeaponEquipped;

        private void Awake()
        {
            ownerRigidbody = GetComponent<Rigidbody2D>();
            ownerCollider = GetComponent<Collider2D>();

            RegisterWeapons();

            if (weapons.Count > 0)
            {
                EquipWeaponByIndex(0);
            }
        }

        private void Update()
        {
            UpdateAimFromMouse();

            if (!enableBuiltInInput)
            {
                return;
            }

            PollWeaponSwitching();

            if (PollFirePressed())
            {
                FireCurrentWeapon();
            }

            if (PollReloadPressed())
            {
                ReloadCurrentWeapon();
            }
        }

        /// <summary>Equips an IWeapon instance dynamically at runtime (adds it to the loadout if new).</summary>
        public void EquipWeapon(IWeapon weapon)
        {
            if (weapon == null)
            {
                return;
            }

            int index = weapons.IndexOf(weapon);
            if (index < 0)
            {
                weapon.Initialize(ownerRigidbody, ownerCollider, muzzleTransform != null ? muzzleTransform : transform);
                weapons.Add(weapon);
                index = weapons.Count - 1;
            }

            EquipWeaponByIndex(index);
        }

        public void EquipWeaponByIndex(int index)
        {
            if (index < 0 || index >= weapons.Count || index == currentWeaponIndex)
            {
                return;
            }

            currentWeaponIndex = index;

            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i] is MonoBehaviour mb && mb.gameObject != gameObject)
                {
                    mb.gameObject.SetActive(i == currentWeaponIndex);
                }
            }

            OnWeaponEquipped?.Invoke(CurrentWeapon);
        }

        public void FireCurrentWeapon()
        {
            CurrentWeapon?.Fire(AimDirection);
        }

        public void ReloadCurrentWeapon()
        {
            CurrentWeapon?.Reload();
        }

        private void RegisterWeapons()
        {
            weapons.Clear();
            Transform muzzle = muzzleTransform != null ? muzzleTransform : transform;

            if (weaponComponents != null && weaponComponents.Length > 0)
            {
                for (int i = 0; i < weaponComponents.Length; i++)
                {
                    if (weaponComponents[i] is IWeapon weapon && !weapons.Contains(weapon))
                    {
                        weapon.Initialize(ownerRigidbody, ownerCollider, muzzle);
                        weapons.Add(weapon);
                    }
                }
            }

            if (weapons.Count == 0)
            {
                IWeapon[] discovered = GetComponentsInChildren<IWeapon>(true);
                for (int i = 0; i < discovered.Length; i++)
                {
                    if (!weapons.Contains(discovered[i]))
                    {
                        discovered[i].Initialize(ownerRigidbody, ownerCollider, muzzle);
                        weapons.Add(discovered[i]);
                    }
                }
            }
        }

        private void UpdateAimFromMouse()
        {
            Camera cam = aimCamera != null ? aimCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 screenPos = GetMouseScreenPosition();
            screenPos.z = Mathf.Abs(cam.transform.position.z - transform.position.z);
            Vector3 worldPos = cam.ScreenToWorldPoint(screenPos);
            AimWorldPosition = new Vector2(worldPos.x, worldPos.y);

            Vector2 origin = weaponPivot != null ? (Vector2)weaponPivot.position : (Vector2)transform.position;
            Vector2 delta = AimWorldPosition - origin;
            if (delta.sqrMagnitude > 0.0001f)
            {
                AimDirection = delta.normalized;
            }

            if (weaponPivot != null)
            {
                float angleDeg = Mathf.Atan2(AimDirection.y, AimDirection.x) * Mathf.Rad2Deg;
                weaponPivot.rotation = Quaternion.Euler(0f, 0f, angleDeg);
            }
        }

        private void PollWeaponSwitching()
        {
            if (weapons.Count <= 1)
            {
                return;
            }

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) EquipWeaponByIndex(0);
                else if (keyboard.digit2Key.wasPressedThisFrame && weapons.Count > 1) EquipWeaponByIndex(1);
                else if (keyboard.qKey.wasPressedThisFrame) EquipWeaponByIndex((currentWeaponIndex + 1) % weapons.Count);
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scrollY = mouse.scroll.ReadValue().y;
                if (scrollY > 0.01f) EquipWeaponByIndex((currentWeaponIndex + 1) % weapons.Count);
                else if (scrollY < -0.01f) EquipWeaponByIndex((currentWeaponIndex - 1 + weapons.Count) % weapons.Count);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.Alpha1)) EquipWeaponByIndex(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2) && weapons.Count > 1) EquipWeaponByIndex(1);
            else if (Input.GetKeyDown(KeyCode.Q)) EquipWeaponByIndex((currentWeaponIndex + 1) % weapons.Count);

            float legacyScroll = Input.mouseScrollDelta.y;
            if (legacyScroll > 0.01f) EquipWeaponByIndex((currentWeaponIndex + 1) % weapons.Count);
            else if (legacyScroll < -0.01f) EquipWeaponByIndex((currentWeaponIndex - 1 + weapons.Count) % weapons.Count);
#endif
        }

        private bool PollFirePressed()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetMouseButtonDown(0))
            {
                return true;
            }
#endif
            return false;
        }

        private bool PollReloadPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKeyDown(KeyCode.R))
            {
                return true;
            }
#endif
            return false;
        }

        private Vector3 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                return new Vector3(pos.x, pos.y, 0f);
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
