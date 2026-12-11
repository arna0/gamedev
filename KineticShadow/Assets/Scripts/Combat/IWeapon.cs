using System;
using UnityEngine;

namespace KineticShadow.Combat
{
    /// <summary>
    /// Modular weapon contract for KINETIC SHADOW.
    /// Implement this interface on MonoBehaviour components to add new physics-driven weapons.
    /// </summary>
    public interface IWeapon
    {
        string WeaponName { get; }
        int CurrentAmmo { get; }
        int MaxAmmo { get; }
        bool IsReloading { get; }
        bool CanFire { get; }

        /// <summary>Raised when a shot is discharged, providing the normalized fire direction.</summary>
        event Action<Vector2> OnWeaponFired;

        /// <summary>Raised when a reload finishes and ammo is restored.</summary>
        event Action OnWeaponReloaded;

        /// <summary>Binds the weapon to its owner's Dynamic Rigidbody2D and muzzle transform.</summary>
        void Initialize(Rigidbody2D ownerBody, Collider2D ownerCollider, Transform muzzleTransform);

        /// <summary>Fires the weapon along the supplied world-space direction.</summary>
        void Fire(Vector2 direction);

        /// <summary>Initiates a weapon reload cycle.</summary>
        void Reload();
    }
}
