using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Full cyberpunk FX, unmistakable Sandevistan post-processing, directional trauma camera shake,
    /// hit-stop micro-freezes, expanding shockwave rings, weapon muzzle cones + ejected brass sparks,
    /// physics spark bursts, and pooled SI world popups.
    /// </summary>
    public sealed class KineticFXManager : MonoBehaviour
    {
        public Art art;
        public float SandevistanBlend => sandevistanBlend;
        public float SpeedLineAlpha => speedLineAlpha;

        EscapeGame game;
        Volume volume;
        Bloom bloom;
        ChromaticAberration fringe;
        Vignette vignette;
        LensDistortion lens;
        ColorAdjustments colorGrading;
        Light2D flash;
        SpriteRenderer halo, muzzleCone;
        ParticleSystem sparkSystem, shellSystem;
        Sprite ringSprite;

        float trauma, pulse, muzzleFade, sandevistanBlend, sandevistanPulse, speedLineAlpha;
        Vector2 shakeDir;

        readonly SpriteRenderer[] ringPool = new SpriteRenderer[10];
        readonly float[] ringAge = new float[10];
        readonly float[] ringMaxScale = new float[10];
        int ringCursor;

        readonly TextMeshPro[] popupPool = new TextMeshPro[12];
        readonly float[] popupAge = new float[12];
        readonly Vector3[] popupVel = new Vector3[12];
        readonly Color[] popupBaseCol = new Color[12];
        int popupCursor;

        public Vector3 Shake
        {
            get
            {
                if (!game || !game.shake || game.Relaxed || game.ReducedFX || game.reflex.Live || trauma <= 0.001f) return Vector3.zero;
                float t = trauma * trauma;
                float n = Time.unscaledTime * 42f;
                float x = (Mathf.PerlinNoise(n, 0.3f) - 0.5f) * 0.58f * t + shakeDir.x * t * 0.16f;
                float y = (Mathf.PerlinNoise(0.7f, n) - 0.5f) * 0.58f * t + shakeDir.y * t * 0.16f;
                return new Vector3(x, y, 0f);
            }
        }

        public float CameraZoomOffset
        {
            get
            {
                if (!game || !game.runner) return 0f;
                float speed = game.runner.Body ? game.runner.Body.linearVelocity.magnitude : 0f;
                float speedZoom = Mathf.InverseLerp(8.5f, 22f, speed) * 0.76f;
                float sandyZoom = -sandevistanBlend * 0.62f;
                return speedZoom + sandyZoom;
            }
        }

        public void Init(EscapeGame owner)
        {
            game = owner;
            art = gameObject.AddComponent<Art>();
            art.Init(game.unlit);
            for (int i=0;i<fragments.Length;i++)
            {
                fragments[i].Sprite=Art.Shape(transform,art.taper,0,0,.045f+i%3*.014f,.13f+i%4*.037f,Art.Steel,12);
                fragments[i].Sprite.enabled=false;
            }

            var sky = Art.Node(transform, "Overcast").gameObject.AddComponent<Light2D>();
            sky.lightType = Light2D.LightType.Global;
            sky.color = new Color(0.84f, 0.80f, 0.94f);
            sky.intensity = 0.86f;

            flash = Art.Node(transform, "Pulse").gameObject.AddComponent<Light2D>();
            flash.lightType = Light2D.LightType.Point;
            flash.pointLightOuterRadius = 6.2f;
            flash.intensity = 0f;
            halo = Art.Shape(flash.transform, art.glow, 0, 0, 3.4f, 3.4f, Color.clear, 7);

            muzzleCone = Art.Shape(transform, art.beam, 0, 0, 0.55f, 1.45f, Color.clear, 14);
            muzzleCone.enabled = false;

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            bloom = volume.profile.Add<Bloom>(true);
            bloom.threshold.value = 0.64f;
            bloom.scatter.value = 0.74f;
            vignette = volume.profile.Add<Vignette>(true);
            vignette.smoothness.value = 0.56f;
            fringe = volume.profile.Add<ChromaticAberration>(true);
            lens = volume.profile.Add<LensDistortion>(true);
            colorGrading = volume.profile.Add<ColorAdjustments>(true);
            colorGrading.contrast.value = 10f;
            colorGrading.saturation.value = 6f;
            colorGrading.colorFilter.value = Color.white;

            ringSprite = CreateRingSprite();
            for (int i = 0; i < traces.Length; i++)
            {
                var sprite = Art.Shape(transform, art.oval, 0, 0, 1, 1, Color.clear, 8, 0, game.unlit);
                sprite.enabled = false;
                traces[i].Sprite = sprite;
            }
            for (int i = 0; i < ringPool.Length; i++)
            {
                var r = Art.Shape(transform, ringSprite, 0, 0, 1, 1, Color.clear, 14);
                r.gameObject.name = "Shockwave_" + i;
                r.enabled = false;
                ringPool[i] = r;
                ringAge[i] = 1f;
            }

            SetupPopups();
            SetupSparks();
            SetupShells();
        }

        void SetupPopups()
        {
            for (int i = 0; i < popupPool.Length; i++)
            {
                var go = Art.Node(transform, "PhysicsPopup_" + i).gameObject;
                var tmp = go.AddComponent<TextMeshPro>();
                if (game.font) tmp.font = game.font;
                tmp.fontSize = 3.1f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.sortingOrder = 24;
                tmp.raycastTarget = false;
                tmp.enabled = false;
                popupPool[i] = tmp;
                popupAge[i] = 1f;
            }
        }

        public void Popup(Vector3 worldPos, string text, Color tint)
        {
            var tmp = popupPool[popupCursor];
            if (!tmp) return;
            tmp.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            tmp.text = text;
            tmp.color = tint;
            tmp.enabled = true;
            popupAge[popupCursor] = 0f;
            popupVel[popupCursor] = new Vector3(Random.Range(-0.45f, 0.45f), 1.45f, 0f);
            popupBaseCol[popupCursor] = tint;
            popupCursor = (popupCursor + 1) % popupPool.Length;
        }

        public void MuzzleFlash(Vector2 pos, Vector2 dir, Color tint)
        {
            Flash(pos, tint);
            Sparks(pos, tint, 6);
            if (muzzleCone)
            {
                float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                muzzleCone.transform.SetPositionAndRotation(pos + dir * 0.45f, Quaternion.Euler(0f, 0f, ang));
                muzzleCone.color = tint * 1.8f;
                muzzleCone.enabled = true;
                muzzleFade = 1f;
            }
            if (shellSystem)
            {
                shellSystem.transform.position = pos - dir * 0.25f;
                shellSystem.Emit(1);
            }
        }

        Sprite CreateRingSprite()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f;
                float ring = Mathf.Exp(-Mathf.Pow((d - 0.86f) / 0.065f, 2f));
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(ring * 255f), 0, 255);
                px[y * s + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, s, s), Vector2.one * 0.5f, s, 0, SpriteMeshType.FullRect);
        }

        void SetupSparks()
        {
            var go = Art.Node(transform, "Sparks").gameObject;
            sparkSystem = go.AddComponent<ParticleSystem>();
            sparkSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparkSystem.main;
            main.useUnscaledTime=true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 13.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.gravityModifier = 1.6f;
            main.maxParticles = 180;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = sparkSystem.emission; emission.rateOverTime = 0f;
            var shape = sparkSystem.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 0.08f;
            var r = sparkSystem.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.045f; r.lengthScale = 1.8f;
            r.sharedMaterial = art.streak; r.sortingOrder = 16;
        }

        void SetupShells()
        {
            var go = Art.Node(transform, "EjectedShells").gameObject;
            shellSystem = go.AddComponent<ParticleSystem>();
            shellSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = shellSystem.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 4.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.065f);
            main.gravityModifier = 2.4f;
            main.startColor = new Color(1f, 0.78f, 0.42f, 0.95f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 32;
            var em = shellSystem.emission; em.rateOverTime = 0f;
            var sh = shellSystem.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 32f; sh.radius = 0.04f; sh.rotation = new Vector3(-75f, 0f, 0f);
            var r = shellSystem.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = art.streak; r.sortingOrder = 13;
        }

        public void HitStop(float unscaledSeconds)
        {
            if (game && game.clock) game.clock.HitStop(unscaledSeconds);
        }

        public void SandevistanBurst(Vector2 position)
        {
            sandevistanPulse = 1f;
            trauma = Mathf.Max(trauma, 0.82f);
            Flash(position, Art.NeonPurple);
            Shockwave(position, Art.NeonPurple, 9.2f);
            Shockwave(position, Art.NeonLavender, 5.6f);
            Shockwave(position, Art.Signal, 3.2f);
            Sparks(position, Art.NeonPurple, 26);
            Popup(position + Vector2.up * 1.45f, "SLIPSTREAM // 0.12x WORLD", Art.NeonLavender);
            HitStop(0.045f);
        }

        public void Shockwave(Vector2 position, Color tint, float maxScale = 4.2f)
        {
            var r = ringPool[ringCursor];
            if (!r) return;
            r.transform.position = new Vector3(position.x, position.y, 0f);
            r.transform.localScale = Vector3.one * 0.35f;
            r.color = tint * 1.5f;
            r.enabled = true;
            ringAge[ringCursor] = 0f;
            ringMaxScale[ringCursor] = maxScale;
            ringCursor = (ringCursor + 1) % ringPool.Length;
        }

        // World-space boot marks share a bounded pool. Drops follow district gravity.
        struct BootTrace
        {
            public SpriteRenderer Sprite;
            public Vector2 Origin, Velocity;
            public Color Tint;
            public float Start, Life, Length, Width;
        }
        readonly BootTrace[] traces = new BootTrace[28];
        int traceCursor;
        float nextSkid;
        KineticRunner.Move lastMotion;
        bool ShowContacts => game.Active && !game.ReducedFX && !game.reflex.Live && !game.ReadingWarning;

        void Spray(Vector2 point, float speed, float force, int count, bool sparks)
        {
            float direction = Mathf.Abs(speed) > .2f ? Mathf.Sign(speed) : game.runner.Facing;
            float kick = Mathf.Min(5, Mathf.Abs(speed) * .25f) + force * 2;
            for (int i = 0; i < count; i++)
            {
                ref var t = ref traces[traceCursor];
                traceCursor = (traceCursor + 1) % traces.Length;
                // Vary each fan without consuming gameplay's random sequence.
                float f = Mathf.Repeat(traceCursor * .618034f, 1);
                float lift = Mathf.Repeat(traceCursor * .382f + i * .35f, 1);
                float side = !sparks && force > .56f && i % 3 == 0 ? direction : -direction;
                t.Origin = point + new Vector2(side * f * .13f, .028f);
                t.Start = Time.time;
                t.Velocity = new Vector2(side * kick * (.34f + f), (.45f + lift * 1.75f) * (.6f + force));
                t.Life = .105f + lift * .095f + force * .05f;
                t.Sprite.sprite = sparks ? art.taper : art.oval;
                t.Tint = sparks ? Color.Lerp(Art.NeonPurple, Art.NeonLavender, f)
                    : game.rain ? new Color(.68f, .82f, 1, .76f) : new Color(.63f, .56f, .72f, .54f);
                t.Length = sparks ? .16f + .21f * f : game.rain ? .055f + .08f * lift : .08f;
                // Taper's source aspect is 1:3. Compensate so the sparks stay visible.
                t.Width = sparks ? .082f + .034f * f : game.rain ? .028f + .022f * f : .06f;
                t.Sprite.enabled = true;
                DrawTrace(ref t, 0);
            }
        }

        public void FootContact(Vector2 point, Vector2 velocity, float intensity)
        {
            if (!ShowContacts) return;
            float force = Mathf.Clamp01(intensity);
            Spray(point, velocity.x, force, 2 + Mathf.RoundToInt(force * 6), false);
            if (!game.rain) return;
            ref var ripple = ref traces[traceCursor];
            traceCursor = (traceCursor + 1) % traces.Length;
            ripple.Origin = point;
            ripple.Start = Time.time;
            ripple.Life = .15f + .09f * force;
            ripple.Length = .52f + .9f * force;
            ripple.Tint = new Color(.71f, .79f, 1, .52f);
            ripple.Sprite.sprite = ringSprite;
            ripple.Sprite.enabled = true;
            DrawTrace(ref ripple, 0);
        }

        public void RailSparks(Vector2 point, Vector2 velocity)
        {
            if (ShowContacts) Spray(point, velocity.x, .48f, 3, true);
        }

        void DrawTrace(ref BootTrace t, float age)
        {
            float u = age / t.Life;
            if (u >= 1) { t.Sprite.enabled = false; return; }
            var tr = t.Sprite.transform;
            if (t.Sprite.sprite == ringSprite)
            {
                float span = t.Length * (1 - .8f * (1 - u) * (1 - u));
                tr.SetPositionAndRotation(t.Origin, Quaternion.identity);
                tr.localScale = new Vector3(span, .13f * span, 1);
            }
            else
            {
                Vector2 dv = Physics2D.gravity * age;
                Vector2 p = t.Origin + (t.Velocity + .5f * dv) * age;
                if (p.y < t.Origin.y - .02f) { t.Sprite.enabled = false; return; }
                Vector2 v = t.Velocity + dv;
                float angle = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg - 90;
                tr.SetPositionAndRotation(p, Quaternion.Euler(0, 0, angle));
                tr.localScale = new Vector3(t.Width, t.Length * (1 - .56f * u), 1);
            }
            Color tint = t.Tint;
            tint.a *= 1 - u * u;
            t.Sprite.color = tint;
        }

        void AdvanceContacts()
        {
            var r = game.runner;
            bool show = ShowContacts && r && r.Body;
            for (int i = 0; i < traces.Length; i++)
            {
                ref var t = ref traces[i];
                if (!t.Sprite.enabled) continue;
                if (!show) t.Sprite.enabled = false;
                else DrawTrace(ref t, Time.time - t.Start);
            }
            if (!show) { lastMotion = r ? r.Motion : KineticRunner.Move.Idle; return; }
            var velocity = r.Body.linearVelocity;
            var foot = r.Body.position + Vector2.down * .89f;
            if (r.Motion != lastMotion)
            {
                if (r.Motion == KineticRunner.Move.Dash)
                    Spray(foot, velocity.x, .85f, 6, true);
                else if (r.Motion == KineticRunner.Move.Vault)
                    FootContact(foot, velocity, .54f);
                lastMotion = r.Motion;
            }
            if (r.Low && r.Grounded && Mathf.Abs(velocity.x) > 3 && Time.time >= nextSkid)
            {
                Spray(foot, velocity.x, .28f, 3, !game.rain);
                nextSkid = Time.time + .06f;
            }
        }

        // Cosmetic fragments use a bounded ring and the current district's gravity.
        // No scene bodies, collision callbacks or allocations per broken pane.
        struct Fragment
        {
            public SpriteRenderer Sprite;
            public Vector2 Position,Velocity;
            public float Angle,Spin,Life;
        }
        readonly Fragment[] fragments=new Fragment[36];
        int shardCursor;
        Transform shardStage;
        public void ClearGlass()
        {
            foreach (var t in traces) if (t.Sprite) t.Sprite.enabled = false;
            lastMotion = KineticRunner.Move.Idle;
            nextSkid = 0;
            foreach(var piece in fragments) if(piece.Sprite) piece.Sprite.enabled=false;
            shardCursor=0;
            shardStage=null;
        }

        public void ScatterGlass(Vector2 origin,Vector2 incoming)
        {
            shardStage=game.stage;
            int count=game.ReducedFX ? 4 : 12;
            Vector2 axis=incoming.sqrMagnitude>.01f ? incoming.normalized : Vector2.right;
            Vector2 normal=new Vector2(-axis.y,axis.x);
            float speed=Mathf.Clamp(incoming.magnitude*.42f,3,11);
            for(int i=0;i<count;i++)
            {
                ref var piece=ref fragments[shardCursor];
                shardCursor=(shardCursor+1)%fragments.Length;
                float spread=(i*7%count)/(float)(count-1)-.5f;
                piece.Position=origin+Vector2.up*(spread*1.72f);
                piece.Velocity=axis*(speed*(.57f+.14f*(i%5)))+normal*(spread*9)+Vector2.up*2;
                piece.Life=.55f+.087f*(i%5);
                piece.Angle=i*37;
                piece.Spin=(i%2==0 ? 1 : -1)*(160+i*24);
                piece.Sprite.color=i%3==0 ? Art.NeonPurple : i%3==1 ? Art.NeonLavender : Art.Steel;
                piece.Sprite.transform.position=piece.Position;
                piece.Sprite.enabled=true;
            }
        }

        void AdvanceGlass()
        {
            if(!shardStage) return;
            if(shardStage!=game.stage) { ClearGlass(); return; }
            float dt=Time.deltaTime;
            for(int i=0;i<fragments.Length;i++)
            {
                ref var piece=ref fragments[i];
                if(!piece.Sprite.enabled) continue;
                piece.Life-=dt;
                if(piece.Life<=0) { piece.Sprite.enabled=false; continue; }
                piece.Position+=piece.Velocity*dt+Physics2D.gravity*(.5f*dt*dt);
                piece.Velocity+=Physics2D.gravity*dt;
                piece.Angle+=piece.Spin*dt;
                piece.Sprite.transform.SetPositionAndRotation(piece.Position,Quaternion.Euler(0,0,piece.Angle));
                var tint=piece.Sprite.color;
                tint.a=Mathf.Clamp01(piece.Life*4)*(game.reflex.Live || game.Editing ? .14f : 1);
                piece.Sprite.color=tint;
            }
        }

        public void Sparks(Vector2 position, Color tint, int count = 10)
        {
            if (game.ReducedFX) count = Mathf.Max(1,count/3);
            if (!sparkSystem) return;
            sparkSystem.transform.position = new Vector3(position.x, position.y, 0f);
            var main = sparkSystem.main;
            main.startColor = tint * 1.45f;
            sparkSystem.Emit(count);
        }

        public void Impact(Vector2 position, float impulse, Vector2 direction = default)
        {
            float power = Mathf.Clamp01(impulse / 15f);
            trauma = Mathf.Clamp01(Mathf.Max(trauma, power * 0.95f));
            if (direction.sqrMagnitude > 0.01f) shakeDir = direction.normalized;
            else shakeDir = Random.insideUnitCircle.normalized;

            if (impulse > 5.5f)
            {
                Color c = impulse > 14f ? Art.Signal : Art.NeonPurple;
                Flash(position, c);
                Sparks(position, c, Mathf.Clamp(Mathf.RoundToInt(impulse), 6, 20));
            }
            if (impulse > 12f)
            {
                Shockwave(position, impulse > 18f ? Art.Signal : Art.NeonPurple, Mathf.Clamp(impulse * 0.28f, 2.5f, 6.8f));
                HitStop(0.030f);
            }
        }

        public void Flash(Vector2 position, Color tint)
        {
            flash.transform.position = position;
            flash.color = tint;
            pulse = 1f;
        }

        public LineRenderer Line(Transform t, float width, Color color)
        {
            var line = Art.Node(t, "Trace").gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = art.streak;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.sortingOrder = 9;
            line.positionCount = 2;
            line.enabled = false;
            return line;
        }

        public TrailRenderer Trail(Transform t, float seconds, float width)
        {
            var tr = t.gameObject.AddComponent<TrailRenderer>();
            tr.sharedMaterial = art.streak;
            tr.time = seconds;
            tr.startWidth = width;
            tr.endWidth = 0;
            tr.startColor = Art.NeonPurple;
            tr.endColor = Color.clear;
            tr.sortingOrder = 3;
            tr.minVertexDistance = 0.06f;
            return tr;
        }

        void Update()
        {
            if (game && game.Paused) return;
            AdvanceContacts();
            AdvanceGlass();
            float dt = EscapeGame.RealStep;
            trauma = Mathf.MoveTowards(trauma, 0f, dt * 2.4f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 5.8f);
            sandevistanPulse = Mathf.MoveTowards(sandevistanPulse, 0f, dt * 3.0f);
            bool inSandy = game && game.clock && game.clock.Slow;
            sandevistanBlend = Mathf.MoveTowards(sandevistanBlend, inSandy ? 1f : 0f, dt * 8f);

            if (muzzleFade > 0f && muzzleCone)
            {
                muzzleFade = Mathf.Max(0f, muzzleFade - dt * 16f);
                if (muzzleFade <= 0.01f) muzzleCone.enabled = false;
                else { Color c = muzzleCone.color; c.a = muzzleFade; muzzleCone.color = c; }
            }

            flash.intensity = pulse * 3.8f;
            halo.color = flash.color * (pulse * 1.65f);

            for (int i = 0; i < ringPool.Length; i++)
            {
                if (!ringPool[i] || !ringPool[i].enabled) continue;
                ringAge[i] += dt * 3.2f;
                if (ringAge[i] >= 1f) { ringPool[i].enabled = false; continue; }
                float eased = 1f - Mathf.Pow(1f - ringAge[i], 3f);
                float sc = Mathf.Lerp(0.35f, ringMaxScale[i], eased);
                ringPool[i].transform.localScale = new Vector3(sc, sc, 1f);
                Color c = ringPool[i].color;
                c.a = (1f - ringAge[i]) * 0.90f;
                ringPool[i].color = c;
            }

            for (int i = 0; i < popupPool.Length; i++)
            {
                var tmp = popupPool[i];
                if (!tmp || !tmp.enabled) continue;
                popupAge[i] += dt * 1.15f;
                if (popupAge[i] >= 1f) { tmp.enabled = false; continue; }
                tmp.transform.position += popupVel[i] * dt;
                popupVel[i] *= (1f - dt * 2.2f);
                Color c = popupBaseCol[i];
                c.a = 1f - Mathf.Pow(popupAge[i], 2f);
                tmp.color = c;
            }

            bool quiet = game.reflex.Live || game.Editing || game.ReducedFX;
            float surge = quiet ? .1f : Mathf.Max(trauma, sandevistanBlend);
            bloom.intensity.value = 0.42f + surge * 1.15f + sandevistanPulse * 0.55f;
            fringe.intensity.value = Mathf.Clamp01(trauma * 0.52f + sandevistanBlend * 0.72f + sandevistanPulse * 0.35f);
            vignette.intensity.value = 0.30f + trauma * 0.14f + sandevistanBlend * 0.28f;
            vignette.color.value = Color.Lerp(Color.black, new Color(0.36f, 0.04f, 0.56f), sandevistanBlend * 0.85f);
            lens.intensity.value = -sandevistanPulse * 0.36f - sandevistanBlend * 0.12f;
            if (quiet)
            {
                lens.intensity.value = 0;
                fringe.intensity.value = 0;
                vignette.intensity.value = .3f;
                flash.intensity=0;
                halo.color=Color.clear;
                bloom.intensity.value=.32f;
            }
            if (colorGrading)
            {
                colorGrading.contrast.value = Mathf.Lerp(10f, 26f, sandevistanBlend);
                colorGrading.saturation.value = Mathf.Lerp(6f, 24f, sandevistanBlend);
                colorGrading.colorFilter.value = Color.Lerp(Color.white, new Color(0.92f, 0.82f, 1.0f), sandevistanBlend * 0.72f);
            }

            if (!game || !game.runner) { speedLineAlpha = 0f; return; }
            float rawSpeed = game.runner.Body ? game.runner.Body.linearVelocity.magnitude : 0f;
            float targetWind = game.Active ? Mathf.InverseLerp(10.2f, 16.5f, rawSpeed) : 0f;
            speedLineAlpha = Mathf.MoveTowards(speedLineAlpha, Mathf.Max(targetWind, sandevistanBlend * 0.55f), dt * 5f);

            var tr = game.runner.GetComponent<TrailRenderer>();
            if (!tr) return;
            tr.emitting=!quiet && game.Active && rawSpeed>6;
            if(!tr.emitting) { if(tr.positionCount>0) tr.Clear(); return; }
            float speed = Mathf.InverseLerp(4.0f, 16f, rawSpeed);
            tr.time=Mathf.Lerp(.048f,.145f,Mathf.InverseLerp(9,24,rawSpeed));
            tr.startWidth = (inSandy ? 0.28f : 0.16f) * Mathf.Max(speed, inSandy ? 0.65f : 0f);
            Color trailTint = inSandy
                ? Color.Lerp(Art.NeonPurple * 2.5f, Art.Signal * 2.5f, Mathf.PingPong(Time.unscaledTime * 7f, 1f))
                : game.runner.core && game.runner.core.Phased
                    ? Art.NeonLavender * 2.3f
                    : Color.Lerp(Art.NeonPurple * 1.4f, Art.Signal * 2.1f, speed);
            bool dash=game.runner.Motion==KineticRunner.Move.Dash;
            if(!inSandy) trailTint=Color.Lerp(Art.NeonPurple,Art.NeonLavender,speed);
            tr.startColor = Color.Lerp(Color.clear, trailTint, inSandy || dash ? .86f : speed*.33f);
        }

        void OnDestroy()
        {
            if (ringSprite && ringSprite.texture) Destroy(ringSprite.texture);
            if (ringSprite) Destroy(ringSprite);
        }
    }
}
