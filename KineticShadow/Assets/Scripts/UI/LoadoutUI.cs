using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

namespace KineticShadow.UI
{
    public enum WeaponSelectionId
    {
        KineticHandcannon,
        GravTetherRifle
    }

    public enum ImplantSelectionId
    {
        DensityAnchor,
        MomentumCapacitor,
        FrictionlessChassis
    }

    [Serializable]
    public struct LoadoutSelectionData
    {
        public WeaponSelectionId selectedWeapon;
        public ImplantSelectionId primaryImplant;
        public ImplantSelectionId secondaryImplant;

        public LoadoutSelectionData(
            WeaponSelectionId weapon,
            ImplantSelectionId implantA,
            ImplantSelectionId implantB)
        {
            selectedWeapon = weapon;
            primaryImplant = implantA;
            secondaryImplant = implantB;
        }
    }

    [Serializable]
    public sealed class LoadoutConfirmedUnityEvent : UnityEvent<LoadoutSelectionData> { }

    /// <summary>
    /// Pre-run Loadout selection screen (uGUI).
    /// Enforces selecting exactly 1 Weapon and 2 Implants, then passes the resulting
    /// LoadoutSelectionData to the GameManager via both C# Action events and UnityEvents.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LoadoutUI : MonoBehaviour
    {
        private const int RequiredImplantCount = 2;

        [Serializable]
        private struct WeaponOptionBinding
        {
            public WeaponSelectionId weaponId;
            public string displayLabel;
            public UnityEngine.UI.Button button;
            public TMP_Text labelText;
        }

        [Serializable]
        private struct ImplantOptionBinding
        {
            public ImplantSelectionId implantId;
            public string displayLabel;
            public UnityEngine.UI.Button button;
            public TMP_Text labelText;
        }

        [Header("Weapon Selection (Pick 1)")]
        [SerializeField] private WeaponOptionBinding[] weaponOptions;

        [Header("Implant Selection (Pick 2)")]
        [SerializeField] private ImplantOptionBinding[] implantOptions;

        [Header("Confirmation & Status")]
        [SerializeField] private UnityEngine.UI.Button confirmLoadoutButton;
        [SerializeField] private TMP_Text selectionSummaryText;

        [Header("Terminal Styling")]
        [SerializeField] private Color unselectedColor = new Color(0.973f, 0.98f, 0.988f, 0.55f);
        [SerializeField] private Color selectedColor = new Color(0f, 0.941f, 1f, 1f); // Neon Cyan

        [Header("Events -> GameManager")]
        [SerializeField] private LoadoutConfirmedUnityEvent onLoadoutConfirmedUnityEvent;

        private WeaponSelectionId currentWeapon = WeaponSelectionId.KineticHandcannon;
        private readonly List<ImplantSelectionId> selectedImplants = new List<ImplantSelectionId>(RequiredImplantCount);

        /// <summary>C# Action event fired when the player confirms their 1-weapon + 2-implant loadout.</summary>
        public event Action<LoadoutSelectionData> OnLoadoutConfirmed;

        /// <summary>C# Action event fired whenever the pending loadout selection changes.</summary>
        public event Action<LoadoutSelectionData> OnLoadoutChanged;

        public bool IsSelectionValid => selectedImplants.Count == RequiredImplantCount;

        private void Awake()
        {
            selectedImplants.Clear();
            selectedImplants.Add(ImplantSelectionId.DensityAnchor);
            selectedImplants.Add(ImplantSelectionId.MomentumCapacitor);

            WireWeaponButtons();
            WireImplantButtons();

            if (confirmLoadoutButton != null)
            {
                confirmLoadoutButton.onClick.AddListener(ConfirmLoadout);
            }

            RefreshUI();
        }

        private void OnDestroy()
        {
            if (weaponOptions != null)
            {
                for (int i = 0; i < weaponOptions.Length; i++)
                {
                    if (weaponOptions[i].button != null)
                    {
                        weaponOptions[i].button.onClick.RemoveAllListeners();
                    }
                }
            }

            if (implantOptions != null)
            {
                for (int i = 0; i < implantOptions.Length; i++)
                {
                    if (implantOptions[i].button != null)
                    {
                        implantOptions[i].button.onClick.RemoveAllListeners();
                    }
                }
            }

            if (confirmLoadoutButton != null)
            {
                confirmLoadoutButton.onClick.RemoveListener(ConfirmLoadout);
            }
        }

        public void SelectWeapon(WeaponSelectionId weaponId)
        {
            if (currentWeapon == weaponId)
            {
                return;
            }

            currentWeapon = weaponId;
            RefreshUI();
            NotifyChangedIfValid();
        }

        public void ToggleImplant(ImplantSelectionId implantId)
        {
            int existingIdx = selectedImplants.IndexOf(implantId);
            if (existingIdx >= 0)
            {
                selectedImplants.RemoveAt(existingIdx);
            }
            else
            {
                if (selectedImplants.Count >= RequiredImplantCount)
                {
                    // FIFO replace oldest implant so switching stays single-click fast
                    selectedImplants.RemoveAt(0);
                }

                selectedImplants.Add(implantId);
            }

            RefreshUI();
            NotifyChangedIfValid();
        }

        /// <summary>
        /// Dispatches the validated 1-Weapon + 2-Implant loadout to the GameManager via events.
        /// </summary>
        public void ConfirmLoadout()
        {
            if (!IsSelectionValid)
            {
                return;
            }

            LoadoutSelectionData payload = BuildSelectionData();
            OnLoadoutConfirmed?.Invoke(payload);
            onLoadoutConfirmedUnityEvent?.Invoke(payload);
        }

        public LoadoutSelectionData BuildSelectionData()
        {
            ImplantSelectionId first = selectedImplants.Count > 0
                ? selectedImplants[0]
                : ImplantSelectionId.DensityAnchor;

            ImplantSelectionId second = selectedImplants.Count > 1
                ? selectedImplants[1]
                : ImplantSelectionId.MomentumCapacitor;

            return new LoadoutSelectionData(currentWeapon, first, second);
        }

        private void WireWeaponButtons()
        {
            if (weaponOptions == null)
            {
                return;
            }

            for (int i = 0; i < weaponOptions.Length; i++)
            {
                WeaponSelectionId capturedId = weaponOptions[i].weaponId;
                if (weaponOptions[i].button != null)
                {
                    weaponOptions[i].button.onClick.AddListener(() => SelectWeapon(capturedId));
                }
            }
        }

        private void WireImplantButtons()
        {
            if (implantOptions == null)
            {
                return;
            }

            for (int i = 0; i < implantOptions.Length; i++)
            {
                ImplantSelectionId capturedId = implantOptions[i].implantId;
                if (implantOptions[i].button != null)
                {
                    implantOptions[i].button.onClick.AddListener(() => ToggleImplant(capturedId));
                }
            }
        }

        private void RefreshUI()
        {
            if (weaponOptions != null)
            {
                for (int i = 0; i < weaponOptions.Length; i++)
                {
                    bool isSelected = weaponOptions[i].weaponId == currentWeapon;
                    TMP_Text txt = ResolveLabel(weaponOptions[i].labelText, weaponOptions[i].button);
                    if (txt != null)
                    {
                        string title = string.IsNullOrEmpty(weaponOptions[i].displayLabel)
                            ? weaponOptions[i].weaponId.ToString()
                            : weaponOptions[i].displayLabel;
                        txt.text = isSelected ? $"> [X] {title}" : $"  [ ] {title}";
                        txt.color = isSelected ? selectedColor : unselectedColor;
                    }
                }
            }

            if (implantOptions != null)
            {
                for (int i = 0; i < implantOptions.Length; i++)
                {
                    bool isSelected = selectedImplants.Contains(implantOptions[i].implantId);
                    TMP_Text txt = ResolveLabel(implantOptions[i].labelText, implantOptions[i].button);
                    if (txt != null)
                    {
                        string title = string.IsNullOrEmpty(implantOptions[i].displayLabel)
                            ? implantOptions[i].implantId.ToString()
                            : implantOptions[i].displayLabel;
                        txt.text = isSelected ? $"> [X] {title}" : $"  [ ] {title}";
                        txt.color = isSelected ? selectedColor : unselectedColor;
                    }
                }
            }

            if (confirmLoadoutButton != null)
            {
                confirmLoadoutButton.interactable = IsSelectionValid;
            }

            if (selectionSummaryText != null)
            {
                selectionSummaryText.text = IsSelectionValid
                    ? $"LOADOUT READY // WPN: {currentWeapon} | IMP: {selectedImplants[0]} + {selectedImplants[1]}"
                    : $"SELECT {RequiredImplantCount} IMPLANTS ({selectedImplants.Count}/{RequiredImplantCount})";
            }
        }

        private void NotifyChangedIfValid()
        {
            if (IsSelectionValid)
            {
                OnLoadoutChanged?.Invoke(BuildSelectionData());
            }
        }

        private static TMP_Text ResolveLabel(TMP_Text explicitLabel, UnityEngine.UI.Button button)
        {
            if (explicitLabel != null)
            {
                return explicitLabel;
            }

            return button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        }
    }
}
