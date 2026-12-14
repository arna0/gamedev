using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Zero-dependency procedural cyberpunk audio synthesizer (WebGL & Desktop safe).
    /// Generates crisp Slipstream time-warp bass drops, dash whooshes, weapon blasts,
    /// glass shatters, footsteps, melee impacts, and UI ticks once on Awake.
    /// </summary>
    public sealed class KineticAudio : MonoBehaviour
    {
        readonly AudioSource[] voices = new AudioSource[10];
        int nextVoice;
        EscapeGame game;
        AudioSource air, music, pulse, bells;
        int bar=-1, variation;
        float nextRefusal;
#if UNITY_EDITOR
        public AudioSource Pulse => pulse;
        public AudioSource Bells => bells;
#endif
        bool scoreStarted, scorePaused;
        AudioClip alert, heartbeat;
        AudioClip[] locationCues;
        float nextHeartbeat, nextFootfall;
        AudioClip damage, clear, tune, slideClip, counterClip, jumpClip;
#if UNITY_EDITOR
        public event System.Action<AudioClip,float,float> EffectPlayed;
        public AudioSource Score => music;
        public AudioSource Wind => air;
#endif
        AudioClip slipstreamOn, slipstreamOff, dashClip, shotClip, heavyShotClip,
            meleeClip, glassClip, stepClip, landClip, uiClickClip, slamClip,
            grabClip, kongClip, scrapeClip, grappleClip;
        public bool Enabled
        {
            get => !voices[0].mute;
            set { foreach (var voice in voices) voice.mute = !value; air.mute = music.mute = pulse.mute = bells.mute = !value; }
        }

        const int Rate = 22050;

        // score.mjs writes stereo signed PCM16 with a fixed 44-byte WAV header.
        // Loading as data bypasses WebGL's dependency on the browser AAC decoder.
        static AudioClip LoadScore()
        {
            var asset = Resources.Load<TextAsset>("NightCircuit");
            byte[] data = asset.bytes;
            int frames = (data.Length-44)/4;
            int rate = System.BitConverter.ToInt32(data,24);
            var samples = new float[frames*2];
            for (int i=0,j=44;i<samples.Length;i++,j+=2)
                samples[i] = (short)(data[j] | data[j+1]<<8) / 32768f;
            var clip = AudioClip.Create("NightCircuit",frames,2,rate,false);
            clip.SetData(samples,0);
            Resources.UnloadAsset(asset);
            return clip;
        }

        public void Init(EscapeGame owner)
        {
            game = owner;
            locationCues=new AudioClip[] {
                null, BuildSweep(.86f,164,32,.51f,true),
                BuildNoiseBurst(.92f,.57f,1450,190),
                BuildSweep(.91f,286,203,.42f,false),
                BuildSweep(1.28f,412,38,.43f,false)
            };
            alert = BuildSweep(.23f, 940f, 310f, .45f, false);
            heartbeat = BuildSweep(.22f, 94f, 46f, .37f, true);
            air = Ambience();
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0;
            music.clip = LoadScore();
            pulse=Layer(false);
            bells=Layer(true);
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            damage = BuildSweep(0.29f, 360f, 52f, 0.54f, true);
            clear = BuildSweep(0.72f, 220f, 880f, 0.45f, false);
            tune = BuildSweep(0.18f, 440f, 660f, 0.28f, false);
            slipstreamOn = BuildSweep(0.45f, 190f, 38f, 0.35f, true);
            slipstreamOff = BuildSweep(0.28f, 52f, 220f, 0.25f, false);
            dashClip = BuildNoiseBurst(0.16f, 0.45f, 650f, 180f);
            shotClip = BuildNoiseBurst(0.10f, 0.35f, 900f, 120f);
            heavyShotClip = BuildNoiseBurst(0.22f, 0.55f, 340f, 65f);
            meleeClip = BuildSweep(0.14f, 160f, 55f, 0.42f, true);
            glassClip = BuildGlassShatter(0.28f);
            stepClip = BuildSweep(.093f, 245f, 78f, .49f, true);
            slideClip = BuildNoiseBurst(.49f,.63f,720f,94f);
            counterClip = BuildSweep(.28f,1640f,790f,.43f,true);
            jumpClip = BuildSweep(.155f,112f,315f,.4f,true);
            landClip = BuildSweep(0.11f, 110f, 36f, 0.32f, true);
            slamClip = BuildSweep(0.36f, 140f, 28f, 0.65f, true);
            uiClickClip = BuildSweep(0.05f, 980f, 620f, 0.14f, false);
            grabClip = BuildSweep(0.085f, 195f, 62f, 0.56f, true);
            kongClip = BuildNoiseBurst(0.14f, 0.58f, 480f, 140f);
            scrapeClip = BuildNoiseBurst(0.18f, 0.34f, 1180f, 640f);
            grappleClip = BuildSweep(0.18f, 520f, 1480f, 0.44f, true);
        }

        public void PlaySlipstream(bool on) => Play(on ? slipstreamOn : slipstreamOff, on ? 0.85f : 0.6f, 1f);
        public void PlayDash() => Play(dashClip, 0.55f, Random.Range(0.95f, 1.15f));
        public void PlayShot(bool heavy) => Play(heavy ? heavyShotClip : shotClip, heavy ? 0.72f : 0.48f, Random.Range(0.92f, 1.08f));
        public void PlayMelee() => Play(meleeClip, 0.62f, Random.Range(0.9f, 1.15f));
        public void PlayGlass() => Play(glassClip, 0.68f, Random.Range(0.92f, 1.08f));
        public void PlayStep()
        {
            if (Time.time < nextFootfall) return;
            nextFootfall = Time.time + .07f;
            float tone = game.runner.SurfaceMu < .1f ? 1.35f : game.runner.SurfaceMu > 1 ? .76f : 1;
            Play(stepClip, .59f, tone * Random.Range(.94f,1.06f));
        }
        public void PlaySlide() => Play(slideClip,.76f,1);
        public void PlayJump() => Play(jumpClip,.71f,1);
        public void PlayGrab() => Play(grabClip, 0.62f, Random.Range(0.94f, 1.06f));
        public void PlayKong() => Play(kongClip, 0.64f, Random.Range(0.96f, 1.08f));
        public void PlayWallScrape() => Play(scrapeClip, 0.42f, Random.Range(0.92f, 1.08f));
        public void PlayGrapple() => Play(grappleClip, 0.58f, Random.Range(0.96f, 1.06f));
        public void PlayCounter(bool redirect)
        {
            Play(slamClip,.83f,1.28f);
            Play(counterClip,.79f,redirect ? 1f : .58f);
        }
        public void PlayAlert() => Play(alert,.65f,1f);

        AudioSource Ambience()
        {
            var samples = new float[Rate*4];
            var rng = new System.Random(51);
            float noise=0;
            for (int i=0; i<samples.Length; i++)
            {
                float t = i/(float)Rate;
                float wave = 2*Mathf.PI;
                noise = Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.14f);
                float edge = Mathf.Clamp01(Mathf.Min(t,4-t)*50);
                samples[i] = edge * (.38f*noise + .08f*Mathf.Sin(wave*55*t)+.055f*Mathf.Sin(wave*82*t));
            }
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = AudioClip.Create("Skyline", samples.Length, 1, Rate, false);
            source.clip.SetData(samples,0);
            source.loop = true;
            source.volume = 0;
            source.Play();
            return source;
        }

        // 96 BPM. Four bars share the master downbeat. Both voices end in silence.
        AudioSource Layer(bool high)
        {
            var layer=gameObject.AddComponent<AudioSource>();
            layer.playOnAwake=false;
            layer.loop=true;
            layer.volume=0;
            var data=new float[10*Rate];
            int[] notes={220,330,440,294,220,330,392,294};
            for (int hit=0;hit<32;hit++)
            {
                if (high && hit%4!=2 || !high && hit%8==4) continue;
                int start=hit*data.Length/32;
                int length=high ? Rate/2 : Rate/6;
                float hz=high ? notes[hit/4] : hit%2==0 ? 105 : 780;
                for (int i=0;i<length;i++)
                {
                    float t=i/(float)Rate;
                    float envelope=Mathf.Min(1,t*160)*Mathf.Exp(-t*(high ? 10 : 44))*(1-i/(float)length);
                    float phase=2*Mathf.PI*t*hz;
                    data[start+i]=envelope*(.62f*Mathf.Sin(phase)+.22f*Mathf.Sin(phase*2.02f));
                }
            }
            var clip=AudioClip.Create(high ? "Ward lights" : "Express",data.Length,1,Rate,false);
            if (clip && clip.SetData(data,0)) layer.clip=clip;
            return layer;
        }

        void MixLayers(float dt)
        {
            if (!music.clip || !pulse.clip || !bells.clip) return;
            int current=(int)(music.timeSamples/(music.clip.frequency*2.5f));
            if (current!=bar)
            {
                bar=current;
                variation=game.Level==4 ? 2 : game.Pursuit || game.InRoom ? 1 : 0;
            }
            float step=dt*.14f/.625f;
            pulse.volume=Mathf.MoveTowards(pulse.volume,variation==1 ? .14f : 0,step);
            bells.volume=Mathf.MoveTowards(bells.volume,variation==2 ? .14f : 0,step);
            if (game.reflex.Live || game.Editing) pulse.volume=bells.volume=0;
        }

        public void PlayStored() => Play(tune,.47f,1.38f);
        public void PlayQueued() => Play(uiClickClip,.34f,1.5f);
        public void PlayRefusal()
        {
            if (Time.unscaledTime<nextRefusal) return;
            nextRefusal=Time.unscaledTime+.45f;
            Play(uiClickClip,.26f,.61f);
        }

        public void StopScore()
        {
            if (scoreStarted) { music.Stop(); pulse.Stop(); bells.Stop(); }
            bar=-1;
            pulse.volume=bells.volume=0;
            scoreStarted = scorePaused = false;
            music.volume = 0;
        }

        void UpdateScore(float dt)
        {
            if (!game.Playing || game.InIntro || game.Ending)
            {
                if (scoreStarted) StopScore();
                return;
            }
            if (game.Paused || game.LessonPaused || game.ReadingWarning)
            {
                if (scoreStarted && !scorePaused)
                {
                    music.Pause(); pulse.Pause(); bells.Pause();
                    scorePaused = true;
                }
                return;
            }
            // Start on the downbeat at the selected mix level, even if the
            // first frame follows a long pause or a short batch-mode frame.
            float level = game.reflex.Live ? .095f : game.Editing || game.clock.Slow ? .19f : .36f;
            if(game.Story && !game.reflex.Live && !game.Editing && !game.clock.Slow)
                level = game.Level==0 ? .25f : game.Level==4 ? .42f : game.Pursuit ? .36f : .27f;
            if (!scoreStarted)
            {
                music.volume = level;
                double downbeat=AudioSettings.dspTime+.04;
                music.PlayScheduled(downbeat);
                if (pulse.clip && bells.clip) { pulse.PlayScheduled(downbeat); bells.PlayScheduled(downbeat); }
                scoreStarted = true;
            }
            else if (scorePaused)
            {
                music.UnPause(); pulse.UnPause(); bells.UnPause();
                scorePaused = false;
            }
            // Maintain tempo while the simulation slows. Leave room for the alert.
            MixLayers(dt);
            music.volume = game.reflex.Live ? level : Mathf.MoveTowards(music.volume, level, dt * (level < music.volume ? 6f : 1.6f));
        }

        void Update()
        {
            if (!game.runner || !game.runner.Body) return;
            float speed = Mathf.Clamp01(game.runner.SpeedMs/22);
            bool live = game.Active;
            float dt = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            float pitch = game.reflex.Live ? .48f : game.clock.Slow ? .73f : 1f;
            UpdateScore(dt);
            air.pitch = Mathf.Lerp(air.pitch, pitch * (.92f + speed*.3f), dt*8);
            air.volume = Mathf.MoveTowards(air.volume, live ? .13f+speed*.21f : .07f, dt);
            if (live && game.runner.Integrity == 1 && Time.time > nextHeartbeat)
            {
                nextHeartbeat=Time.time+.72f;
                Play(heartbeat,.65f,1);
            }
        }
        public void PlayLand(float strength) => Play(landClip, Mathf.Clamp(0.2f + strength * 0.45f, 0.2f, 0.75f), Random.Range(0.85f, 1.05f));
        public void PlaySlam() => Play(slamClip, 0.90f, 0.95f);
        public void PlayUI() => Play(uiClickClip, 0.35f, 1.0f);

        public void PlayDamage() => Play(damage, 0.75f, 1f);
        public void PlayResult(bool success) => Play(success ? clear : damage, 0.78f, success ? 1f : 0.7f);
        public void PlayLocation(int chapter)
        {
            if(chapter==0) PlayTune();
            else Play(locationCues[chapter],.66f,1f);
        }

        public void PlayTune() => Play(tune, 0.7f, 1f);

        void Play(AudioClip clip, float vol, float pitch)
        {
            if (!Enabled || !clip) return;
            var sfx = voices[nextVoice++ % voices.Length];
            sfx.Stop();
            sfx.pitch = pitch;
            sfx.clip = clip;
            sfx.volume = vol;
            sfx.Play();
#if UNITY_EDITOR
            EffectPlayed?.Invoke(clip,vol,pitch);
#endif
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
