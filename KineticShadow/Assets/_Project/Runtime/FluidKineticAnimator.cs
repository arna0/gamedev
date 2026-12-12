using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Vector-Grade Ultra-Smooth Silhouette Sprite Animator (100% Real Sliced Models — ZERO character redesign!):
    /// - Drives exact real sprites from REFF45B007.png, parkour_expansion_v3.png, d8f1fe-2-new_version.png, and fb1226-5-extra.png.
    /// - Adds Vector-style silky frame interpolation via micro cross-fade ghosting (prevents abrupt snapping),
    ///   biomechanical stride-bob & velocity pitch, spring takeoff/landing squash-stretch, dynamic flowing scarf
    ///   ribbon behind the hood, wet-rooftop footstep splash particles, melee slash arcs, and full-sprite
    ///   Sandevistan chromatic clones!
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { 0.45f, 0.44f, 0.45f, 0.44f, 0.31f, 0.29f, 0.31f, 0.29f };

        Transform root, spritePivot, weaponAnchor, scarfRoot;
        SpriteRenderer mainRenderer, blendRenderer, weaponRenderer, rimHalo, slashArc;
        Light2D rimLight;
        ParticleSystem footDust, waterSplash;

        // Subtle flowing scarf tail ribbon trailing naturally from the runner's hood/neck
        LineRenderer scarfTail;
        readonly Vector2[] scarfNodes = new Vector2[6];
        readonly Vector2[] scarfPrev = new Vector2[6];

        // Pooled real-sprite Sandevistan chromatic afterimages (12 crisp clones!)
        readonly SpriteRenderer[] ghostPool = new SpriteRenderer[12];
        readonly float[] ghostLife = new float[12];
        int ghostCursor, sandyColorStep;
        float ghostTimer;

        static readonly Color[] SandevistanSpectrum =
        {
            new(0.80f, 0.22f, 1.00f, 0.86f), // Electric Neon Purple
            new(1.00f, 0.16f, 0.80f, 0.84f), // Hot Cyber Magenta
            new(0.56f, 0.16f, 1.00f, 0.84f), // Deep Ultraviolet
            new(1.00f, 0.20f, 0.46f, 0.80f), // Signal Crimson-Violet
            new(0.88f, 0.62f, 1.00f, 0.84f)  // Pale Lavender
        };

        Rigidbody2D body;
        EscapeGame game;
        KineticRunner runner;
        Agent agent;
        Art art;

        public bool low, rolling, wall, airborne;

        float runCycle, idleCycle, actionTime, attackUntil, landAbsorbUntil, introSandyFlashUntil;
        float blendFade, slashFade;
        float smoothVx, smoothVy, vxVel, vyVel, smoothLean, smoothBob, peakFallSpeed;
        Vector2 springScale = Vector2.one, springScaleVel;
        bool wasAirborne, facingLeft;
        int strike, comboStep, lastFootIdx = -1;
        Sprite lastMainSprite;
        Vector2 aim = Vector2.right;

        float baseScale = 2.08f;
        const float FeetLocalY = -0.92f;

        public void ForceSandevistanFlash(float seconds)
        {
            introSandyFlashUntil = Mathf.Max(introSandyFlashUntil, Time.unscaledTime + seconds);
        }

        public void Init(EscapeGame owner, Rigidbody2D rb, bool flipped)
        {
            game = owner;
            body = rb;
            art = game.fx.art;
            facingLeft = flipped;
            runner = rb.GetComponent<KineticRunner>();
            agent = rb.GetComponent<Agent>();

            root = Art.Node(transform, "ModelRoot");
            spritePivot = Art.Node(root, "SpritePivot", 0f, FeetLocalY);

            if (runner)
            {
                baseScale = 2.15f;
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.08f, 3.8f, 3.6f,
                    new Color(0.82f, 0.76f, 0.94f, 0.34f), 4);

                rimLight = Art.Node(transform, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.2f;
                rimLight.pointLightInnerRadius = 1.1f;
                rimLight.color = new Color(0.84f, 0.66f, 1.0f, 1f);
                rimLight.intensity = 0.75f;
            }
            else if (agent)
            {
                baseScale = agent.role == Role.Shield ? 2.55f : (agent.role == Role.Chaser ? 2.22f : 2.30f);
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.28f, 0.44f, 0.32f)
                    : new Color(0.72f, 0.66f, 0.86f, 0.25f);
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.06f, 3.3f, 3.1f, eHalo, 4);
            }

            // Primary real silhouette sprite renderer
            mainRenderer = spritePivot.gameObject.AddComponent<SpriteRenderer>();
            mainRenderer.color = Art.Ink;
            mainRenderer.sortingOrder = agent ? 6 : 9;
            if (game.unlit) mainRenderer.sharedMaterial = game.unlit;

            // Micro cross-fade outgoing-frame renderer (eliminates sprite-pop for silky Vector smoothness!)
            var blendGo = Art.Node(spritePivot, "FrameCrossfade").gameObject;
            blendRenderer = blendGo.AddComponent<SpriteRenderer>();
            blendRenderer.color = Color.clear;
            blendRenderer.sortingOrder = agent ? 5 : 8;
            if (game.unlit) blendRenderer.sharedMaterial = game.unlit;
            blendRenderer.enabled = false;

            if (runner)
            {
                // Held weapon sprite from fb1226-5-extra.png aligned cleanly at hands
                weaponAnchor = Art.Node(spritePivot, "WeaponMount", 0.16f, 0.44f);
                weaponRenderer = weaponAnchor.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = 10;
                weaponAnchor.localScale = Vector3.one * 0.18f;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                // Subtle flowing kinetic scarf accent ribbon trailing off the hood
                scarfRoot = Art.Node(spritePivot, "ScarfNeckAnchor", -0.06f, 0.64f);
                InitScarfRibbon();

                // Crisp neon-purple melee slash arc FX
                slashArc = Art.Shape(root, art.beam, 0.72f, 0.12f, 1.35f, 0.42f, Color.clear, 13, 18f);
                slashArc.enabled = false;

                InitSandevistanGhosts();
                InitFootParticles();
            }

            Vector2[] boneOffsets =
            {
                new(-0.08f, -0.10f), new(-0.08f, -0.52f), new(0.08f, -0.10f), new(0.08f, -0.52f),
                new(-0.12f, 0.45f), new(-0.12f, 0.16f), new(0.12f, 0.45f), new(0.12f, 0.16f)
            };
            for (int i = 0; i < 8; i++)
                bones[i] = Art.Node(root, "Bone_" + i, boneOffsets[i].x, boneOffsets[i].y);

            ApplyInitialSprite();
        }

        void InitScarfRibbon()
        {
            var go = Art.Node(transform, "KineticScarfRibbon").gameObject;
            scarfTail = go.AddComponent<LineRenderer>();
            scarfTail.sharedMaterial = art.streak;
            scarfTail.positionCount = scarfNodes.Length;
            scarfTail.useWorldSpace = true;
            scarfTail.startWidth = 0.085f;
            scarfTail.endWidth = 0.012f;
            scarfTail.startColor = Art.Ink;
            scarfTail.endColor = Art.Ink;
            scarfTail.sortingOrder = 8;
            scarfTail.numCapVertices = 2;
            Vector2 p = scarfRoot.position;
            for (int i = 0; i < scarfNodes.Length; i++)
            {
                scarfNodes[i] = p - new Vector2(i * 0.10f, 0f);
                scarfPrev[i] = scarfNodes[i];
                scarfTail.SetPosition(i, scarfNodes[i]);
            }
        }

        void UpdateScarfRibbon(float dt, int dirSign, bool inSandy, bool hideScarf)
        {
            if (!scarfTail || !scarfRoot) return;
            scarfTail.enabled = !hideScarf;
            if (hideScarf) return;

            Vector2 anchor = scarfRoot.position;
            float t = Time.unscaledTime;
            Vector2 wind = new Vector2(-dirSign * (5.5f + smoothVx * 1.1f),
                Mathf.Sin(t * (inSandy ? 18f : 8.5f)) * 2.2f - 1.8f - smoothVy * 0.15f);

            scarfNodes[0] = anchor;
            scarfPrev[0] = anchor;
            float subDt = Mathf.Clamp(dt, 0.004f, 0.024f);
            for (int i = 1; i < scarfNodes.Length; i++)
            {
                Vector2 cur = scarfNodes[i];
                Vector2 vel = (cur - scarfPrev[i]) * 0.84f;
                scarfPrev[i] = cur;
                float flutter = Mathf.Sin(t * 13f - i * 1.3f) * (1.4f + smoothVx * 0.35f);
                scarfNodes[i] = cur + vel + (wind + new Vector2(0f, flutter)) * (subDt * subDt);
            }
            const float segLen = 0.11f;
            for (int iter = 0; iter < 3; iter++)
            {
                scarfNodes[0] = anchor;
                for (int i = 1; i < scarfNodes.Length; i++)
                {
                    Vector2 d = scarfNodes[i] - scarfNodes[i - 1];
                    float mag = d.magnitude;
                    if (mag > 0.0001f) scarfNodes[i] = scarfNodes[i - 1] + d * (segLen / mag);
                }
            }
            for (int i = 0; i < scarfNodes.Length; i++)
                scarfTail.SetPosition(i, scarfNodes[i]);

            bool phased = runner.core && runner.core.Phased;
            scarfTail.startColor = phased ? new Color(0.78f, 0.36f, 1f, 0.60f) : Art.Ink;
            scarfTail.endColor = inSandy ? Art.NeonPurple : (phased ? new Color(0.78f, 0.36f, 1f, 0.35f) : Art.Ink);
        }

        void ApplyInitialSprite()
        {
            var v = game ? game.sprites : null;
            if (!v || !mainRenderer) return;
            if (runner)
                mainRenderer.sprite = FirstValid(v.runnerIdle, v.runnerRun6, v.runnerSprint);
            else if (agent)
            {
                mainRenderer.sprite = agent.role switch
                {
                    Role.Shield => FirstValid(v.shieldEnforcer),
                    Role.Interceptor => FirstValid(v.cyberInterceptor),
                    _ => v.enforcerPatrol ? v.enforcerPatrol : FirstValid(v.enforcerSprint, v.runnerRun6)
                };
            }
            lastMainSprite = mainRenderer.sprite;
            spritePivot.localScale = new Vector3((facingLeft ? -1f : 1f) * baseScale, baseScale, 1f);
        }

        static Sprite FirstValid(params Sprite[][] sets)
        {
            foreach (var arr in sets)
                if (arr != null && arr.Length > 0 && arr[0] != null) return arr[0];
            return null;
        }

        void InitSandevistanGhosts()
        {
            for (int i = 0; i < ghostPool.Length; i++)
            {
                var go = Art.Node(game.stage, "SandySpriteGhost_" + i).gameObject;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;
                if (game.unlit) sr.sharedMaterial = game.unlit;
                sr.enabled = false;
                ghostPool[i] = sr;
                ghostLife[i] = 0f;
            }
        }

        public void SpawnSpriteGhost(Color tint, float life = 1f)
        {
            if (!mainRenderer || !mainRenderer.sprite) return;
            var sr = ghostPool[ghostCursor];
            if (!sr) return;
            sr.sprite = mainRenderer.sprite;
            sr.flipX = mainRenderer.flipX;
            sr.transform.SetPositionAndRotation(spritePivot.position, spritePivot.rotation);
            sr.transform.localScale = spritePivot.lossyScale;
            sr.color = tint;
            sr.enabled = true;
            ghostLife[ghostCursor] = life;
            ghostCursor = (ghostCursor + 1) % ghostPool.Length;
        }

        void TickSandevistanGhosts(float udt, bool inSandy)
        {
            float decay = inSandy ? 2.0f : 4.8f;
            for (int i = 0; i < ghostPool.Length; i++)
            {
                var sr = ghostPool[i];
                if (!sr || ghostLife[i] <= 0f) continue;
                ghostLife[i] = Mathf.Max(0f, ghostLife[i] - udt * decay);
                if (ghostLife[i] <= 0.01f)
                {
                    sr.enabled = false;
                    continue;
                }
                Color c = sr.color;
                c.a = ghostLife[i] * (inSandy ? 0.74f : 0.38f);
                sr.color = c;
            }
        }

        void InitFootParticles()
        {
            // Misty foot dust puff
            var go = Art.Node(transform, "FootDust", 0f, -0.88f).gameObject;
            footDust = go.AddComponent<ParticleSystem>();
            footDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = footDust.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.38f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.9f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(0.84f, 0.78f, 0.94f, 0.48f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
            var em = footDust.emission; em.rateOverTime = 0f;
            var sh = footDust.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.10f; sh.rotation = new Vector3(-25f, -90f, 0f);
            var r = footDust.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = art.streak; r.sortingOrder = 7;

            // Crisp wet-rooftop rain splash droplets kicked up by running, sliding, and landings!
            var splashGo = Art.Node(transform, "WaterSplash", 0f, -0.90f).gameObject;
            waterSplash = splashGo.AddComponent<ParticleSystem>();
            waterSplash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = waterSplash.main;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.16f, 0.34f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.8f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.024f, 0.052f);
            sm.gravityModifier = 1.9f;
            sm.startColor = new Color(0.90f, 0.84f, 1.0f, 0.68f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 56;
            var sem = waterSplash.emission; sem.rateOverTime = 0f;
            var ssh = waterSplash.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 48f; ssh.radius = 0.14f; ssh.rotation = new Vector3(-65f, 0f, 0f);
            var sr = waterSplash.GetComponent<ParticleSystemRenderer>();
            sr.renderMode = ParticleSystemRenderMode.Stretch; sr.velocityScale = 0.04f; sr.lengthScale = 1.6f;
            sr.sharedMaterial = art.streak; sr.sortingOrder = 11;
        }

        public void EmitSplash(int count)
        {
            if (waterSplash) waterSplash.Emit(count);
        }

        public void Attack(Vector2 axis, int pose)
        {
            aim = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.right;
            strike = pose;
            actionTime = 0f;
            attackUntil = Time.unscaledTime + (pose == 0 ? 0.24f : 0.34f);
            if (pose > 0)
            {
                comboStep = (comboStep + 1) % 3;
                if (runner)
                {
                    SpawnSpriteGhost(SandevistanSpectrum[0], 0.92f);
                    if (slashArc)
                    {
                        slashArc.enabled = true;
                        slashFade = 1f;
                        int dir = runner.Facing;
                        slashArc.transform.localPosition = new Vector3(dir * 0.88f, pose == 2 ? -0.35f : 0.14f, 0f);
                        slashArc.transform.localRotation = Quaternion.Euler(0f, 0f, dir * (pose == 2 ? -18f : (comboStep * 28f - 18f)));
                        slashArc.color = Color.Lerp(Art.NeonPurple, Art.NeonLavender, 0.4f) * 1.6f;
                    }
                }
            }
        }

        public void StopPose()
        {
            if (rimHalo) rimHalo.enabled = false;
            if (blendRenderer) blendRenderer.enabled = false;
            if (agent && mainRenderer && game && game.sprites && game.sprites.enforcerKnockback != null && game.sprites.enforcerKnockback.Length > 0 && agent.role == Role.Chaser)
                mainRenderer.sprite = game.sprites.enforcerKnockback[0];
            enabled = false;
        }

        void SetSpriteWithCrossfade(Sprite next, Color tint)
        {
            if (next == null) return;
            if (next != lastMainSprite && lastMainSprite != null && blendRenderer)
            {
                blendRenderer.sprite = lastMainSprite;
                blendRenderer.flipX = mainRenderer.flipX;
                blendRenderer.enabled = true;
                blendFade = 0.42f;
            }
            mainRenderer.sprite = next;
            mainRenderer.color = tint;
            lastMainSprite = next;
        }

        void Update()
        {
            if (!game || game.Paused || !mainRenderer || !game.sprites) return;

            bool inSandy = (game.clock && game.clock.Slow) || Time.unscaledTime < introSandyFlashUntil;
            float udt = Time.unscaledDeltaTime;
            float dt = agent ? udt * (game.clock ? game.clock.WorldTimeScale : 1f) : udt;

            float rawVx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float rawVy = body ? body.linearVelocity.y : 0f;
            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.045f, 140f, udt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.045f, 140f, udt);

            int dirSign = runner ? runner.Facing : (facingLeft ? -1 : 1);
            if (agent && body && Mathf.Abs(body.linearVelocity.x) > 0.35f)
            {
                facingLeft = body.linearVelocity.x < 0f;
                dirSign = facingLeft ? -1 : 1;
            }

            // Takeoff stretch & landing cushion + wet rooftop splash!
            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f && runner)
                {
                    springScale = new Vector2(0.88f, 1.13f);
                    if (footDust) footDust.Emit(5);
                    if (waterSplash) waterSplash.Emit(6);
                }
                peakFallSpeed = Mathf.Max(peakFallSpeed, -rawVy);
            }
            else if (wasAirborne)
            {
                float f = Mathf.Clamp01(peakFallSpeed / 15f);
                springScale = new Vector2(Mathf.Lerp(1.07f, 1.18f, f), Mathf.Lerp(0.93f, 0.83f, f));
                if (peakFallSpeed > 6.5f) landAbsorbUntil = Time.unscaledTime + 0.14f;
                if (runner)
                {
                    if (footDust) footDust.Emit(Mathf.RoundToInt(Mathf.Lerp(4, 11, f)));
                    if (waterSplash) waterSplash.Emit(Mathf.RoundToInt(Mathf.Lerp(5, 14, f)));
                    if (game.audioFx && peakFallSpeed > 3.5f) game.audioFx.PlayLand(f);
                }
                peakFallSpeed = 0f;
            }
            wasAirborne = airborne;

            springScale.x = Mathf.SmoothDamp(springScale.x, 1f, ref springScaleVel.x, 0.075f, 22f, udt);
            springScale.y = Mathf.SmoothDamp(springScale.y, 1f, ref springScaleVel.y, 0.075f, 22f, udt);

            // Decay smooth micro-crossfade ghost & melee slash arc
            if (blendFade > 0f && blendRenderer)
            {
                blendFade = Mathf.Max(0f, blendFade - udt * 10.5f);
                if (blendFade <= 0.01f) blendRenderer.enabled = false;
                else
                {
                    Color bc = mainRenderer.color;
                    bc.a = blendFade;
                    blendRenderer.color = bc;
                }
            }
            if (slashFade > 0f && slashArc)
            {
                slashFade = Mathf.Max(0f, slashFade - udt * 7.5f);
                if (slashFade <= 0.01f) slashArc.enabled = false;
                else
                {
                    Color sc = slashArc.color;
                    sc.a = slashFade;
                    slashArc.color = sc;
                    float stretch = 1f + (1f - slashFade) * 0.45f;
                    slashArc.transform.localScale = new Vector3(1.35f * stretch, 0.42f * slashFade, 1f);
                }
            }

            idleCycle += dt;
            actionTime += dt;

            if (runner) UpdateRunnerSprite(dt, udt, dirSign, inSandy);
            else if (agent) UpdateEnemySprite(dt, dirSign);
        }

        void UpdateRunnerSprite(float dt, float udt, int dirSign, bool inSandy)
        {
            var v = game.sprites;
            var motion = runner.Motion;
            bool attacking = Time.unscaledTime < attackUntil;
            bool anchored = runner.core && runner.core.Anchored;
            bool isDashing = motion == KineticRunner.Move.Dash;
            bool isVaulting = motion == KineticRunner.Move.Vault;
            bool isMantling = motion == KineticRunner.Move.Mantle;
            bool isWallKick = motion == KineticRunner.Move.WallKick;
            bool isSliding = motion == KineticRunner.Move.Slide;
            bool introCrouch = runner.IntroCrouching;

            Sprite chosen = null;
            float targetLean = 0f;
            float targetBob = 0f;
            bool hideWeaponOverlay = false;

            if (anchored && v.runnerDensityDrop != null && v.runnerDensityDrop.Length > 0)
            {
                int idx = smoothVy < -6f ? 1 : 0;
                chosen = v.runnerDensityDrop[Mathf.Clamp(idx, 0, v.runnerDensityDrop.Length - 1)];
                hideWeaponOverlay = true;
            }
            else if (rolling && v.runnerRoll != null && v.runnerRoll.Length > 0)
            {
                float u = Mathf.Clamp01(runner.MoveElapsed / 0.42f);
                int idx = Mathf.Clamp(Mathf.FloorToInt(u * v.runnerRoll.Length), 0, v.runnerRoll.Length - 1);
                chosen = v.runnerRoll[idx];
                hideWeaponOverlay = true;
            }
            else if (attacking && strike > 0 && v.runnerMelee != null && v.runnerMelee.Length > 0)
            {
                int baseIdx = (comboStep * 2) % v.runnerMelee.Length;
                int offset = actionTime > 0.13f ? 1 : 0;
                chosen = v.runnerMelee[(baseIdx + offset) % v.runnerMelee.Length];
                hideWeaponOverlay = true;
            }
            else if (attacking && strike == 0)
            {
                if (smoothVx > 1.2f && !airborne && v.runnerRunShoot != null && v.runnerRunShoot.Length > 0)
                {
                    int idx = Mathf.FloorToInt(runCycle) % v.runnerRunShoot.Length;
                    chosen = v.runnerRunShoot[idx];
                    hideWeaponOverlay = true;
                }
                else if (v.runnerRecoilFire != null && v.runnerRecoilFire.Length > 0)
                {
                    int idx = Mathf.Clamp(Mathf.FloorToInt(actionTime * 14f), 0, v.runnerRecoilFire.Length - 1);
                    chosen = v.runnerRecoilFire[idx];
                    hideWeaponOverlay = true;
                }
            }

            if (chosen == null)
            {
                if (isDashing && v.runnerSlideDash != null && v.runnerSlideDash.Length >= 4)
                {
                    chosen = v.runnerSlideDash[Mathf.FloorToInt(idleCycle * 18f) % 2 == 0 ? 2 : 3];
                    targetLean = -8f;
                    hideWeaponOverlay = true;
                }
                else if (wall && v.runnerWall != null && v.runnerWall.Length >= 3)
                {
                    chosen = v.runnerWall[Mathf.FloorToInt(idleCycle * 14f) % 3];
                    if (footDust && Time.frameCount % 4 == 0) footDust.Emit(1);
                    hideWeaponOverlay = true;
                }
                else if (isWallKick && v.runnerWall != null && v.runnerWall.Length >= 6)
                {
                    int wIdx = runner.MoveElapsed < 0.11f ? 3 : (runner.MoveElapsed < 0.20f ? 4 : 5);
                    chosen = v.runnerWall[wIdx];
                    hideWeaponOverlay = true;
                }
                else if (isMantling && v.runnerMantle != null && v.runnerMantle.Length > 0)
                {
                    float u = Mathf.Clamp01(runner.MoveElapsed / 0.34f);
                    int idx = Mathf.Clamp(Mathf.FloorToInt(u * v.runnerMantle.Length), 0, v.runnerMantle.Length - 1);
                    chosen = v.runnerMantle[idx];
                    hideWeaponOverlay = true;
                }
                else if (isVaulting && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 5)
                {
                    // Full smooth 3-phase Vector Speed Vault progression: takeoff -> horizontal vault -> clear!
                    float u = Mathf.Clamp01(runner.MoveElapsed / 0.34f);
                    chosen = u < 0.25f ? v.runnerJumpVault[1] : (u < 0.78f ? v.runnerJumpVault[3] : v.runnerJumpVault[4]);
                    targetLean = -6f;
                    hideWeaponOverlay = true;
                }
                else if (introCrouch && v.runnerJumpVault != null && v.runnerJumpVault.Length > 0)
                {
                    chosen = v.runnerJumpVault[0];
                }
                else if ((isSliding || low) && v.runnerSlideDash != null && v.runnerSlideDash.Length >= 2)
                {
                    chosen = v.runnerSlideDash[smoothVx > 2.2f ? 1 : 0];
                    if (smoothVx > 3.2f && Time.frameCount % 3 == 0)
                    {
                        if (footDust) footDust.Emit(1);
                        if (waterSplash) waterSplash.Emit(2);
                    }
                    hideWeaponOverlay = true;
                }
                else if (airborne && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 5)
                {
                    if (smoothVy > 3.2f) { chosen = v.runnerJumpVault[1]; targetLean = 5f; }
                    else if (smoothVy > -2.5f) { chosen = v.runnerJumpVault[2]; targetLean = 0f; }
                    else { chosen = v.runnerJumpVault[4]; targetLean = -5f; }
                }
                else if (Time.unscaledTime < landAbsorbUntil && smoothVx < 3f && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 6)
                {
                    chosen = v.runnerJumpVault[5];
                }
                else if (smoothVx > 0.42f && v.runnerRun6 != null && v.runnerRun6.Length > 0)
                {
                    // Vector-style speed-locked 6-frame alternating sprint cycle with biomechanical vertical stride cadence!
                    float speed01 = Mathf.Clamp01(smoothVx / 12.2f);
                    float fps = Mathf.Lerp(9.5f, 17.5f, speed01);
                    runCycle += dt * fps;
                    int idx = Mathf.FloorToInt(runCycle) % v.runnerRun6.Length;
                    chosen = v.runnerRun6[idx];

                    float strideRad = (runCycle / v.runnerRun6.Length) * Mathf.PI * 2f;
                    targetBob = Mathf.Abs(Mathf.Sin(strideRad)) * Mathf.Lerp(0.03f, 0.085f, speed01);
                    targetLean = -Mathf.Lerp(2.5f, 8.5f, speed01);

                    // Crisp wet-rooftop footstep splash & audio on exact left/right foot strikes (0 & 3)
                    int footHalf = idx >= 3 ? 1 : 0;
                    if (footHalf != lastFootIdx && smoothVx > 2.2f)
                    {
                        lastFootIdx = footHalf;
                        if (footDust) footDust.Emit(2);
                        if (waterSplash) waterSplash.Emit(3);
                        if (game.audioFx && game.Active) game.audioFx.PlayStep();
                    }
                }
                else if (v.runnerIdle != null && v.runnerIdle.Length > 0)
                {
                    int idx = Mathf.FloorToInt(idleCycle * 5.2f) % v.runnerIdle.Length;
                    chosen = v.runnerIdle[idx];
                    targetBob = Mathf.Sin(idleCycle * 2.6f) * 0.015f;
                }
            }

            Color bodyTint = (runner.core && runner.core.Phased)
                ? new Color(0.78f, 0.36f, 1.0f, 0.62f)
                : Art.Ink;
            SetSpriteWithCrossfade(chosen, bodyTint);

            smoothLean = Mathf.Lerp(smoothLean, targetLean, 1f - Mathf.Exp(-16f * udt));
            smoothBob = Mathf.Lerp(smoothBob, targetBob, 1f - Mathf.Exp(-20f * udt));
            spritePivot.localPosition = new Vector3(0f, FeetLocalY + smoothBob, 0f);
            spritePivot.localRotation = Quaternion.Euler(0f, 0f, smoothLean * dirSign);
            spritePivot.localScale = new Vector3(dirSign * baseScale * springScale.x, baseScale * springScale.y, 1f);

            UpdateScarfRibbon(udt, dirSign, inSandy, rolling || anchored);

            // Held weapon overlay (fb1226-5-extra.png)
            if (weaponRenderer && weaponAnchor && v.weapons != null && game.weapon < v.weapons.Length)
            {
                Sprite wSp = v.weapons[game.weapon];
                bool showW = wSp != null && !hideWeaponOverlay;
                weaponRenderer.enabled = showW;
                if (showW)
                {
                    weaponRenderer.sprite = wSp;
                    weaponRenderer.color = bodyTint;
                    float aimAng = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg;
                    weaponAnchor.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(aimAng, -50f, 50f));
                    weaponRenderer.flipX = game.weapon < 3;
                }
            }

            // Full-sprite Sandevistan chromatic afterimage ribbon (also fires cleanly on Dash, Vault, & High Flow!)
            TickSandevistanGhosts(udt, inSandy);
            bool spawnGhost = inSandy || isDashing || isVaulting || isWallKick || smoothVx > 11.4f;
            ghostTimer -= udt;
            if (spawnGhost && ghostTimer <= 0f)
            {
                Color col = inSandy
                    ? SandevistanSpectrum[sandyColorStep++ % SandevistanSpectrum.Length]
                    : new Color(0.76f, 0.26f, 1.0f, isDashing ? 0.56f : 0.38f);
                SpawnSpriteGhost(col, inSandy ? 1.0f : 0.72f);
                ghostTimer = inSandy ? 0.028f : 0.055f;
            }

            if (rimHalo)
            {
                float pulse = 0.32f + Mathf.Sin(Time.unscaledTime * (inSandy ? 14f : 3.2f)) * 0.05f;
                rimHalo.color = inSandy
                    ? Color.Lerp(Art.NeonPurple, Art.Signal, Mathf.PingPong(Time.unscaledTime * 5f, 1f)) * new Color(1, 1, 1, 0.68f)
                    : new Color(0.84f, 0.78f, 0.94f, pulse);
            }
        }

        void UpdateEnemySprite(float dt, int dirSign)
        {
            var v = game.sprites;
            bool attacking = Time.unscaledTime < attackUntil;
            Sprite chosen = null;

            if (agent.role == Role.Shield && v.shieldEnforcer != null && v.shieldEnforcer.Length > 0)
            {
                int idx = attacking ? 2 : (smoothVx > 0.5f ? Mathf.FloorToInt(idleCycle * 8f) % 2 : 0);
                chosen = v.shieldEnforcer[Mathf.Clamp(idx, 0, v.shieldEnforcer.Length - 1)];
            }
            else if (agent.role == Role.Interceptor && v.cyberInterceptor != null && v.cyberInterceptor.Length > 0)
            {
                int idx = attacking ? 2 : Mathf.FloorToInt(idleCycle * 11f) % v.cyberInterceptor.Length;
                chosen = v.cyberInterceptor[Mathf.Clamp(idx, 0, v.cyberInterceptor.Length - 1)];
            }
            else
            {
                if (attacking && v.enforcerBaton != null && v.enforcerBaton.Length > 0)
                {
                    chosen = v.enforcerBaton[Mathf.FloorToInt(actionTime * 15f) % v.enforcerBaton.Length];
                }
                else if (smoothVx > 0.45f && v.enforcerSprint != null && v.enforcerSprint.Length > 0)
                {
                    runCycle += dt * Mathf.Lerp(9f, 15.5f, Mathf.Clamp01(smoothVx / 11.5f));
                    chosen = v.enforcerSprint[Mathf.FloorToInt(runCycle) % v.enforcerSprint.Length];
                }
                else
                {
                    chosen = v.enforcerPatrol ? v.enforcerPatrol : FirstValid(v.enforcerSprint);
                }
            }

            SetSpriteWithCrossfade(chosen, Art.Ink);
            float bob = smoothVx > 0.5f ? Mathf.Abs(Mathf.Sin(runCycle * 1.05f)) * 0.05f : 0f;
            spritePivot.localPosition = new Vector3(0f, FeetLocalY + bob, 0f);
            spritePivot.localScale = new Vector3(dirSign * baseScale, baseScale, 1f);
            spritePivot.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp(smoothVx * 0.42f, 0f, 5.5f) * dirSign);
        }
    }
}
