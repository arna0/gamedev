using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Handles Sandevistan time dilation (smooth 0.12x world slowdown with synchronized fixedDeltaTime)
    /// plus crisp unscaled Hit-Stop micro-freezes on heavy impacts and Sandevistan activation.
    /// </summary>
    public sealed class TimeController : MonoBehaviour
    {
        public bool Slow { get; set; }
        public float CurrentScale => Time.timeScale;
        public const float SandevistanScale = 0.12f;

        bool frozen;
        float hitStopRemaining;

        public void Freeze(bool value)
        {
            frozen = value;
            if (!value)
            {
                hitStopRemaining = 0f;
                Apply(Slow ? SandevistanScale : 1f);
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        public void HitStop(float unscaledSeconds)
        {
            if (frozen) return;
            hitStopRemaining = Mathf.Max(hitStopRemaining, Mathf.Clamp(unscaledSeconds, 0.01f, 0.12f));
        }

        public void ResetTime()
        {
            Slow = false;
            hitStopRemaining = 0f;
            Freeze(false);
        }

        public static void Apply(float scale)
        {
            float clamped = Mathf.Clamp(scale, 0.02f, 1f);
            Time.timeScale = clamped;
            Time.fixedDeltaTime = 0.02f * clamped;
        }

        void Update()
        {
            if (frozen) return;

            if (hitStopRemaining > 0f)
            {
                hitStopRemaining -= Time.unscaledDeltaTime;
                Time.timeScale = 0.02f;
                Time.fixedDeltaTime = 0.02f * 0.02f;
                return;
            }

            float target = Slow ? SandevistanScale : 1f;
            float rate = Slow ? 22f : 14f;
            float next = Mathf.Lerp(Time.timeScale, target, 1f - Mathf.Exp(-rate * Time.unscaledDeltaTime));
            Apply(Mathf.Abs(next - target) < 0.002f ? target : next);
        }

        void OnDisable() => ResetTime();
    }
}
