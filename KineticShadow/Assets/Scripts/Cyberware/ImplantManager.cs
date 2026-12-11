using System;
using System.Collections.Generic;
using UnityEngine;
using KineticShadow.Core;

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Attached to the Player to manage active CyberwareImplant components (and any IImplant implementations).
    /// Handles installation, lifecycle ticking, and clean teardown of runtime physical law modifications.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class ImplantManager : MonoBehaviour
    {
        [Header("Equipped Cyberware Implants")]
        [Tooltip("Explicit CyberwareImplant components to install on Awake. If empty, auto-discovers implants on this GameObject and children.")]
        [SerializeField] private List<CyberwareImplant> startingImplants = new List<CyberwareImplant>();

        private readonly List<IImplant> activeImplants = new List<IImplant>();

        private ImplantContext context;

        public IReadOnlyList<IImplant> ActiveImplants => activeImplants;

        public event Action<IImplant> OnImplantInstalled;
        public event Action<IImplant> OnImplantUninstalled;

        private void Awake()
        {
            PlayerController player = GetComponent<PlayerController>();
            DashAbility dash = GetComponent<DashAbility>();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            Collider2D col = GetComponent<Collider2D>();

            context = new ImplantContext(player, dash, rb, col);

            DiscoverAndInstallStartingImplants();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < activeImplants.Count; i++)
            {
                activeImplants[i].TickUpdate(dt);
            }
        }

        private void FixedUpdate()
        {
            float fdt = Time.fixedDeltaTime;
            for (int i = 0; i < activeImplants.Count; i++)
            {
                activeImplants[i].TickFixedUpdate(fdt);
            }
        }

        private void OnDisable()
        {
            UninstallAll();
        }

        public bool InstallImplant(IImplant implant)
        {
            if (implant == null || activeImplants.Contains(implant))
            {
                return false;
            }

            activeImplants.Add(implant);
            implant.OnInstall(context);
            OnImplantInstalled?.Invoke(implant);
            return true;
        }

        public bool UninstallImplant(IImplant implant)
        {
            if (implant == null || !activeImplants.Remove(implant))
            {
                return false;
            }

            implant.OnUninstall();
            OnImplantUninstalled?.Invoke(implant);
            return true;
        }

        public T GetImplant<T>() where T : class, IImplant
        {
            for (int i = 0; i < activeImplants.Count; i++)
            {
                if (activeImplants[i] is T typed)
                {
                    return typed;
                }
            }

            return null;
        }

        public void UninstallAll()
        {
            for (int i = activeImplants.Count - 1; i >= 0; i--)
            {
                IImplant implant = activeImplants[i];
                activeImplants.RemoveAt(i);
                implant.OnUninstall();
                OnImplantUninstalled?.Invoke(implant);
            }
        }

        private void DiscoverAndInstallStartingImplants()
        {
            if (startingImplants != null && startingImplants.Count > 0)
            {
                for (int i = 0; i < startingImplants.Count; i++)
                {
                    InstallImplant(startingImplants[i]);
                }
            }

            if (activeImplants.Count == 0)
            {
                CyberwareImplant[] discovered = GetComponentsInChildren<CyberwareImplant>(true);
                for (int i = 0; i < discovered.Length; i++)
                {
                    InstallImplant(discovered[i]);
                }
            }
        }
    }
}
