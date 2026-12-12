using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Holds direct serialized references to all sliced sprites from d8f1fe-2-new_version.png,
    /// fb1226-5-extra.png, and MainMenuKeyArt.jpg so both Editor and WebGL builds render them with zero runtime path lookups.
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteVault", menuName = "Kinetic Shadow/Sprite Vault")]
    public sealed class KineticSpriteVault : ScriptableObject
    {
        [Header("Hooded Runner (d8f1fe-2-new_version)")]
        public Sprite[] runnerSprint;
        public Sprite[] runnerWall;
        public Sprite[] runnerRoll;
        public Sprite[] runnerMelee;

        [Header("Cyberpunk Enemies & Defenses (d8f1fe-2-new_version)")]
        public Sprite[] shieldEnforcer;
        public Sprite[] sniperDrone;
        public Sprite[] cyberInterceptor;
        public Sprite[] autoTurret;

        [Header("Hardware & Arsenal (fb1226-5-extra)")]
        public Sprite[] implants;
        public Sprite[] weapons;

        [Header("Main Menu Key Art")]
        public Sprite mainMenuKeyArt;
    }
}
