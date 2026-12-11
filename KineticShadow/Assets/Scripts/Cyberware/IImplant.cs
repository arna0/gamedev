using UnityEngine;
using KineticShadow.Core;

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Shared physics & component context injected into every Cyberware implant on installation.
    /// </summary>
    public readonly struct ImplantContext
    {
        public readonly PlayerController Player;
        public readonly DashAbility Dash;
        public readonly Rigidbody2D Rigidbody;
        public readonly Collider2D Collider;

        public ImplantContext(
            PlayerController player,
            DashAbility dash,
            Rigidbody2D rigidbody,
            Collider2D collider)
        {
            Player = player;
            Dash = dash;
            Rigidbody = rigidbody;
            Collider = collider;
        }
    }

    /// <summary>
    /// Modular contract for physics-altering cyberware implants in KINETIC SHADOW.
    /// </summary>
    public interface IImplant
    {
        string ImplantName { get; }
        bool IsActive { get; }

        void OnInstall(ImplantContext context);
        void OnUninstall();
        void TickUpdate(float deltaTime);
        void TickFixedUpdate(float fixedDeltaTime);
    }
}
