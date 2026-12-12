using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Ultra-smooth physics-coupled Vector/Limbo sprite animator integrating BOTH
    /// d8f1fe-2-new_version.png AND the 18-frame Nano Banana parkour_expansion_v3.png sheet,
    /// plus a 14-slot Edgerunners-inspired Sandevistan spectral neon-purple/magenta afterimage ribbon!
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { .47f, .46f, .47f, .46f, .32f, .29f, .32f, .29f };

        Transform root, spriteNode, prevNode, weaponPivot;
        SpriteRenderer bodyRenderer, prevRenderer, weaponRenderer, visorGlint, rimHalo;
        Light2D rimLight;
        ParticleSystem footDust;
        Rigidbody2D body;
        EscapeGame game;
        KineticRunner runner;
        Agent agent;

        public bool low, rolling, wall, airborne;

        float animClock, idleClock, rollClock, wallClock, vaultClock, mantleClock, meleeClock, attackUntil, recoilKick;
        float smoothVx, smoothVy, vxVel, vyVel;
        float squashAmount, squashVel, landingTimer;
        float prevAlpha, afterimageTimer, slideDustTimer;
        int strike, comboStep, lastSprintFrame = -1, sandyColorStep;
        bool wasRolling, wasWall, wasAirborne, facingLeft;
        float peakFallSpeed;
        Sprite currentSprite;
        Vector2 aim = Vector2.right;

        // 14-slot pooled Sandevistan chromatic afterimage ribbon (zero GC allocations)
        readonly SpriteRenderer[] ghostPool = new SpriteRenderer[14];
        readonly float[] ghostLife = new float[14];
        int ghostCursor;

        // Edgerunners-inspired electric neon-purple -> magenta -> ultraviolet -> lavender spectrum
        static readonly Color[] SandevistanSpectrum =
        {
            new(0.76f, 0.22f, 1.00f, 0.72f), // Electric Neon Purple
            new(0.95f, 0.18f, 0.85f, 0.72f), // Hot Cyber Magenta
            new(0.55f, 0.16f, 1.00f, 0.72f), // Deep Ultraviolet
            new(1.00f, 0.20f, 0.50f, 0.70f), // Neon Crimson-Violet
            new(0.86f, 0.52f, 1.00f, 0.72f)  // Ice Lavender
        };

        const float RunnerVisualScale = 2.24f;
        const float EnemyVisualScale = 2.48f;
        const float FeetOffsetY = -0.90f;

        public void Init(EscapeGame owner, Rigidbody2D rb, bool flipped)
        {
            game = owner;
            body = rb;
            facingLeft = flipped;
            runner = rb.GetComponent<KineticRunner>();
            agent = rb.GetComponent<Agent>();

            root = Art.Node(transform, "VisualRoot");
            for (int i = 0; i < bones.Length; i++)
                bones[i] = Art.Node(root, "Bone_" + i, 0, i < 4 ? -.2f : .35f);

            if (runner)
            {
                rimHalo = Art.Shape(root, game.fx.art.glow, 0f, 0.08f, 4.4f, 4.0f,
                    new Color(0.76f, 0.44f, 1.0f, 0.58f), 4);
                Art.Shape(rimHalo.transform, game.fx.art.glow, 0f, 0f, 0.55f, 0.58f,
                    new Color(0.92f, 0.78f, 1.0f, 0.48f), 4);

                rimLight = Art.Node(root, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.6f;
                rimLight.pointLightInnerRadius = 1.2f;
                rimLight.color = new Color(0.84f, 0.54f, 1.0f, 1f);
                rimLight.intensity = 1.18f;
            }
            else if (agent)
            {
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.22f, 0.44f, 0.42f)
                    : new Color(0.62f, 0.28f, 0.92f, 0.34f);
                rimHalo = Art.Shape(root, game.fx.art.glow, 0f, 0.06f, 3.6f, 3.4f, eHalo, 4);
            }

            spriteNode = Art.Node(root, "Sprite", 0, FeetOffsetY);
            float baseScale = agent ? EnemyVisualScale : RunnerVisualScale;
            spriteNode.localScale = new Vector3(flipped ? -baseScale : baseScale, baseScale, 1f);

            bodyRenderer = spriteNode.gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.color = Art.Ink;
            bodyRenderer.sortingOrder = agent ? 6 : 8;
            if (game.unlit) bodyRenderer.sharedMaterial = game.unlit;

            prevNode = Art.Node(root, "FrameBlend", 0, FeetOffsetY);
            prevNode.localScale = spriteNode.localScale;
            prevRenderer = prevNode.gameObject.AddComponent<SpriteRenderer>();
            prevRenderer.color = Color.clear;
            prevRenderer.sortingOrder = agent ? 5 : 7;
            if (game.unlit) prevRenderer.sharedMaterial = game.unlit;

            if (runner)
            {
                weaponPivot = Art.Node(root, "WeaponGrip", 0.14f, 0.22f);
                var wNode = Art.Node(weaponPivot, "WeaponSprite");
                wNode.localScale = new Vector3(0.58f, 0.58f, 1f);
                weaponRenderer = wNode.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = 9;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                visorGlint = Art.Shape(root, game.fx.art.glow, 0.18f, 0.62f, 0.34f, 0.18f,
                    new Color(0.86f, 0.48f, 1.0f, 0.95f), 10);

                InitMotionAfterimages();
                InitFootDust();
            }
            else if (agent && (agent.role == Role.Chaser || agent.role == Role.Interceptor))
            {
                visorGlint = Art.Shape(root, game.fx.art.glow, flipped ? -0.18f : 0.18f, 0.56f, 0.38f, 0.22f,
                    new Color(1f, 0.18f, 0.36f, 0.95f), 9);
            }

            ApplyInitialFrame();
        }

        void InitMotionAfterimages()
        {
            for (int i = 0; i < ghostPool.Length; i++)
            {
                var g = new GameObject("SandevistanGhost_" + i);
                g.transform.SetParent(game.stage, false);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;
                sr.color = Color.clear;
                if (game.unlit) sr.sharedMaterial = game.unlit;
                ghostPool[i] = sr;
                ghostLife[i] = 0f;
            }
        }

        void InitFootDust()
        {
            var go = Art.Node(root, "FootDust", 0f, FeetOffsetY + 0.04f).gameObject;
            footDust = go.AddComponent<ParticleSystem>();
            footDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = footDust.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(0.82f, 0.66f, 1.0f, 0.58f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;
            var emission = footDust.emission;
            emission.rateOverTime = 0f;
            var shape = footDust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.12f;
            shape.rotation = new Vector3(-25f, -90f, 0f);
            var sizeOverLife = footDust.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
            var r = footDust.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = game.fx.art.streak;
            r.sortingOrder = 7;
        }

        void EmitDust(int count)
        {
            if (footDust) footDust.Emit(count);
        }

        void SpawnAfterimage(Color tint, float life = 1f)
        {
            if (!bodyRenderer || !bodyRenderer.sprite) return;
            var sr = ghostPool[ghostCursor];
            if (!sr) return;
            sr.sprite = bodyRenderer.sprite;
            sr.transform.position = spriteNode.position;
            sr.transform.rotation = spriteNode.rotation;
            sr.transform.localScale = spriteNode.lossyScale;
            sr.color = tint;
            ghostLife[ghostCursor] = life;
            ghostCursor = (ghostCursor + 1) % ghostPool.Length;
        }

        void TickAfterimages(float unscaledDt, bool inSandy)
        {
            float decay = inSandy ? 2.4f : 5.2f;
            for (int i = 0; i < ghostPool.Length; i++)
            {
                if (ghostLife[i] <= 0f || !ghostPool[i]) continue;
                ghostLife[i] = Mathf.Max(0f, ghostLife[i] - unscaledDt * decay);
                Color c = ghostPool[i].color;
                c.a = ghostLife[i] * (inSandy ? 0.62f : 0.42f);
                ghostPool[i].color = c;
            }
        }

        void ApplyInitialFrame()
        {
            var v = game ? game.sprites : null;
            if (!v || !bodyRenderer) return;
            if (agent)
                currentSprite = agent.role == Role.Shield ? SafeGet(v.shieldEnforcer, 0) : SafeGet(v.cyberInterceptor, 0);
            else
                currentSprite = (v.runnerIdle != null && v.runnerIdle.Length > 0 && v.runnerIdle[0]) ? v.runnerIdle[0] : SafeGet(v.runnerSprint, 0);
            bodyRenderer.sprite = currentSprite;
        }

        void SetSpriteSmooth(Sprite next)
        {
            if (!next || next == currentSprite) return;
            if (prevRenderer && currentSprite)
            {
                prevRenderer.sprite = currentSprite;
                prevNode.localPosition = spriteNode.localPosition;
                prevNode.localRotation = spriteNode.localRotation;
                prevNode.localScale = spriteNode.localScale;
                prevAlpha = 0.44f;
            }
            currentSprite = next;
            bodyRenderer.sprite = next;
        }

        public void Attack(Vector2 axis, int pose)
        {
            aim = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.right;
            strike = pose;
            attackUntil = Time.unscaledTime + (pose == 0 ? 0.22f : 0.36f);
            if (pose == 0) recoilKick = 1f;
            else
            {
                meleeClock = 0f;
                comboStep = (comboStep + 1) % 3;
                if (runner) SpawnAfterimage(new Color(0.86f, 0.24f, 1.0f, 0.58f));
            }
        }

        public void StopPose()
        {
            var v = game ? game.sprites : null;
            if (v && bodyRenderer && agent)
                bodyRenderer.sprite = agent.role == Role.Shield ? SafeGet(v.shieldEnforcer, 2) : SafeGet(v.cyberInterceptor, 2);
            if (prevRenderer) prevRenderer.color = Color.clear;
            if (visorGlint) visorGlint.enabled = false;
            if (rimHalo) rimHalo.enabled = false;
            enabled = false;
        }

        void Update()
        {
            if (!game || game.Paused || !bodyRenderer) return;
            var v = game.sprites;
            if (!v) return;

            bool inSandy = game.clock && game.clock.Slow;
            float udt = Time.unscaledDeltaTime;
            // In Sandevistan, runner animates crisply in semi-unscaled hyper-time while enemies crawl!
            float dt = agent ? Time.deltaTime : (inSandy ? udt * 0.72f : Time.deltaTime);

            float rawVx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float rawVy = body ? body.linearVelocity.y : 0f;

            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.05f, 100f, udt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.045f, 120f, udt);

            if (prevAlpha > 0.001f && prevRenderer)
            {
                prevAlpha = Mathf.MoveTowards(prevAlpha, 0f, udt * 9.5f);
                Color bc = bodyRenderer.color;
                prevRenderer.color = new Color(bc.r, bc.g, bc.b, prevAlpha);
            }

            if (agent)
            {
                UpdateEnemyAnimation(v, dt, smoothVx, smoothVy);
                return;
            }

            TickAfterimages(udt, inSandy);
            UpdateRunnerAnimation(v, dt, udt, inSandy, smoothVx, smoothVy, rawVy);
        }

        void UpdateRunnerAnimation(KineticSpriteVault v, float dt, float udt, bool inSandy, float vx, float vy, float rawVy)
        {
            bool attacking = Time.unscaledTime < attackUntil;
            var move = runner ? runner.Motion : KineticRunner.Move.Idle;
            int dirSign = runner ? runner.Facing : 1;

            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f)
                {
                    squashAmount = 0.12f;
                    EmitDust(6);
                    SpawnAfterimage(new Color(0.78f, 0.26f, 1.0f, 0.50f));
                }
                peakFallSpeed = Mathf.Max(peakFallSpeed, -rawVy);
            }
            else if (wasAirborne)
            {
                float impactFactor = Mathf.Clamp01(peakFallSpeed / 15f);
                squashAmount = -Mathf.Lerp(0.08f, 0.22f, impactFactor);
                if (peakFallSpeed > 6.5f) landingTimer = 0.13f;
                EmitDust(Mathf.RoundToInt(Mathf.Lerp(4, 12, impactFactor)));
                peakFallSpeed = 0f;
            }
            wasAirborne = airborne;
            if (landingTimer > 0f) landingTimer = Mathf.Max(0f, landingTimer - dt);

            squashAmount = Mathf.SmoothDamp(squashAmount, 0f, ref squashVel, 0.075f, 22f, udt);

            if (rolling && !wasRolling) { rollClock = 0f; EmitDust(8); }
            if (wall && !wasWall) { wallClock = 0f; mantleClock = 0f; }
            if (move == KineticRunner.Move.Vault) vaultClock += dt * 14f; else vaultClock = 0f;
            wasRolling = rolling;
            wasWall = wall;

            Sprite chosen = null;
            float baseScaleX = RunnerVisualScale;
            float baseScaleY = RunnerVisualScale;
            float targetY = FeetOffsetY;
            float targetAngle = 0f;
            bool showWeapon = true;
            bool spawnTrail = inSandy;

            bool hasV3Idle = v.runnerIdle != null && v.runnerIdle.Length == 4 && v.runnerIdle[0] != null;
            bool hasV3Jump = v.runnerJumpVault != null && v.runnerJumpVault.Length == 6 && v.runnerJumpVault[0] != null;
            bool hasV3SlideDash = v.runnerSlideDash != null && v.runnerSlideDash.Length == 4 && v.runnerSlideDash[0] != null;
            bool hasV3Mantle = v.runnerMantle != null && v.runnerMantle.Length == 4 && v.runnerMantle[0] != null;

            if (rolling || move == KineticRunner.Move.Roll)
            {
                rollClock += dt * 15f;
                chosen = SafeGet(v.runnerRoll, Mathf.Clamp(Mathf.FloorToInt(rollClock), 0, 4));
                baseScaleX = RunnerVisualScale * 1.08f;
                baseScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (move == KineticRunner.Move.Dash)
            {
                chosen = hasV3SlideDash
                    ? SafeGet(v.runnerSlideDash, vx > 12f ? 3 : 2)
                    : SafeGet(v.runnerSprint, 3);
                targetAngle = -dirSign * 10f;
                baseScaleX = RunnerVisualScale * 1.12f;
                baseScaleY = RunnerVisualScale * 1.02f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (attacking && strike > 0)
            {
                meleeClock += dt * 17f;
                int idx;
                if (strike == 2 || low) idx = 1;
                else if (strike == 3 || airborne) idx = 2;
                else
                {
                    int[] seq = comboStep == 0 ? new[] { 3, 4, 5 } : comboStep == 1 ? new[] { 0, 4, 5 } : new[] { 3, 5, 2 };
                    idx = seq[Mathf.Clamp(Mathf.FloorToInt(meleeClock * 0.65f), 0, seq.Length - 1)];
                }
                chosen = SafeGet(v.runnerMelee, idx);
                baseScaleX = RunnerVisualScale * 0.98f;
                baseScaleY = RunnerVisualScale * 0.98f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (runner && runner.core && runner.core.Anchored)
            {
                chosen = hasV3Jump ? v.runnerJumpVault[4] : SafeGet(v.runnerWall, 5);
                targetAngle = -dirSign * 16f;
                baseScaleX = RunnerVisualScale * 1.10f;
                baseScaleY = RunnerVisualScale * 1.15f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (move == KineticRunner.Move.Mantle)
            {
                mantleClock += dt * 14f;
                chosen = hasV3Mantle
                    ? SafeGet(v.runnerMantle, Mathf.Clamp(Mathf.FloorToInt(mantleClock), 0, 3))
                    : SafeGet(v.runnerWall, 2);
                showWeapon = false;
                spawnTrail = true;
            }
            else if (wall || move == KineticRunner.Move.WallRun)
            {
                wallClock += dt * 13.5f;
                chosen = SafeGet(v.runnerWall, Mathf.FloorToInt(wallClock) % 3);
                baseScaleX = RunnerVisualScale * 1.08f;
                baseScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (move == KineticRunner.Move.WallKick)
            {
                wallClock += dt * 17f;
                chosen = SafeGet(v.runnerWall, Mathf.Clamp(3 + Mathf.FloorToInt(wallClock), 3, 5));
                showWeapon = false;
                spawnTrail = true;
            }
            else if (move == KineticRunner.Move.Vault)
            {
                // Real one-handed rooftop vault glide from Nano Banana sheet!
                chosen = hasV3Jump
                    ? SafeGet(v.runnerJumpVault, Mathf.Clamp(2 + Mathf.FloorToInt(vaultClock * 0.5f), 2, 4))
                    : SafeGet(v.runnerWall, 4);
                showWeapon = false;
                spawnTrail = true;
            }
            else if (low || move == KineticRunner.Move.Slide)
            {
                if (vx > 2.2f && hasV3SlideDash)
                {
                    chosen = vx > 5.5f ? v.runnerSlideDash[1] : v.runnerSlideDash[0];
                    slideDustTimer -= udt;
                    if (slideDustTimer <= 0f) { EmitDust(2); slideDustTimer = 0.065f; }
                    spawnTrail = vx > 6f || inSandy;
                }
                else
                {
                    // Stationary athletic crouch (Nano Banana frame JumpVault_01 / 06)
                    chosen = hasV3Jump ? v.runnerJumpVault[5] : SafeGet(v.runnerMelee, 1);
                }
                targetY = FeetOffsetY - 0.02f;
            }
            else if (airborne || move == KineticRunner.Move.Jump)
            {
                // Real Nano Banana 3-stage Jump Arc: takeoff -> tucked apex -> descent reach!
                if (hasV3Jump)
                {
                    if (vy > 4.2f) chosen = v.runnerJumpVault[1];
                    else if (vy > -2.5f) chosen = v.runnerJumpVault[2];
                    else chosen = v.runnerJumpVault[4];
                }
                else
                {
                    chosen = vy > 2f ? SafeGet(v.runnerWall, 4) : SafeGet(v.runnerWall, 5);
                }
                targetAngle = dirSign * Mathf.Clamp(vy * 0.85f, -11f, 10f);
                spawnTrail = vx > 9.5f || inSandy || (runner && runner.core && runner.core.Tethered);
            }
            else if (landingTimer > 0f && vx < 3.5f && hasV3Jump)
            {
                // Brief realistic landing absorption crouch before standing
                chosen = v.runnerJumpVault[5];
            }
            else if (vx < 0.45f)
            {
                // Real 4-frame Nano Banana Tactical Idle Breathing Stance!
                idleClock += udt * 5.2f;
                chosen = hasV3Idle
                    ? v.runnerIdle[Mathf.FloorToInt(idleClock) % 4]
                    : SafeGet(v.runnerSprint, 0);
                targetY = FeetOffsetY + Mathf.Sin(idleClock * 0.8f) * 0.012f;
            }
            else
            {
                // 8-Frame Ultra-Smooth Velocity-Synchronized Sprint Cycle
                float normSpeed = Mathf.Clamp01(vx / 13f);
                float rate = Mathf.Lerp(5.5f, 20.5f, normSpeed);
                animClock += dt * rate;
                int idx = Mathf.FloorToInt(animClock) % 8;
                chosen = SafeGet(v.runnerSprint, idx);

                float strideBob = Mathf.Abs(Mathf.Sin(animClock * Mathf.PI * 0.25f)) * (0.048f * normSpeed);
                targetY = FeetOffsetY + strideBob;
                targetAngle = -dirSign * Mathf.Lerp(1.5f, 10f, normSpeed);

                if (idx != lastSprintFrame && vx > 3.2f)
                {
                    if (idx == 1 || idx == 5) EmitDust(2);
                    lastSprintFrame = idx;
                }
                spawnTrail = vx > 9.5f || inSandy;
            }

            SetSpriteSmooth(chosen);

            // Apply directional facing flip + damped squash & stretch
            float finalScaleX = dirSign * baseScaleX * (1f - squashAmount * 0.65f);
            float finalScaleY = baseScaleY * (1f + squashAmount);

            float ease = 1f - Mathf.Exp(-22f * udt);
            spriteNode.localPosition = Vector3.Lerp(spriteNode.localPosition, new Vector3(0f, targetY, 0f), ease);
            // Snap sign immediately on turn so runner never squishes through 0 X-scale!
            if (Mathf.Sign(spriteNode.localScale.x) != dirSign)
                spriteNode.localScale = new Vector3(finalScaleX, spriteNode.localScale.y, 1f);
            spriteNode.localScale = Vector3.Lerp(spriteNode.localScale, new Vector3(finalScaleX, finalScaleY, 1f), ease);
            spriteNode.localRotation = Quaternion.Slerp(spriteNode.localRotation, Quaternion.Euler(0f, 0f, targetAngle), ease);

            // SANDEVISTAN 14-Slot Spectral Chromatic Afterimage Ribbon OR High-Speed Purple Trail
            afterimageTimer -= udt;
            if (spawnTrail && afterimageTimer <= 0f)
            {
                if (inSandy)
                {
                    Color sandyCol = SandevistanSpectrum[sandyColorStep % SandevistanSpectrum.Length];
                    sandyColorStep++;
                    SpawnAfterimage(sandyCol, 1.0f);
                    afterimageTimer = 0.024f; // dense Edgerunners ribbon!
                }
                else
                {
                    Color ghostTint = (runner && runner.core && runner.core.Phased)
                        ? new Color(0.92f, 0.72f, 1.0f, 0.52f)
                        : new Color(0.74f, 0.26f, 1.0f, 0.40f);
                    SpawnAfterimage(ghostTint, 0.85f);
                    afterimageTimer = 0.052f;
                }
            }

            Color targetColor = Art.Ink;
            if (runner && runner.core && runner.core.Phased)
                targetColor = new Color(0.78f, 0.36f, 1.0f, 0.62f);
            bodyRenderer.color = Color.Lerp(bodyRenderer.color, targetColor, 1f - Mathf.Exp(-18f * udt));

            if (rimHalo)
            {
                rimHalo.transform.localPosition = new Vector3(dirSign * 0.04f, low ? -0.34f : 0.12f, 0f);
                float pulse = 0.54f + Mathf.Sin(Time.unscaledTime * (inSandy ? 14f : 4f)) * 0.08f + Mathf.Clamp01(vx / 14f) * 0.14f;
                rimHalo.color = inSandy
                    ? Color.Lerp(Art.NeonPurple, Art.Signal, Mathf.PingPong(Time.unscaledTime * 5f, 1f)) * new Color(1, 1, 1, 0.78f)
                    : new Color(0.76f, 0.44f, 1.0f, pulse);
            }
            if (visorGlint)
            {
                visorGlint.enabled = !rolling;
                visorGlint.transform.localPosition = low
                    ? new Vector3(dirSign * 0.32f, -0.36f, 0f)
                    : new Vector3(dirSign * 0.20f, 0.62f + (targetY - FeetOffsetY), 0f);
            }

            if (weaponRenderer && weaponPivot)
            {
                Sprite wSprite = SafeGet(v.weapons, game.weapon);
                weaponRenderer.enabled = showWeapon && wSprite != null && game.Playing;
                if (weaponRenderer.enabled)
                {
                    weaponRenderer.sprite = wSprite;
                    weaponRenderer.color = targetColor;
                    Vector2 dir = game.aim.sqrMagnitude > 0.001f ? game.aim.normalized : Vector2.right * dirSign;
                    float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    recoilKick = Mathf.MoveTowards(recoilKick, 0f, udt * 8f);

                    Vector3 gripPos = low ? new Vector3(dirSign * 0.22f, -0.34f, 0f) : new Vector3(dirSign * 0.16f, 0.22f + (targetY - FeetOffsetY), 0f);
                    gripPos -= (Vector3)(dir * (recoilKick * 0.15f));
                    weaponPivot.localPosition = Vector3.Lerp(weaponPivot.localPosition, gripPos, ease);
                    weaponPivot.localRotation = Quaternion.Slerp(weaponPivot.localRotation, Quaternion.Euler(0f, 0f, deg + recoilKick * 12f), ease);

                    weaponRenderer.flipX = game.weapon < 3;
                    weaponRenderer.flipY = dir.x < -0.15f;
                }
            }
        }

        void UpdateEnemyAnimation(KineticSpriteVault v, float dt, float vx, float vy)
        {
            bool attacking = Time.unscaledTime < attackUntil;
            if (agent && agent.role == Role.Chaser && body && Mathf.Abs(body.linearVelocity.x) > 0.5f)
            {
                facingLeft = body.linearVelocity.x < 0f;
            }

            Sprite chosen;
            if (agent.role == Role.Shield)
            {
                if (!agent.Heavy) chosen = SafeGet(v.shieldEnforcer, 2);
                else if (attacking) chosen = SafeGet(v.shieldEnforcer, 1);
                else chosen = SafeGet(v.shieldEnforcer, 0);
            }
            else
            {
                float normSpeed = Mathf.Clamp01(vx / 10f);
                animClock += dt * Mathf.Lerp(3.5f, 13.5f, normSpeed);
                if (attacking) chosen = SafeGet(v.cyberInterceptor, 2);
                else if (airborne) chosen = SafeGet(v.cyberInterceptor, 1);
                else if (low) chosen = SafeGet(v.cyberInterceptor, 2);
                else chosen = vx < 0.4f ? SafeGet(v.cyberInterceptor, 0) : SafeGet(v.cyberInterceptor, Mathf.FloorToInt(animClock) % 2);
            }

            SetSpriteSmooth(chosen);

            float scaleX = facingLeft ? -EnemyVisualScale : EnemyVisualScale;
            float scaleY = low ? EnemyVisualScale * 0.74f : EnemyVisualScale;
            float bob = (!airborne && vx > 0.5f) ? Mathf.Abs(Mathf.Sin(animClock * 1.5f)) * 0.06f : 0f;
            float lean = airborne ? Mathf.Clamp(vy * 0.9f, -12f, 12f) : (facingLeft ? 5f : -5f) * Mathf.Clamp01(vx / 8f);
            float ease = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);

            spriteNode.localPosition = Vector3.Lerp(spriteNode.localPosition, new Vector3(0f, FeetOffsetY + bob, 0f), ease);
            spriteNode.localScale = Vector3.Lerp(spriteNode.localScale, new Vector3(scaleX, scaleY, 1f), ease);
            spriteNode.localRotation = Quaternion.Slerp(spriteNode.localRotation, Quaternion.Euler(0f, 0f, lean), ease);

            if (visorGlint)
                visorGlint.transform.localPosition = new Vector3(facingLeft ? -0.18f : 0.18f, low ? 0.08f : 0.56f + bob, 0f);
        }

        static Sprite SafeGet(Sprite[] arr, int index)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
        }
    }
}
