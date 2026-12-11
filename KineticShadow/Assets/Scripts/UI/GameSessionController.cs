using UnityEngine;
using KineticShadow.Combat;
using KineticShadow.Core;
using KineticShadow.Cyberware;
using KineticShadow.World;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.UI
{
    /// <summary>
    /// Connects MainMenuManager, LoadoutUI, GameHUD, LocationManager, and Player combat systems
    /// so Play Mode opens straight into the KINETIC SHADOW Main Menu and transitions smoothly into live play.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSessionController : MonoBehaviour
    {
        [Header("UI Roots")]
        [SerializeField] private GameObject mainMenuRoot;
        [SerializeField] private GameObject gameHudRoot;
        [SerializeField] private MainMenuManager mainMenuManager;
        [SerializeField] private LoadoutUI loadoutUI;

        [Header("Gameplay References")]
        [SerializeField] private LocationManager locationManager;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private ImplantManager implantManager;
        [SerializeField] private PlayerController playerController;

        private bool isPlaying;

        private void OnEnable()
        {
            if (mainMenuManager != null)
            {
                mainMenuManager.OnPlayRequested += StartRun;
            }

            if (loadoutUI != null)
            {
                loadoutUI.OnLoadoutConfirmed += ApplyLoadout;
            }
        }

        private void OnDisable()
        {
            if (mainMenuManager != null)
            {
                mainMenuManager.OnPlayRequested -= StartRun;
            }

            if (loadoutUI != null)
            {
                loadoutUI.OnLoadoutConfirmed -= ApplyLoadout;
            }
        }

        private void Start()
        {
            EnterMenu();
        }

        private void Update()
        {
            if (WasEscapePressed())
            {
                if (isPlaying)
                {
                    EnterMenu();
                }
                else
                {
                    StartRun();
                }
            }
        }

        public void StartRun()
        {
            isPlaying = true;
            if (mainMenuRoot != null) mainMenuRoot.SetActive(false);
            if (gameHudRoot != null) gameHudRoot.SetActive(true);
            if (playerController != null) playerController.enabled = true;
            if (weaponController != null) weaponController.enabled = true;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        public void EnterMenu()
        {
            isPlaying = false;
            if (mainMenuRoot != null) mainMenuRoot.SetActive(true);
            if (gameHudRoot != null) gameHudRoot.SetActive(false);
            if (playerController != null) playerController.enabled = false;
            if (weaponController != null) weaponController.enabled = false;
            Cursor.visible = true;
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 0.02f;
        }

        public void SelectSector(int sectorIndex)
        {
            if (locationManager != null)
            {
                locationManager.ApplyLocation(sectorIndex);
            }
        }

        private void ApplyLoadout(LoadoutSelectionData loadout)
        {
            if (weaponController != null)
            {
                int weaponIdx = loadout.selectedWeapon == WeaponSelectionId.GravTetherRifle ? 1 : 0;
                weaponController.EquipWeaponByIndex(weaponIdx);
            }
        }

        private static bool WasEscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }
}
