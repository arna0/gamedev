using UnityEngine;

namespace KineticShadow.Escape
{
    // Pace changes real reaction time while the simulation keeps its 20 ms step.
    // Slipstream applies a separate multiplier to the surrounding world.
    public sealed class TimeController : MonoBehaviour
    {
        EscapeGame game;
        void Awake() => game=GetComponent<EscapeGame>();
        public float Pace => game && game.Playing && game.CalmRun ? .68f : 1f;
        float RunningScale => Focus ? .14f : tutorial>0 ? .45f : Pace;
        public bool Slow { get; set; }
        public float WorldTimeScale { get; private set; } = 1f;
        public const float SandevistanWorldScale = 0.12f;

        public bool Focus { get; set; }
        float tutorial;
        public void Teach() => tutorial = 0.8f;
        bool frozen;
        float hitStopRemaining;

        public void Freeze(bool value)
        {
            frozen = value;
            if (!value)
            {
                hitStopRemaining = 0f;
                Time.timeScale = RunningScale;
                Time.fixedDeltaTime = 0.02f;
            }
            else
            {
                Time.timeScale = 0f;
            }
        }

        public void HitStop(float unscaledSeconds)
        {
            if (frozen) return;
            hitStopRemaining = Mathf.Max(hitStopRemaining, Mathf.Clamp(unscaledSeconds, 0.01f, 0.10f));
        }

        public void ResetTime()
        {
            Slow = Focus = false;
            tutorial = 0;
            WorldTimeScale = 1f;
            hitStopRemaining = 0f;
            Freeze(false);
        }

        void Update()
        {
            if (frozen) return;

            if (hitStopRemaining > 0f)
            {
                hitStopRemaining -= Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
                Time.timeScale = 0.02f;
                Time.fixedDeltaTime = 0.02f * 0.02f;
                return;
            }

            // Keep the same simulation step in focus to preserve measured trajectories.
            if (tutorial > 0f) tutorial -= Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            Time.timeScale = RunningScale;
            Time.fixedDeltaTime = 0.02f;

            float target = Slow ? SandevistanWorldScale : 1f;
            float rate = Slow ? 24f : 14f;
            float next = Mathf.Lerp(WorldTimeScale, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
            WorldTimeScale = Mathf.Abs(next - target) < 0.002f ? target : next;
        }

        void OnDisable()
        {
            Time.timeScale=1;
            Time.fixedDeltaTime=.02f;
        }
    }
}
