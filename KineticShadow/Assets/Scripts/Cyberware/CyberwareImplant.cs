using UnityEngine;

namespace KineticShadow.Cyberware
{
    /// <summary>
    /// Base MonoBehaviour for modular CyberwareImplant components managed by ImplantManager.
    /// </summary>
    public abstract class CyberwareImplant : MonoBehaviour, IImplant
    {
        [SerializeField] private string implantName = "Cyberware Implant";

        protected ImplantContext Context { get; private set; }
        protected bool IsInstalled { get; private set; }

        public string ImplantName => implantName;
        public abstract bool IsActive { get; }

        public virtual void OnInstall(ImplantContext context)
        {
            Context = context;
            IsInstalled = true;
        }

        public virtual void OnUninstall()
        {
            IsInstalled = false;
        }

        public virtual void TickUpdate(float deltaTime) { }
        public virtual void TickFixedUpdate(float fixedDeltaTime) { }
    }
}
