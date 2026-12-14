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
        bool Aiming => Focus || game && game.Editing && game.selectedPlatform.IsLauncher;
        float ramp, recovery;
        float RunningScale => recovery>0 ? Mathf.Lerp(Pace,1f,Mathf.Clamp01(recovery/.16f)) :
            Mathf.SmoothStep(tutorial>0 ? .45f : Pace,.2f,ramp);

        public void ResolveImpulse()
        {
            tutorial=ramp=0;
            recovery=.26f;
            impulseFrame=Time.frameCount;
            hitStopRemaining=.04f;
            Time.timeScale=0;
        }
        public bool Slow { get; set; }
        public float WorldTimeScale { get; private set; } = 1f;
        public const float SandevistanWorldScale = 0.12f;

        public bool Focus { get; set; }
        float tutorial;
        public void Teach() => tutorial = 0.8f;
        bool frozen;
        float hitStopRemaining;
        int impulseFrame=-1;

        public void Freeze(bool value)
        {
            frozen = value;
            if (!value)
            {
                Time.timeScale = hitStopRemaining>0 ? 0 : RunningScale;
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
            impulseFrame=-1;
            ramp=recovery=tutorial = 0;
            WorldTimeScale = 1f;
            hitStopRemaining = 0f;
            Freeze(false);
        }

        void Update()
        {
            if (frozen || impulseFrame==Time.frameCount) return;

            float dt=EscapeGame.RealStep;
            if (hitStopRemaining>0f)
            {
                hitStopRemaining-=dt;
                if (hitStopRemaining>0)
                {
                    Time.timeScale=0;
                    return;
                }
            }
            else recovery=Mathf.Max(0,recovery-dt);
            if (Aiming) recovery=0;
            ramp=Aiming ? Mathf.MoveTowards(ramp,1,dt/.095f) : 0;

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
