using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Ultra-smooth physics-coupled Vector/Limbo sprite animator for KINETIC SHADOW.
    /// Features:
    /// - Damped velocity-driven 8-frame sprint, 6-frame wall-run/kick, 5-frame break-fall roll, 6-frame melee combo
    /// - Optical inter-frame cross-fade ghosting + high-speed neon-purple motion afterimages
    /// - Spring-damped landing squash, jump launch stretch, velocity forward lean, and footfall dust particles
    /// - Player-tracking luminous lavender/purple silhouette backlight + visor glint so the #000000 MC always pops crisply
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

        // Smooth animation & physics secondary-motion state
        float animClock, rollClock, wallClock, meleeClock, attackUntil, recoilKick;
        float smoothVx, smoothVy, vxVel, vyVel;
        float squashAmount, squashVel;
        float prevAlpha, afterimageTimer, slideDustTimer;
        int strike, comboStep, lastSprintFrame = -1;
        bool wasRolling, wasWall, wasAirborne, facingLeft;
        float peakFallSpeed;
        Sprite currentSprite;
        Vector2 aim = Vector2.right;

        // Pooled high-speed neon-purple motion afterimages (zero GC allocations during run)
        readonly SpriteRenderer[] ghostPool = new SpriteRenderer[5];
        readonly float[] ghostLife = new float[5];
        int ghostCursor;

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
            {
                bones[i] = Art.Node(root, "Bone_" + i, 0, i < 4 ? -.2f : .35f);
            }

            // Dedicated luminous silhouette rim backlight BEHIND the pure #000000 character
            if (runner)
            {
                // Soft glowing lavender-purple rim halo right behind runner (sortingOrder 4 vs runner 8)
                rimHalo = Art.Shape(root, game.fx.art.glow, 0f, 0.08f, 4.4f, 4.0f,
                    new Color(0.76f, 0.44f, 1.0f, 0.56f), 4);
                // Inner brighter lavender core directly framing the black silhouette edges
                Art.Shape(rimHalo.transform, game.fx.art.glow, 0f, 0f, 0.55f, 0.58f,
                    new Color(0.92f, 0.78f, 1.0f, 0.46f), 4);

                // Subtle 2D point light illuminating nearby rooftop edges & wet girders around the MC
                rimLight = Art.Node(root, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.4f;
                rimLight.pointLightInnerRadius = 1.2f;
                rimLight.color = new Color(0.84f, 0.54f, 1.0f, 1f);
                rimLight.intensity = 1.15f;
            }
            else if (agent)
            {
                // Subtle dark-violet/crimson rim halo behind enemies so they read cleanly too
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.22f, 0.44f, 0.40f)
                    : new Color(0.62f, 0.28f, 0.92f, 0.32f);
                rimHalo = Art.Shape(root, game.fx.art.glow, 0f, 0.06f, 3.6f, 3.4f, eHalo, 4);
            }

            spriteNode = Art.Node(root, "Sprite", 0, FeetOffsetY);
            float baseScale = agent ? EnemyVisualScale : RunnerVisualScale;
            spriteNode.localScale = new Vector3(flipped ? -baseScale : baseScale, baseScale, 1f);

            bodyRenderer = spriteNode.gameObject.AddComponent<SpriteRenderer>();
            bodyRenderer.color = Art.Ink;
            bodyRenderer.sortingOrder = agent ? 6 : 8;
            if (game.unlit) bodyRenderer.sharedMaterial = game.unlit;

            // Inter-frame optical cross-fade renderer (smooths rapid frame transitions seamlessly)
            prevNode = Art.Node(root, "FrameBlend", 0, FeetOffsetY);
            prevNode.localScale = spriteNode.localScale;
            prevRenderer = prevNode.gameObject.AddComponent<SpriteRenderer>();
            prevRenderer.color = Color.clear;
            prevRenderer.sortingOrder = agent ? 5 : 7;
            if (game.unlit) prevRenderer.sharedMaterial = game.unlit;

            if (runner)
            {
                // Held weapon pivot positioned at runner chest/hand grip
                weaponPivot = Art.Node(root, "WeaponGrip", 0.14f, 0.22f);
                var wNode = Art.Node(weaponPivot, "WeaponSprite");
                wNode.localScale = new Vector3(0.58f, 0.58f, 1f);
                weaponRenderer = wNode.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = 9;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                // Subtle neon-purple visor/hood eye pinpoint on the MC for instant focal tracking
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
                var g = new GameObject("MotionGhost_" + i);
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
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = new Color(0.82f, 0.66f, 1.0f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;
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

        void SpawnAfterimage(Color tint)
        {
            if (!bodyRenderer || !bodyRenderer.sprite) return;
            var sr = ghostPool[ghostCursor];
            if (!sr) return;
            sr.sprite = bodyRenderer.sprite;
            sr.transform.position = spriteNode.position;
            sr.transform.rotation = spriteNode.rotation;
            sr.transform.localScale = spriteNode.lossyScale;
            sr.color = tint;
            ghostLife[ghostCursor] = 1f;
            ghostCursor = (ghostCursor + 1) % ghostPool.Length;
        }

        void TickAfterimages(float dt)
        {
            for (int i = 0; i < ghostPool.Length; i++)
            {
                if (ghostLife[i] <= 0f || !ghostPool[i]) continue;
                ghostLife[i] = Mathf.Max(0f, ghostLife[i] - dt * 5.2f);
                Color c = ghostPool[i].color;
                c.a = ghostLife[i] * 0.42f;
                ghostPool[i].color = c;
            }
        }

        void ApplyInitialFrame()
        {
            var v = game ? game.sprites : null;
            if (!v || !bodyRenderer) return;

            if (agent)
            {
                currentSprite = agent.role == Role.Shield ? SafeGet(v.shieldEnforcer, 0) : SafeGet(v.cyberInterceptor, 0);
            }
            else
            {
                currentSprite = SafeGet(v.runnerSprint, 0);
            }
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
            attackUntil = Time.time + (pose == 0 ? 0.22f : 0.36f);
            if (pose == 0)
            {
                recoilKick = 1f;
            }
            else
            {
                meleeClock = 0f;
                comboStep = (comboStep + 1) % 3;
                if (runner) SpawnAfterimage(new Color(0.76f, 0.26f, 1.0f, 0.48f));
            }
        }

        public void StopPose()
        {
            var v = game ? game.sprites : null;
            if (v && bodyRenderer && agent)
            {
                bodyRenderer.sprite = agent.role == Role.Shield
                    ? SafeGet(v.shieldEnforcer, 2)
                    : SafeGet(v.cyberInterceptor, 2);
            }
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

            float dt = Time.deltaTime;
            float rawVx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float rawVy = body ? body.linearVelocity.y : 0f;

            // Smooth procedural velocity damping prevents abrupt recoil/impact animation jitter
            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.055f, 90f, dt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.045f, 120f, dt);

            // Fade inter-frame cross-fade ghost smoothly
            if (prevAlpha > 0.001f && prevRenderer)
            {
                prevAlpha = Mathf.MoveTowards(prevAlpha, 0f, dt * 8.5f);
                Color bc = bodyRenderer.color;
                prevRenderer.color = new Color(bc.r, bc.g, bc.b, prevAlpha);
            }

            if (agent)
            {
                UpdateEnemyAnimation(v, dt, smoothVx, smoothVy);
                return;
            }

            TickAfterimages(dt);
            UpdateRunnerAnimation(v, dt, smoothVx, smoothVy, rawVy);
        }

        void UpdateRunnerAnimation(KineticSpriteVault v, float dt, float vx, float vy, float rawVy)
        {
            bool attacking = Time.time < attackUntil;
            var move = runner ? runner.Motion : KineticRunner.Move.Sprint;

            // Detect takeoff & landing for realistic squash/stretch + dust
            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f)
                {
                    squashAmount = 0.12f; // vertical launch stretch
                    EmitDust(5);
                    SpawnAfterimage(new Color(0.76f, 0.26f, 1.0f, 0.42f));
                }
                peakFallSpeed = Mathf.Max(peakFallSpeed, -rawVy);
            }
            else if (wasAirborne)
            {
                // Realistic landing compression squash proportional to fall speed
                float impactFactor = Mathf.Clamp01(peakFallSpeed / 15f);
                squashAmount = -Mathf.Lerp(0.08f, 0.20f, impactFactor);
                EmitDust(Mathf.RoundToInt(Mathf.Lerp(4, 10, impactFactor)));
                peakFallSpeed = 0f;
            }
            wasAirborne = airborne;

            // Damped spring recovery for squash & stretch
            squashAmount = Mathf.SmoothDamp(squashAmount, 0f, ref squashVel, 0.075f, 20f, dt);

            if (rolling && !wasRolling)
            {
                rollClock = 0f;
                EmitDust(7);
            }
            if (wall && !wasWall) wallClock = 0f;
            wasRolling = rolling;
            wasWall = wall;

            Sprite chosen = null;
            float baseScaleX = RunnerVisualScale;
            float baseScaleY = RunnerVisualScale;
            float targetY = FeetOffsetY;
            float targetAngle = 0f;
            bool showWeapon = true;
            bool spawnTrail = false;

            if (rolling || move == KineticRunner.Move.Roll)
            {
                rollClock += dt * 14.5f;
                int idx = Mathf.Clamp(Mathf.FloorToInt(rollClock), 0, 4);
                chosen = SafeGet(v.runnerRoll, idx);
                baseScaleX = RunnerVisualScale * 1.08f;
                baseScaleY = RunnerVisualScale * 1.08f;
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
                chosen = SafeGet(v.runnerWall, 5);
                targetAngle = -15f;
                baseScaleX = RunnerVisualScale * 1.12f;
                baseScaleY = RunnerVisualScale * 1.16f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (wall || move == KineticRunner.Move.WallRun || move == KineticRunner.Move.Mantle)
            {
                wallClock += dt * 13.5f;
                int idx = Mathf.FloorToInt(wallClock) % 3;
                chosen = SafeGet(v.runnerWall, idx);
                baseScaleX = RunnerVisualScale * 1.08f;
                baseScaleY = RunnerVisualScale * 1.08f;
                showWeapon = false;
                spawnTrail = true;
            }
            else if (move == KineticRunner.Move.WallKick)
            {
                wallClock += dt * 17f;
                int idx = Mathf.Clamp(3 + Mathf.FloorToInt(wallClock), 3, 5);
                chosen = SafeGet(v.runnerWall, idx);
                showWeapon = false;
                spawnTrail = true;
            }
            else if (low || move == KineticRunner.Move.Slide)
            {
                chosen = SafeGet(v.runnerMelee, 1);
                baseScaleX = RunnerVisualScale * 1.08f;
                baseScaleY = RunnerVisualScale * 1.04f;
                targetY = FeetOffsetY - 0.02f;
                targetAngle = 2f;
                spawnTrail = vx > 6f;
                slideDustTimer -= dt;
                if (slideDustTimer <= 0f)
                {
                    EmitDust(2);
                    slideDustTimer = 0.07f;
                }
            }
            else if (airborne || move == KineticRunner.Move.Jump || move == KineticRunner.Move.Vault)
            {
                // Realistic 3-stage airborne arc: tucked rise -> extended apex stride -> braced descent
                if (vy > 3.2f)
                {
                    chosen = SafeGet(v.runnerWall, 4);
                    targetAngle = Mathf.Clamp(vy * 0.9f, 2f, 11f);
                }
                else if (vy > -2.8f)
                {
                    chosen = SafeGet(v.runnerSprint, 2);
                    targetAngle = Mathf.Clamp(vy * 1.4f - 4f, -9f, 5f);
                }
                else
                {
                    chosen = SafeGet(v.runnerWall, 5);
                    targetAngle = Mathf.Clamp(vy * 0.85f, -13f, -2f);
                }
                baseScaleX = RunnerVisualScale * 1.12f;
                baseScaleY = RunnerVisualScale * 1.12f;
                spawnTrail = vx > 9.5f || (runner && runner.core && runner.core.Tethered);
            }
            else
            {
                // 8-Frame Ultra-Smooth Velocity-Synchronized Sprint Cycle
                float normSpeed = Mathf.Clamp01(vx / 12.5f);
                float rate = Mathf.Lerp(3.0f, 19.5f, normSpeed);
                animClock += dt * rate;
                int idx = vx < 0.35f ? 0 : Mathf.FloorToInt(animClock) % 8;
                chosen = SafeGet(v.runnerSprint, idx);

                // Realistic double-frequency stride bounce + aerodynamic forward lean
                float strideBob = vx < 0.4f ? 0f : Mathf.Abs(Mathf.Sin(animClock * Mathf.PI * 0.25f)) * (0.048f * normSpeed);
                targetY = FeetOffsetY + strideBob;
                targetAngle = -Mathf.Lerp(0f, 9.5f, normSpeed);

                // Emit subtle boot dust right on footstrike frames (1 and 5)
                if (idx != lastSprintFrame && vx > 3.2f)
                {
                    if (idx == 1 || idx == 5) EmitDust(2);
                    lastSprintFrame = idx;
                }
                spawnTrail = vx > 9.8f;
            }

            SetSpriteSmooth(chosen);

            // Apply damped squash & stretch (volume-preserving)
            float finalScaleX = baseScaleX * (1f - squashAmount * 0.65f);
            float finalScaleY = baseScaleY * (1f + squashAmount);

            float ease = 1f - Mathf.Exp(-20f * dt);
            spriteNode.localPosition = Vector3.Lerp(spriteNode.localPosition, new Vector3(0f, targetY, 0f), ease);
            spriteNode.localScale = Vector3.Lerp(spriteNode.localScale, new Vector3(finalScaleX, finalScaleY, 1f), ease);
            spriteNode.localRotation = Quaternion.Slerp(spriteNode.localRotation, Quaternion.Euler(0f, 0f, targetAngle), ease);

            // Spawn crisp neon-purple motion afterimages during high-speed traversal / parkour / melee
            afterimageTimer -= dt;
            if (spawnTrail && afterimageTimer <= 0f)
            {
                Color ghostTint = (runner && runner.core && runner.core.Phased)
                    ? new Color(0.92f, 0.72f, 1.0f, 0.50f)
                    : new Color(0.74f, 0.26f, 1.0f, 0.38f);
                SpawnAfterimage(ghostTint);
                afterimageTimer = 0.055f;
            }

            // Silhouette color (pure #000000 default; glowing neon-purple ghost when Phased)
            Color targetColor = Art.Ink;
            if (runner && runner.core)
            {
                if (runner.core.Phased) targetColor = new Color(0.78f, 0.36f, 1.0f, 0.62f);
                else if (runner.core.Siphoning) targetColor = new Color(0.08f, 0.02f, 0.12f, 1f);
            }
            bodyRenderer.color = Color.Lerp(bodyRenderer.color, targetColor, 1f - Mathf.Exp(-16f * dt));

            // Keep runner rim backlight & visor glint aligned cleanly with posture
            if (rimHalo)
            {
                rimHalo.transform.localPosition = new Vector3(0.04f, low ? -0.34f : 0.12f, 0f);
                float pulse = 0.52f + Mathf.Sin(Time.time * 4f) * 0.06f + Mathf.Clamp01(vx / 14f) * 0.14f;
                rimHalo.color = (runner && runner.core && runner.core.Siphoning)
                    ? new Color(1.0f, 0.24f, 0.56f, 0.66f)
                    : new Color(0.76f, 0.44f, 1.0f, pulse);
            }
            if (visorGlint)
            {
                visorGlint.enabled = !rolling;
                visorGlint.transform.localPosition = low
                    ? new Vector3(0.32f, -0.36f, 0f)
                    : new Vector3(0.22f, 0.62f + (targetY - FeetOffsetY), 0f);
            }

            // Held Weapon Sprite synced to equipped weapon + mouse aim + recoil kick
            if (weaponRenderer && weaponPivot)
            {
                Sprite wSprite = SafeGet(v.weapons, game.weapon);
                weaponRenderer.enabled = showWeapon && wSprite != null && game.Playing;
                if (weaponRenderer.enabled)
                {
                    weaponRenderer.sprite = wSprite;
                    weaponRenderer.color = targetColor;
                    Vector2 dir = game.aim.sqrMagnitude > 0.001f ? game.aim.normalized : Vector2.right;
                    float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    recoilKick = Mathf.MoveTowards(recoilKick, 0f, dt * 8f);

                    Vector3 gripPos = low ? new Vector3(0.22f, -0.34f, 0f) : new Vector3(0.18f, 0.22f + (targetY - FeetOffsetY), 0f);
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
            bool attacking = Time.time < attackUntil;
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
            float ease = 1f - Mathf.Exp(-18f * dt);

            spriteNode.localPosition = Vector3.Lerp(spriteNode.localPosition, new Vector3(0f, FeetOffsetY + bob, 0f), ease);
            spriteNode.localScale = Vector3.Lerp(spriteNode.localScale, new Vector3(scaleX, scaleY, 1f), ease);
            spriteNode.localRotation = Quaternion.Slerp(spriteNode.localRotation, Quaternion.Euler(0f, 0f, lean), ease);

            if (visorGlint)
            {
                visorGlint.transform.localPosition = new Vector3(facingLeft ? -0.18f : 0.18f, low ? 0.08f : 0.56f + bob, 0f);
            }
        }

        static Sprite SafeGet(Sprite[] arr, int index)
        {
            if (arr == null || arr.Length == 0) return null;
            return arr[Mathf.Clamp(index, 0, arr.Length - 1)];
        }
    }
}
