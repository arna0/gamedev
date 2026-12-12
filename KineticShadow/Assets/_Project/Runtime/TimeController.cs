using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed class TimeController : MonoBehaviour
    {
        public bool Slow { get; set; }
        bool frozen;
        public void Freeze(bool value)
        {
            frozen = value;
            if (!value) Apply(Slow ? .08f : 1);
            else Time.timeScale = 0;
        }
        public void ResetTime() { Slow = false; Freeze(false); }
        public static void Apply(float scale)
        {
            Time.timeScale = scale;
            Time.fixedDeltaTime = .02f * scale;
        }
        void Update()
        {
            if (frozen) return;
            float target = Slow ? .08f : 1;
            float next = Mathf.Lerp(Time.timeScale, target, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            Apply(Mathf.Abs(next - target) < .001f ? target : next);
        }
        void OnDisable() => ResetTime();
    }
}
