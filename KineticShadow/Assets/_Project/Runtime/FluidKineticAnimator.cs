using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// 100% Real Silhouette Sprite Animator (ZERO procedural stick-figure limbs!):
    /// - Drives the REAL sliced models from REFF45B007.png (6-frame alternating run cycle, Run&Shoot,
    ///   Recoil Fire, Density Drop, 5-frame Enforcer Sprint), parkour_expansion_v3.png (Idle, Jump/Vault,
    ///   Slide/Dash, Mantle), d8f1fe-2-new_version.png (Wall-Run/Kick, Roll, 6-Frame Melee, Shield/Interceptor),
    ///   and fb1226-5-extra.png (held weapon sprite).
    /// - Adds subtle Vector-style motion polish: smooth velocity lean, spring takeoff/landing squash-stretch,
    ///   footstep dust + audio on exact stride contacts, and full-sprite Sandevistan chromatic afterimages!
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        // Kept purely for EnforcerRagdoll structural binding compatibility
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { 0.45f, 0.44f, 0.45f, 0.44f, 0.31f, 0.29f, 0.31f, 0.29f };

        Transform root, spritePivot, weaponAnchor;
        SpriteRenderer mainRenderer, weaponRenderer, rimHalo;
        Light2D rimLight;
        ParticleSystem footDust;

        // Pooled real-sprite Sandevistan chromatic afterimages (clones the EXACT active silhouette sprite!)
        readonly SpriteRenderer[] ghostPool = new SpriteRenderer[10];
        readonly float[] ghostLife = new float[10];
        int ghostCursor, sandyColorStep;
        float ghostTimer;

        static readonly Color[] SandevistanSpectrum =
        {
            new(0.80f, 0.22f, 1.00f, 0.84f), // Electric Neon Purple
            new(1.00f, 0.16f, 0.80f, 0.82f), // Hot Cyber Magenta
            new(0.56f, 0.16f, 1.00f, 0.82f), // Deep Ultraviolet
            new(1.00f, 0.20f, 0.46f, 0.78f), // Crimson-Violet
            new(0.88f, 0.62f, 1.00f, 0.82f)  // Pale Lavender
        };

        Rigidbody2D body;
        EscapeGame game;
        KineticRunner runner;
        Agent agent;
        Art art;

        public bool low, rolling, wall, airborne;

        float runCycle, idleCycle, actionTime, attackUntil, landAbsorbUntil, introSandyFlashUntil;
        float smoothVx, smoothVy, vxVel, vyVel, smoothLean, peakFallSpeed;
        Vector2 springScale = Vector2.one, springScaleVel;
        bool wasAirborne, facingLeft;
        int strike, comboStep, lastFootIdx = -1;
        Vector2 aim = Vector2.right;

        // Real sprite world scale matching the 1.8m collider cleanly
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

            // Subtle atmospheric backlight mist behind #000000 silhouettes (clean Limbo/Vector readability)
            if (runner)
            {
                baseScale = 2.15f;
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.08f, 3.8f, 3.6f,
                    new Color(0.82f, 0.76f, 0.94f, 0.34f), 4);

                rimLight = Art.Node(transform, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.0f;
                rimLight.pointLightInnerRadius = 1.1f;
                rimLight.color = new Color(0.84f, 0.66f, 1.0f, 1f);
                rimLight.intensity = 0.72f;
            }
            else if (agent)
            {
                baseScale = agent.role == Role.Shield ? 2.55f : (agent.role == Role.Chaser ? 2.20f : 2.30f);
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.28f, 0.44f, 0.28f)
                    : new Color(0.72f, 0.66f, 0.86f, 0.24f);
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.06f, 3.2f, 3.0f, eHalo, 4);
            }

            mainRenderer = spritePivot.gameObject.AddComponent<SpriteRenderer>();
            mainRenderer.color = Art.Ink;
            mainRenderer.sortingOrder = agent ? 6 : 9;
            if (game.unlit) mainRenderer.sharedMaterial = game.unlit;

            // Held weapon sprite from fb1226-5-extra.png (aligned cleanly at runner's hands)
            if (runner)
            {
                weaponAnchor = Art.Node(spritePivot, "WeaponMount", 0.16f, 0.44f);
                weaponRenderer = weaponAnchor.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = 10;
                weaponAnchor.localScale = Vector3.one * 0.18f;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                InitSandevistanGhosts();
                InitFootDust();
            }

            // Invisible structural anchors for EnforcerRagdoll compatibility
            Vector2[] boneOffsets =
            {
                new(-0.08f, -0.10f), new(-0.08f, -0.52f), new(0.08f, -0.10f), new(0.08f, -0.52f),
                new(-0.12f, 0.45f), new(-0.12f, 0.16f), new(0.12f, 0.45f), new(0.12f, 0.16f)
            };
            for (int i = 0; i < 8; i++)
                bones[i] = Art.Node(root, "Bone_" + i, boneOffsets[i].x, boneOffsets[i].y);

            // Set initial real sprite immediately
            ApplyInitialSprite();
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

        void SpawnSpriteGhost(Color tint, float life = 1f)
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
            float decay = inSandy ? 2.1f : 5.2f;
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
                c.a = ghostLife[i] * (inSandy ? 0.72f : 0.36f);
                sr.color = c;
            }
        }

        void InitFootDust()
        {
            var go = Art.Node(transform, "FootDust", 0f, -0.88f).gameObject;
            footDust = go.AddComponent<ParticleSystem>();
            footDust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = footDust.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.20f, 0.36f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new Color(0.82f, 0.76f, 0.92f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            var emission = footDust.emission;
            emission.rateOverTime = 0f;
            var shape = footDust.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.10f;
            shape.rotation = new Vector3(-25f, -90f, 0f);
            var r = footDust.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = art.streak;
            r.sortingOrder = 7;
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
                if (runner) SpawnSpriteGhost(SandevistanSpectrum[0], 0.9f);
            }
        }

        public void StopPose()
        {
            if (rimHalo) rimHalo.enabled = false;
            if (agent && mainRenderer && game && game.sprites && game.sprites.enforcerKnockback != null && game.sprites.enforcerKnockback.Length > 0 && agent.role == Role.Chaser)
                mainRenderer.sprite = game.sprites.enforcerKnockback[0];
            enabled = false;
        }

        void Update()
        {
            if (!game || game.Paused || !mainRenderer || !game.sprites) return;

            bool inSandy = (game.clock && game.clock.Slow) || Time.unscaledTime < introSandyFlashUntil;
            float udt = Time.unscaledDeltaTime;
            float dt = agent ? udt * (game.clock ? game.clock.WorldTimeScale : 1f) : udt;

            float rawVx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float rawVy = body ? body.linearVelocity.y : 0f;
            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.05f, 120f, udt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.05f, 120f, udt);

            int dirSign = runner ? runner.Facing : (facingLeft ? -1 : 1);
            if (agent && agent.role == Role.Chaser && body && Mathf.Abs(body.linearVelocity.x) > 0.35f)
            {
                facingLeft = body.linearVelocity.x < 0f;
                dirSign = facingLeft ? -1 : 1;
            }

            // Takeoff stretch & landing squash feedback
            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f && runner)
                {
                    springScale = new Vector2(0.90f, 1.11f);
                    if (footDust) footDust.Emit(5);
                }
                peakFallSpeed = Mathf.Max(peakFallSpeed, -rawVy);
            }
            else if (wasAirborne)
            {
                float f = Mathf.Clamp01(peakFallSpeed / 15f);
                springScale = new Vector2(Mathf.Lerp(1.06f, 1.15f, f), Mathf.Lerp(0.94f, 0.85f, f));
                if (peakFallSpeed > 6.5f) landAbsorbUntil = Time.unscaledTime + 0.14f;
                if (runner)
                {
                    if (footDust) footDust.Emit(Mathf.RoundToInt(Mathf.Lerp(4, 10, f)));
                    if (game.audioFx && peakFallSpeed > 3.5f) game.audioFx.PlayLand(f);
                }
                peakFallSpeed = 0f;
            }
            wasAirborne = airborne;

            springScale.x = Mathf.SmoothDamp(springScale.x, 1f, ref springScaleVel.x, 0.08f, 20f, udt);
            springScale.y = Mathf.SmoothDamp(springScale.y, 1f, ref springScaleVel.y, 0.08f, 20f, udt);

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
            bool hideWeaponOverlay = false;

            if (anchored && v.runnerDensityDrop != null && v.runnerDensityDrop.Length > 0)
            {
                int idx = smoothVy < -6f ? 1 : 0;
                chosen = v.runnerDensityDrop[Mathf.Clamp(idx, 0, v.runnerDensityDrop.Length - 1)];
                hideWeaponOverlay = true;
            }
            else if (rolling && v.runnerRoll != null && v.runnerRoll.Length > 0)
            {
                int idx = Mathf.FloorToInt(idleCycle * 15f) % v.runnerRoll.Length;
                chosen = v.runnerRoll[idx];
                hideWeaponOverlay = true;
            }
            else if (attacking && strike > 0 && v.runnerMelee != null && v.runnerMelee.Length > 0)
            {
                int baseIdx = (comboStep * 2) % v.runnerMelee.Length;
                int offset = actionTime > 0.14f ? 1 : 0;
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
                    chosen = v.runnerSlideDash[Mathf.FloorToInt(idleCycle * 16f) % 2 == 0 ? 2 : 3];
                    targetLean = -6f;
                    hideWeaponOverlay = true;
                }
                else if (wall && v.runnerWall != null && v.runnerWall.Length >= 3)
                {
                    chosen = v.runnerWall[Mathf.FloorToInt(idleCycle * 12f) % 3];
                    hideWeaponOverlay = true;
                }
                else if (isWallKick && v.runnerWall != null && v.runnerWall.Length >= 6)
                {
                    chosen = v.runnerWall[4];
                    hideWeaponOverlay = true;
                }
                else if (isMantling && v.runnerMantle != null && v.runnerMantle.Length > 0)
                {
                    chosen = v.runnerMantle[Mathf.FloorToInt(idleCycle * 12f) % v.runnerMantle.Length];
                    hideWeaponOverlay = true;
                }
                else if (isVaulting && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 5)
                {
                    chosen = v.runnerJumpVault[3];
                    hideWeaponOverlay = true;
                }
                else if (introCrouch && v.runnerJumpVault != null && v.runnerJumpVault.Length > 0)
                {
                    chosen = v.runnerJumpVault[0];
                }
                else if ((isSliding || low) && v.runnerSlideDash != null && v.runnerSlideDash.Length >= 2)
                {
                    chosen = v.runnerSlideDash[smoothVx > 2.5f ? 1 : 0];
                    if (smoothVx > 3.5f && footDust && Time.frameCount % 4 == 0) footDust.Emit(1);
                    hideWeaponOverlay = true;
                }
                else if (airborne && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 5)
                {
                    if (smoothVy > 3.2f) { chosen = v.runnerJumpVault[1]; targetLean = 4f; }
                    else if (smoothVy > -2.5f) { chosen = v.runnerJumpVault[2]; targetLean = 0f; }
                    else { chosen = v.runnerJumpVault[4]; targetLean = -4f; }
                }
                else if (Time.unscaledTime < landAbsorbUntil && smoothVx < 3f && v.runnerJumpVault != null && v.runnerJumpVault.Length >= 6)
                {
                    chosen = v.runnerJumpVault[5];
                }
                else if (smoothVx > 0.45f && v.runnerRun6 != null && v.runnerRun6.Length > 0)
                {
                    // REAL 6-FRAME ALTERNATING RUN CYCLE from REFF45B007.png!
                    float fps = Mathf.Lerp(8.5f, 16.0f, Mathf.Clamp01(smoothVx / 11.5f));
                    runCycle += dt * fps;
                    int idx = Mathf.FloorToInt(runCycle) % v.runnerRun6.Length;
                    chosen = v.runnerRun6[idx];
                    targetLean = -Mathf.Clamp(smoothVx * 0.45f, 0f, 5.5f);

                    // Crisp footstep dust & subtle step audio on opposite foot strikes (0 & 3)
                    int footHalf = idx >= 3 ? 1 : 0;
                    if (footHalf != lastFootIdx && smoothVx > 2.5f)
                    {
                        lastFootIdx = footHalf;
                        if (footDust) footDust.Emit(2);
                        if (game.audioFx && game.Active) game.audioFx.PlayStep();
                    }
                }
                else if (v.runnerIdle != null && v.runnerIdle.Length > 0)
                {
                    int idx = Mathf.FloorToInt(idleCycle * 5.2f) % v.runnerIdle.Length;
                    chosen = v.runnerIdle[idx];
                }
            }

            if (chosen != null) mainRenderer.sprite = chosen;

            // Smooth physical lean & squash-stretch on the real silhouette sprite
            smoothLean = Mathf.Lerp(smoothLean, targetLean, 1f - Mathf.Exp(-14f * udt));
            spritePivot.localRotation = Quaternion.Euler(0f, 0f, smoothLean * dirSign);
            spritePivot.localScale = new Vector3(dirSign * baseScale * springScale.x, baseScale * springScale.y, 1f);

            // Phase-Shift translucent shimmer; otherwise crisp #000000 pure Limbo silhouette
            Color bodyTint = (runner.core && runner.core.Phased)
                ? new Color(0.78f, 0.36f, 1.0f, 0.62f)
                : Art.Ink;
            mainRenderer.color = bodyTint;

            // Held weapon overlay (from fb1226-5-extra.png)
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
                    // Weapons 0-2 point left on fb1226-5-extra.png, so flipX aligns barrel forward!
                    weaponRenderer.flipX = game.weapon < 3;
                }
            }

            // Real-sprite Sandevistan chromatic afterimage ribbon!
            TickSandevistanGhosts(udt, inSandy);
            bool spawnGhost = inSandy || isDashing || smoothVx > 11.8f;
            ghostTimer -= udt;
            if (spawnGhost && ghostTimer <= 0f)
            {
                Color col = inSandy
                    ? SandevistanSpectrum[sandyColorStep++ % SandevistanSpectrum.Length]
                    : new Color(0.76f, 0.26f, 1.0f, 0.44f);
                SpawnSpriteGhost(col, inSandy ? 1.0f : 0.78f);
                ghostTimer = inSandy ? 0.032f : 0.060f;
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
                int idx = attacking ? 2 : Mathf.FloorToInt(idleCycle * 10f) % v.cyberInterceptor.Length;
                chosen = v.cyberInterceptor[Mathf.Clamp(idx, 0, v.cyberInterceptor.Length - 1)];
            }
            else
            {
                // Tactical Enforcer Chaser: real 5-frame pursuit sprint & 4-frame baton strike from REFF45B007!
                if (attacking && v.enforcerBaton != null && v.enforcerBaton.Length > 0)
                {
                    chosen = v.enforcerBaton[Mathf.FloorToInt(actionTime * 14f) % v.enforcerBaton.Length];
                }
                else if (smoothVx > 0.45f && v.enforcerSprint != null && v.enforcerSprint.Length > 0)
                {
                    runCycle += dt * Mathf.Lerp(8f, 14f, Mathf.Clamp01(smoothVx / 11f));
                    chosen = v.enforcerSprint[Mathf.FloorToInt(runCycle) % v.enforcerSprint.Length];
                }
                else
                {
                    chosen = v.enforcerPatrol ? v.enforcerPatrol : FirstValid(v.enforcerSprint);
                }
            }

            if (chosen != null) mainRenderer.sprite = chosen;
            spritePivot.localScale = new Vector3(dirSign * baseScale, baseScale, 1f);
            spritePivot.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Clamp(smoothVx * 0.35f, 0f, 4f) * dirSign);
        }
    }
}
