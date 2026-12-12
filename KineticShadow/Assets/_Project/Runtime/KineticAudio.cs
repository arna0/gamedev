using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Zero-dependency procedural cyberpunk audio synthesizer (WebGL & Desktop safe).
    /// Generates crisp Sandevistan time-warp bass drops, dash whooshes, weapon blasts,
    /// glass shatters, footsteps, melee impacts, and UI ticks once on Awake.
    /// </summary>
    public sealed class KineticAudio : MonoBehaviour
    {
        AudioSource sfx;
        AudioClip sandevistanOn, sandevistanOff, dashClip, shotClip, heavyShotClip,
            meleeClip, glassClip, stepClip, landClip, uiClickClip, slamClip;
        public bool Enabled { get; set; } = true;

        const int Rate = 22050;

        public void Init()
        {
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;

            sandevistanOn = BuildSweep(0.45f, 190f, 38f, 0.35f, true);
            sandevistanOff = BuildSweep(0.28f, 52f, 220f, 0.25f, false);
            dashClip = BuildNoiseBurst(0.16f, 0.45f, 650f, 180f);
            shotClip = BuildNoiseBurst(0.10f, 0.35f, 900f, 120f);
            heavyShotClip = BuildNoiseBurst(0.22f, 0.55f, 340f, 65f);
            meleeClip = BuildSweep(0.14f, 160f, 55f, 0.42f, true);
            glassClip = BuildGlassShatter(0.28f);
            stepClip = BuildNoiseBurst(0.04f, 0.16f, 300f, 90f);
            landClip = BuildSweep(0.11f, 110f, 36f, 0.32f, true);
            slamClip = BuildSweep(0.36f, 140f, 28f, 0.65f, true);
            uiClickClip = BuildSweep(0.05f, 980f, 620f, 0.14f, false);
        }

        public void PlaySandevistan(bool on) => Play(on ? sandevistanOn : sandevistanOff, on ? 0.85f : 0.6f, 1f);
        public void PlayDash() => Play(dashClip, 0.55f, Random.Range(0.95f, 1.15f));
        public void PlayShot(bool heavy) => Play(heavy ? heavyShotClip : shotClip, heavy ? 0.72f : 0.48f, Random.Range(0.92f, 1.08f));
        public void PlayMelee() => Play(meleeClip, 0.62f, Random.Range(0.9f, 1.15f));
        public void PlayGlass() => Play(glassClip, 0.68f, Random.Range(0.92f, 1.08f));
        public void PlayStep() => Play(stepClip, 0.22f, Random.Range(0.85f, 1.18f));
        public void PlayLand(float strength) => Play(landClip, Mathf.Clamp(0.2f + strength * 0.45f, 0.2f, 0.75f), Random.Range(0.85f, 1.05f));
        public void PlaySlam() => Play(slamClip, 0.90f, 0.95f);
        public void PlayUI() => Play(uiClickClip, 0.35f, 1.0f);

        void Play(AudioClip clip, float vol, float pitch)
        {
            if (!Enabled || !sfx || !clip) return;
            sfx.pitch = pitch;
            sfx.PlayOneShot(clip, vol);
        }

        static AudioClip BuildSweep(float seconds, float f0, float f1, float amp, bool punchNoise)
        {
            int n = Mathf.Max(64, Mathf.RoundToInt(Rate * seconds));
            var data = new float[n];
            float phase = 0f;
            var rng = new System.Random(101);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float freq = Mathf.Lerp(f0, f1, Mathf.Pow(t, 0.65f));
                phase += 2f * Mathf.PI * freq / Rate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 18f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.5f);
                float sig = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 0.5f) * 0.25f;
                if (punchNoise && t < 0.25f)
                    sig += ((float)rng.NextDouble() * 2f - 1f) * (1f - t * 4f) * 0.45f;
                data[i] = Mathf.Clamp(sig * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("Sweep", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildNoiseBurst(float seconds, float amp, float toneHz, float endHz)
        {
            int n = Mathf.Max(64, Mathf.RoundToInt(Rate * seconds));
            var data = new float[n];
            var rng = new System.Random(202);
            float phase = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, noise, Mathf.Lerp(0.45f, 0.08f, t));
                float freq = Mathf.Lerp(toneHz, endHz, t);
                phase += 2f * Mathf.PI * freq / Rate;
                float env = Mathf.Pow(1f - t, 2.0f);
                data[i] = Mathf.Clamp((lp * 0.65f + Mathf.Sin(phase) * 0.35f) * env * amp, -1f, 1f);
            }
            var clip = AudioClip.Create("Noise", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip BuildGlassShatter(float seconds)
        {
            int n = Mathf.Max(64, Mathf.RoundToInt(Rate * seconds));
            var data = new float[n];
            var rng = new System.Random(303);
            float[] freqs = { 2600f, 3450f, 4120f, 5280f, 6400f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float s = ((float)rng.NextDouble() * 2f - 1f) * 0.35f;
                for (int k = 0; k < freqs.Length; k++)
                    s += Mathf.Sin(2f * Mathf.PI * freqs[k] * (i / (float)Rate)) * 0.14f;
                float env = Mathf.Pow(1f - t, 1.8f);
                data[i] = Mathf.Clamp(s * env * 0.55f, -1f, 1f);
            }
            var clip = AudioClip.Create("Glass", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
