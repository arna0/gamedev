using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Holds direct serialized references to all sliced real silhouette sprites from:
    /// - REFF45B007.png (6-frame alternating Run cycle, Run&Shoot, Recoil, DensityDrop, Tactical Enforcer Chaser)
    /// - d8f1fe-2-new_version.png (Wall-Run/Wall-Kick, Break-Fall Roll, 6-Frame Melee, Shield/Drone/Interceptor/Turret)
    /// - parkour_expansion_v3.png (4 Idle, 6 Jump/Vault, 4 Slide/Dash, 4 Mantle)
    /// - fb1226-5-extra.png (6 Cyberware Implants, 5 Weapons)
    /// - MainMenuKeyArt.jpg (Iconic Vector/Limbo Rooftop Main Menu Key Art)
    /// </summary>
    [CreateAssetMenu(fileName = "SpriteVault", menuName = "Kinetic Shadow/Sprite Vault")]
    public sealed class KineticSpriteVault : ScriptableObject
    {
        [Header("Hooded Runner Alternating Run & Combat (REFF45B007)")]
        public Sprite[] runnerRun6;        // Real 6-frame alternating run cycle
        public Sprite[] runnerRunShoot;    // 3-frame running gunfire
        public Sprite[] runnerRecoilFire;  // 3-frame stationary recoil fire
        public Sprite[] runnerDensityDrop; // 3-frame density anchor slam

        [Header("Hooded Runner Core (d8f1fe-2-new_version)")]
        public Sprite[] runnerSprint;
        public Sprite[] runnerWall;
        public Sprite[] runnerRoll;
        public Sprite[] runnerMelee;

        [Header("Hooded Runner Parkour Expansion (parkour_expansion_v3)")]
        public Sprite[] runnerIdle;       // 4 tactical idle breathing frames
        public Sprite[] runnerJumpVault;  // 6 frames: crouch, takeoff, tuck apex, vault, descent, land absorb
        public Sprite[] runnerSlideDash;  // 4 frames: slide enter, power slide, dash launch, sonic dash
        public Sprite[] runnerMantle;     // 4 frames: ledge hang, pullup, knee plant, surge

        [Header("Tactical Enforcer Chaser (REFF45B007)")]
        public Sprite enforcerPatrol;
        public Sprite[] enforcerSprint;    // 5-frame alternating pursuit sprint
        public Sprite[] enforcerBaton;     // 4-frame shock-baton strike
        public Sprite[] enforcerKnockback; // 2-frame knockback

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
