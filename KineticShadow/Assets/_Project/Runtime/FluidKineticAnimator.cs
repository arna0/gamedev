using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// TRUE 60-FPS NEKKI / VECTOR SILHOUETTE SKELETAL MOTION ENGINE (ZERO slideshow sprite-flipping!):
    /// - Continuous exponential pose-blending across every single joint angle (Pelvis, Spine, Head,
    ///   Thigh L/R, Knee L/R, Foot L/R, UpperArm L/R, Elbow L/R, Jacket Coat-Tail, Twin Verlet Scarf)
    /// - Preserves the EXACT iconic Hooded Runner & Tactical Enforcer pure-#000000 silhouette design!
    /// - True biomechanical 60-FPS Sprint Cycle (full leg crossover, push-off extension, flight phase,
    ///   high-knee drive, opposite arm swing), Speed Vault, Power Slide, 360° Break-Fall Roll,
    ///   Wall-Run, Wall-Kick, Ledge Mantle, Kinetic Dash, Density Drop, 3-Hit Melee Combo, and
    ///   additive upper-body Weapon Aiming holding real sliced weapons from fb1226-5-extra.png!
    /// - Full-silhouette 60-FPS Sandevistan chromatic clones + wet-rooftop foot-splash droplets!
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { 0.43f, 0.42f, 0.43f, 0.42f, 0.30f, 0.28f, 0.30f, 0.28f };

        struct Pose
        {
            public float pelvisX, pelvisY, pelvisRot;
            public float spineAngle, headAngle, coatAngle;
            public float thighL, kneeL, footL;
            public float thighR, kneeR, footR;
            public float armL, elbowL;
            public float armR, elbowR;

            public static Pose Lerp(in Pose a, in Pose b, float t) => new Pose
            {
                pelvisX = Mathf.Lerp(a.pelvisX, b.pelvisX, t),
                pelvisY = Mathf.Lerp(a.pelvisY, b.pelvisY, t),
                pelvisRot = Mathf.LerpAngle(a.pelvisRot, b.pelvisRot, t),
                spineAngle = Mathf.LerpAngle(a.spineAngle, b.spineAngle, t),
                headAngle = Mathf.LerpAngle(a.headAngle, b.headAngle, t),
                coatAngle = Mathf.LerpAngle(a.coatAngle, b.coatAngle, t),
                thighL = Mathf.LerpAngle(a.thighL, b.thighL, t),
                kneeL = Mathf.LerpAngle(a.kneeL, b.kneeL, t),
                footL = Mathf.LerpAngle(a.footL, b.footL, t),
                thighR = Mathf.LerpAngle(a.thighR, b.thighR, t),
                kneeR = Mathf.LerpAngle(a.kneeR, b.kneeR, t),
                footR = Mathf.LerpAngle(a.footR, b.footR, t),
                armL = Mathf.LerpAngle(a.armL, b.armL, t),
                elbowL = Mathf.LerpAngle(a.elbowL, b.elbowL, t),
                armR = Mathf.LerpAngle(a.armR, b.armR, t),
                elbowR = Mathf.LerpAngle(a.elbowR, b.elbowR, t)
            };
        }

        // Articulated hierarchy
        Transform root, pelvis, spine, head, coatTail;
        Transform hipL, kneeL, ankleL, hipR, kneeR, ankleR;
        Transform shoulderL, elbowL, shoulderR, elbowR, weaponAnchor, scarfAnchor;

        SpriteRenderer[] bodyParts;
        SpriteRenderer[] spineLights;
        SpriteRenderer weaponRenderer, rimHalo, slashArc, visorDot;
        Light2D rimLight;
        ParticleSystem footDust, waterSplash;

        // Twin Verlet flowing cyberpunk scarf ribbons (matching the iconic double-tail scarf!)
        readonly LineRenderer[] scarfLines = new LineRenderer[2];
        readonly Vector2[][] scarfPos = { new Vector2[7], new Vector2[5] };
        readonly Vector2[][] scarfPrev = { new Vector2[7], new Vector2[5] };

        // Pooled 60-FPS full-silhouette Sandevistan chromatic clones (12 snapshots x 8 primary silhouette limbs)
        struct GhostSnap { public SpriteRenderer[] segs; public float life; }
        readonly GhostSnap[] ghosts = new GhostSnap[12];
        Transform[] ghostSources;
        int ghostCursor, sandyColorStep;
        float ghostTimer;

        static readonly Color[] SandevistanSpectrum =
        {
            new(0.80f, 0.22f, 1.00f, 0.86f),
            new(1.00f, 0.16f, 0.80f, 0.84f),
            new(0.56f, 0.16f, 1.00f, 0.84f),
            new(1.00f, 0.20f, 0.46f, 0.80f),
            new(0.88f, 0.62f, 1.00f, 0.84f)
        };

        Rigidbody2D body;
        EscapeGame game;
        KineticRunner runner;
        Agent agent;
        Art art;

        public bool low, rolling, wall, airborne;

        Pose currentPose;
        float gaitPhase, idleTime, actionTime, attackUntil, landCompress, landVel, peakFall;
        float smoothVx, smoothVy, vxVel, vyVel, slashFade, introSandyFlashUntil, recoilKick;
        bool wasAirborne, facingLeft;
        int strike, comboStep, lastStrideHalf = -1;
        Vector2 aim = Vector2.right;

        // Ground height of pelvis when standing straight (~0.84m above feet at local Y = -0.90)
        const float StandPelvisY = -0.06f;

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

            root = Art.Node(transform, "VectorRig");
            root.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);

            bool isHeavy = agent && agent.role == Role.Shield;
            bool isInterceptor = agent && agent.role == Role.Interceptor;
            bool isEnforcer = agent && !isInterceptor;
            float bulk = isHeavy ? 1.16f : (isEnforcer ? 1.06f : 1.0f);

            if (runner)
            {
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.08f, 3.8f, 3.6f,
                    new Color(0.82f, 0.76f, 0.94f, 0.34f), 4);

                rimLight = Art.Node(transform, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.2f;
                rimLight.pointLightInnerRadius = 1.1f;
                rimLight.color = new Color(0.84f, 0.66f, 1.0f, 1f);
                rimLight.intensity = 0.72f;
            }
            else if (agent)
            {
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.28f, 0.44f, 0.32f)
                    : new Color(0.72f, 0.66f, 0.86f, 0.24f);
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.06f, 3.3f, 3.1f, eHalo, 4);
            }

            var list = new System.Collections.Generic.List<SpriteRenderer>(18);
            int baseOrd = agent ? 6 : 9;
            SpriteRenderer Part(Transform parent, Sprite sp, float x, float y, float w, float h, int ordOff = 0, float ang = 0f)
            {
                var sr = Art.Shape(parent, sp, x, y, w, h, Art.Ink, baseOrd + ordOff, ang, game.unlit);
                list.Add(sr);
                return sr;
            }

            pelvis = Art.Node(root, "Pelvis", 0f, StandPelvisY);
            spine = Art.Node(pelvis, "Spine", 0f, 0.02f);
            var torsoSr = Part(spine, isEnforcer ? art.armorTorso : art.torso, 0f, 0f, 0.46f * bulk, 0.66f, 1);

            // Flowing cyberpunk jacket coat-tail on the Hooded Runner & Interceptor!
            if (runner || isInterceptor)
            {
                coatTail = Art.Node(pelvis, "CoatTail", -0.09f, 0.08f);
                Part(coatTail, art.coatTail, 0f, 0f, 0.30f, 0.46f, -1);
            }

            // Head (exact pointed Hooded Runner silhouette or Enforcer Tactical Helmet)
            head = Art.Node(spine, "Head", 0.03f, 0.56f);
            var headSr = Part(head, isEnforcer ? art.enforcerHelmet : art.hood, 0f, 0f, 0.42f * bulk, 0.42f * bulk, 2);

            // Subtle glowing eye/visor accent (crimson on enemies, crisp neon-purple on runner during Sandevistan!)
            visorDot = Art.Shape(head, art.glow, 0.12f, 0.16f, 0.09f, 0.055f,
                runner ? new Color(0.84f, 0.38f, 1f, 0.55f) : Art.Signal, baseOrd + 4, 0f, game.unlit);

            // Back Leg (L) — sorted behind torso
            hipL = Art.Node(pelvis, "HipL", -0.04f, 0.01f);
            var thighLSr = Part(hipL, art.thigh, 0f, 0f, 0.26f * bulk, 0.48f, -2);
            kneeL = Art.Node(hipL, "KneeL", 0f, -lengths[0]);
            var shinLSr = Part(kneeL, art.shin, 0f, 0f, 0.22f * bulk, 0.46f, -2);
            ankleL = Art.Node(kneeL, "AnkleL", 0f, -lengths[1]);
            Part(ankleL, art.boot, 0f, 0.02f, 0.28f * bulk, 0.14f, -2);

            // Front Leg (R) — sorted over torso hip seamlessly
            hipR = Art.Node(pelvis, "HipR", 0.04f, 0.01f);
            var thighRSr = Part(hipR, art.thigh, 0f, 0f, 0.27f * bulk, 0.48f, 2);
            kneeR = Art.Node(hipR, "KneeR", 0f, -lengths[2]);
            var shinRSr = Part(kneeR, art.shin, 0f, 0f, 0.23f * bulk, 0.46f, 2);
            ankleR = Art.Node(kneeR, "AnkleR", 0f, -lengths[3]);
            Part(ankleR, art.boot, 0f, 0.02f, 0.28f * bulk, 0.14f, 2);

            // Back Arm (L)
            shoulderL = Art.Node(spine, "ShoulderL", -0.05f, 0.48f);
            var uArmLSr = Part(shoulderL, art.upperArm, 0f, 0f, 0.19f * bulk, 0.34f, -3);
            elbowL = Art.Node(shoulderL, "ElbowL", 0f, -lengths[4]);
            Part(elbowL, isInterceptor ? art.bladeArm : art.forearm, 0f, 0f, 0.17f * bulk, isInterceptor ? 0.46f : 0.32f, -3);

            // Front Arm (R) + Weapon Mount
            shoulderR = Art.Node(spine, "ShoulderR", 0.05f, 0.48f);
            var uArmRSr = Part(shoulderR, art.upperArm, 0f, 0f, 0.20f * bulk, 0.34f, 3);
            elbowR = Art.Node(shoulderR, "ElbowR", 0f, -lengths[6]);
            Part(elbowR, isInterceptor ? art.bladeArm : art.forearm, 0f, 0f, 0.18f * bulk, isInterceptor ? 0.46f : 0.32f, 3);

            // Bind bones[0..7] directly for real ragdoll limb physics when Enforcers get knocked out!
            bones[0] = hipL; bones[1] = kneeL; bones[2] = hipR; bones[3] = kneeR;
            bones[4] = shoulderL; bones[5] = elbowL; bones[6] = shoulderR; bones[7] = elbowR;

            bodyParts = list.ToArray();

            if (runner)
            {
                // 5 glowing Edgerunners dorsal cyber-spine lights along the back during Sandevistan!
                spineLights = new SpriteRenderer[5];
                for (int i = 0; i < 5; i++)
                {
                    spineLights[i] = Art.Shape(spine, art.box, -0.105f, 0.11f + i * 0.088f, 0.055f, 0.042f,
                        new Color(0.78f, 0.28f, 1f, 0.22f), baseOrd + 4, 8f, game.unlit);
                }

                // Real sliced weapon sprite from fb1226-5-extra.png held cleanly in front hand!
                weaponAnchor = Art.Node(elbowR, "WeaponMount", 0.01f, -0.25f);
                weaponRenderer = weaponAnchor.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = Art.Ink;
                weaponRenderer.sortingOrder = baseOrd + 4;
                weaponAnchor.localScale = Vector3.one * 0.36f;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                // Iconic Twin-Tail Verlet Cloth Scarf anchored cleanly at hood collar!
                scarfAnchor = Art.Node(head, "ScarfCollar", -0.11f, 0.04f);
                InitScarves();

                // Neon-purple melee slash arc FX
                slashArc = Art.Shape(root, art.beam, 0.85f, 0.12f, 1.45f, 0.42f, Color.clear, 13, 18f);
                slashArc.enabled = false;

                ghostSources = new[]
                {
                    torsoSr.transform, headSr.transform,
                    thighLSr.transform, shinLSr.transform,
                    thighRSr.transform, shinRSr.transform,
                    uArmLSr.transform, uArmRSr.transform
                };
                InitSandevistanGhosts();
                InitFootParticles();
            }

            currentPose = EvalIdlePose(0f);
            ApplyPose(currentPose);
        }

        void InitScarves()
        {
            for (int s = 0; s < 2; s++)
            {
                var go = Art.Node(transform, "ScarfTail_" + s).gameObject;
                var lr = scarfLines[s] = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = art.streak;
                lr.positionCount = scarfPos[s].Length;
                lr.useWorldSpace = true;
                lr.startWidth = s == 0 ? 0.082f : 0.055f;
                lr.endWidth = 0.012f;
                lr.startColor = lr.endColor = Art.Ink;
                lr.sortingOrder = 8;
                lr.numCapVertices = 2;
                Vector2 p = scarfAnchor.position;
                for (int i = 0; i < scarfPos[s].Length; i++)
                {
                    scarfPos[s][i] = scarfPrev[s][i] = p - new Vector2(i * 0.11f, s * 0.04f);
                    lr.SetPosition(i, scarfPos[s][i]);
                }
            }
        }

        void UpdateScarves(float dt, int dirSign, bool inSandy)
        {
            if (!scarfAnchor) return;
            Vector2 anchor = scarfAnchor.position;
            float t = Time.unscaledTime;
            float subDt = Mathf.Clamp(dt, 0.004f, 0.022f);
            bool phased = runner.core && runner.core.Phased;

            for (int s = 0; s < 2; s++)
            {
                var lr = scarfLines[s];
                if (!lr) continue;
                var pos = scarfPos[s];
                var prev = scarfPrev[s];
                float segLen = s == 0 ? 0.115f : 0.10f;
                Vector2 wind = new Vector2(-dirSign * (6.2f + smoothVx * 1.15f),
                    Mathf.Sin(t * (inSandy ? 19f : 9f) + s * 1.6f) * 2.4f - (1.6f + s * 0.9f) - smoothVy * 0.16f);

                pos[0] = prev[0] = anchor + new Vector2(0f, -s * 0.03f);
                for (int i = 1; i < pos.Length; i++)
                {
                    Vector2 cur = pos[i];
                    Vector2 vel = (cur - prev[i]) * 0.85f;
                    prev[i] = cur;
                    float flutter = Mathf.Sin(t * 14f - i * 1.25f + s * 2.2f) * (1.6f + smoothVx * 0.36f);
                    pos[i] = cur + vel + (wind + new Vector2(0f, flutter)) * (subDt * subDt);
                }
                for (int it = 0; it < 3; it++)
                {
                    pos[0] = anchor + new Vector2(0f, -s * 0.03f);
                    for (int i = 1; i < pos.Length; i++)
                    {
                        Vector2 d = pos[i] - pos[i - 1];
                        float mag = d.magnitude;
                        if (mag > 0.0001f) pos[i] = pos[i - 1] + d * (segLen / mag);
                    }
                }
                for (int i = 0; i < pos.Length; i++) lr.SetPosition(i, pos[i]);

                lr.startColor = phased ? new Color(0.78f, 0.36f, 1f, 0.62f) : Art.Ink;
                lr.endColor = inSandy ? Art.NeonPurple : (phased ? new Color(0.78f, 0.36f, 1f, 0.35f) : Art.Ink);
            }
        }

        void InitSandevistanGhosts()
        {
            Sprite[] shapes = { art.torso, art.hood, art.thigh, art.shin, art.thigh, art.shin, art.upperArm, art.upperArm };
            for (int i = 0; i < ghosts.Length; i++)
            {
                var holder = Art.Node(game.stage, "SandyGhost_" + i);
                var arr = new SpriteRenderer[shapes.Length];
                for (int k = 0; k < shapes.Length; k++)
                {
                    arr[k] = Art.Shape(holder, shapes[k], 0, 0, 1, 1, Color.clear, 5, 0, game.unlit);
                    arr[k].enabled = false;
                }
                ghosts[i] = new GhostSnap { segs = arr, life = 0f };
            }
        }

        public void SpawnSpriteGhost(Color tint, float life = 1f)
        {
            if (ghostSources == null || ghosts[ghostCursor].segs == null) return;
            var segs = ghosts[ghostCursor].segs;
            for (int k = 0; k < segs.Length && k < ghostSources.Length; k++)
            {
                if (!segs[k] || !ghostSources[k]) continue;
                segs[k].transform.SetPositionAndRotation(ghostSources[k].position, ghostSources[k].rotation);
                segs[k].transform.localScale = ghostSources[k].lossyScale;
                segs[k].color = tint;
                segs[k].enabled = true;
            }
            ghosts[ghostCursor].life = life;
            ghostCursor = (ghostCursor + 1) % ghosts.Length;
        }

        void TickSandevistanGhosts(float udt, bool inSandy)
        {
            float decay = inSandy ? 2.1f : 5.0f;
            for (int i = 0; i < ghosts.Length; i++)
            {
                if (ghosts[i].life <= 0f || ghosts[i].segs == null) continue;
                ghosts[i].life = Mathf.Max(0f, ghosts[i].life - udt * decay);
                bool alive = ghosts[i].life > 0.01f;
                for (int k = 0; k < ghosts[i].segs.Length; k++)
                {
                    var sr = ghosts[i].segs[k];
                    if (!sr) continue;
                    sr.enabled = alive;
                    if (alive)
                    {
                        Color c = sr.color;
                        c.a = ghosts[i].life * (inSandy ? 0.72f : 0.36f);
                        sr.color = c;
                    }
                }
            }
        }

        void InitFootParticles()
        {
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

        public void EmitSplash(int count) { if (waterSplash) waterSplash.Emit(count); }

        public void Attack(Vector2 axis, int pose)
        {
            aim = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.right;
            strike = pose;
            actionTime = 0f;
            attackUntil = Time.unscaledTime + (pose == 0 ? 0.24f : 0.32f);
            if (pose == 0) recoilKick = 1f;
            else
            {
                comboStep = (comboStep + 1) % 3;
                if (runner)
                {
                    SpawnSpriteGhost(SandevistanSpectrum[0], 0.90f);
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
            if (visorDot) visorDot.enabled = false;
            enabled = false;
        }

        // === TRUE 60-FPS BIOMECHANICAL POSE EVALUATORS ===
        // Convention: limbs point straight down (-Y) at 0 deg; +angle swings limb FORWARD (+X); -angle swings BACKWARD (-X).
        // Knees bend BACKWARD (-angle); Elbows bend FORWARD (+angle).

        static Pose EvalIdlePose(float t)
        {
            float breathe = Mathf.Sin(t * 2.5f);
            return new Pose
            {
                pelvisY = StandPelvisY - 0.05f + breathe * 0.016f,
                spineAngle = -9f + breathe * 1.8f,
                headAngle = 8f - breathe * 1.2f,
                coatAngle = -14f + Mathf.Sin(t * 3.8f) * 5f,
                thighL = -16f, kneeL = -16f, footL = 18f,
                thighR = 22f, kneeR = -22f, footR = 2f,
                armL = -24f, elbowL = 32f,
                armR = 16f, elbowR = 46f
            };
        }

        static Pose EvalSprintPose(float phase, float speed01)
        {
            // Asymmetric athletic sprinting cycle: high front knee drive + explosive rear extension!
            float sL = Mathf.Sin(phase), cL = Mathf.Cos(phase);
            float sR = Mathf.Sin(phase + Mathf.PI), cR = Mathf.Cos(phase + Mathf.PI);

            float strideAmp = Mathf.Lerp(26f, 64f, speed01);
            float thL = sL * strideAmp + Mathf.Lerp(4f, 12f, speed01);
            float thR = sR * strideAmp + Mathf.Lerp(4f, 12f, speed01);

            // Real human running knee flexion: bends sharply (~105 deg) during rear-to-front recovery, extends nearly straight on push-off!
            float knL = -Mathf.Lerp(14f, 108f, Mathf.Clamp01(0.50f - 0.55f * cL + 0.25f * Mathf.Max(0f, -sL))) * Mathf.Lerp(0.55f, 1f, speed01);
            float knR = -Mathf.Lerp(14f, 108f, Mathf.Clamp01(0.50f - 0.55f * cR + 0.25f * Mathf.Max(0f, -sR))) * Mathf.Lerp(0.55f, 1f, speed01);

            // Ankle articulation: toe-off plantarflexion at rear, dorsiflexion before heel strike
            float ftL = Mathf.Lerp(-26f, 22f, 0.5f + 0.5f * sL);
            float ftR = Mathf.Lerp(-26f, 22f, 0.5f + 0.5f * sR);

            // Opposite arm pumping with bent athletic elbows (85-105 deg)
            float armAmp = Mathf.Lerp(24f, 62f, speed01);
            float aL = sR * armAmp - 6f;
            float aR = sL * armAmp - 6f;
            float elL = Mathf.Lerp(58f, 108f, 0.5f + 0.5f * sR);
            float elR = Mathf.Lerp(58f, 108f, 0.5f + 0.5f * sL);

            // Double-frequency vertical center-of-mass bounce (lowest on stance absorption, highest in flight phase!)
            float bounce = Mathf.Abs(Mathf.Sin(phase)) * Mathf.Lerp(0.03f, 0.11f, speed01) - Mathf.Lerp(0.03f, 0.08f, speed01);

            return new Pose
            {
                pelvisY = StandPelvisY + bounce,
                spineAngle = -Mathf.Lerp(12f, 29f, speed01) + Mathf.Sin(phase * 2f) * 2.5f,
                headAngle = Mathf.Lerp(10f, 22f, speed01),
                coatAngle = -Mathf.Lerp(26f, 64f, speed01) + Mathf.Sin(phase * 2f) * 8f,
                thighL = thL, kneeL = knL, footL = ftL,
                thighR = thR, kneeR = knR, footR = ftR,
                armL = aL, elbowL = elL,
                armR = aR, elbowR = elR
            };
        }

        static Pose EvalAirPose(float vy, float vx)
        {
            float rise01 = Mathf.InverseLerp(-10f, 11f, vy);
            float apex01 = 1f - Mathf.Clamp01(Mathf.Abs(vy) / 5.5f);
            // Explosive lead knee drive on takeoff -> compact athletic tuck at apex -> reaching landing leg on descent!
            return new Pose
            {
                pelvisY = StandPelvisY + 0.04f,
                spineAngle = Mathf.Lerp(-12f, -26f, rise01) - apex01 * 10f,
                headAngle = 14f,
                coatAngle = -42f - Mathf.Clamp(vx * 2f, 0f, 30f),
                thighL = Mathf.Lerp(-24f, -46f, rise01) + apex01 * 56f,
                kneeL = Mathf.Lerp(-22f, -96f, rise01) - apex01 * 24f,
                footL = -16f,
                thighR = Mathf.Lerp(34f, 84f, rise01),
                kneeR = Mathf.Lerp(-26f, -104f, rise01),
                footR = 12f,
                armL = Mathf.Lerp(82f, -48f, rise01),
                elbowL = Mathf.Lerp(32f, 88f, rise01),
                armR = Mathf.Lerp(112f, 68f, rise01),
                elbowR = Mathf.Lerp(26f, 74f, rise01)
            };
        }

        static Pose EvalVaultPose(float u)
        {
            // Smooth 3-phase Vector Speed/Kong Vault: hand-plant -> horizontal leg sweep -> clear off!
            float sweep = Mathf.Sin(u * Mathf.PI);
            return new Pose
            {
                pelvisY = StandPelvisY + 0.06f + sweep * 0.14f,
                pelvisRot = -sweep * 26f,
                spineAngle = -38f - sweep * 24f,
                headAngle = 32f,
                coatAngle = -72f,
                thighL = Mathf.Lerp(-48f, 76f, u), kneeL = -88f * sweep - 24f, footL = -22f,
                thighR = Mathf.Lerp(42f, 92f, u), kneeR = -96f * sweep - 20f, footR = -18f,
                armL = Mathf.Lerp(45f, -72f, u), elbowL = 22f,
                armR = Mathf.Lerp(65f, -55f, u), elbowR = 18f
            };
        }

        static Pose EvalSlidePose(float vx)
        {
            float spd = Mathf.Clamp01(vx / 10f);
            return new Pose
            {
                pelvisY = -0.58f,
                spineAngle = 42f + spd * 10f, // Leaning back cleanly like Vector power slide!
                headAngle = -34f,
                coatAngle = -68f,
                thighL = 28f, kneeL = -126f, footL = -12f, // Rear leg tucked flat under hip
                thighR = 88f, kneeR = -12f, footR = 24f,  // Lead leg extended straight forward!
                armL = -54f, elbowL = 26f,                 // Trailing palm skimming rooftop sparks
                armR = 46f, elbowR = 54f
            };
        }

        static Pose EvalCrouchPose(float t)
        {
            return new Pose
            {
                pelvisY = -0.44f + Mathf.Sin(t * 3f) * 0.012f,
                spineAngle = -42f,
                headAngle = 34f,
                coatAngle = -28f,
                thighL = 42f, kneeL = -118f, footL = 44f,
                thighR = 72f, kneeR = -102f, footR = 28f,
                armL = -24f, elbowL = 62f,
                armR = 38f, elbowR = 64f
            };
        }

        static Pose EvalRollPose(float u)
        {
            // Continuous 360-degree tucked break-fall forward somersault!
            float tuck = Mathf.Sin(u * Mathf.PI);
            return new Pose
            {
                pelvisY = Mathf.Lerp(-0.34f, -0.46f, tuck),
                pelvisRot = -u * 360f,
                spineAngle = -44f * tuck - 18f,
                headAngle = -28f * tuck,
                coatAngle = -55f,
                thighL = 88f * tuck + 18f, kneeL = -132f * tuck - 24f, footL = 10f,
                thighR = 96f * tuck + 24f, kneeR = -138f * tuck - 20f, footR = 10f,
                armL = 74f * tuck, elbowL = 105f * tuck + 20f,
                armR = 84f * tuck, elbowR = 110f * tuck + 20f
            };
        }

        static Pose EvalWallRunPose(float t)
        {
            float step = Mathf.Sin(t * 16f);
            return new Pose
            {
                pelvisX = -0.10f,
                pelvisY = StandPelvisY + 0.05f,
                spineAngle = -28f,
                headAngle = 20f,
                coatAngle = -52f,
                thighL = 38f + step * 34f, kneeL = -78f - Mathf.Max(0f, step) * 28f, footL = 18f,
                thighR = 38f - step * 34f, kneeR = -78f - Mathf.Max(0f, -step) * 28f, footR = 18f,
                armL = 115f - step * 26f, elbowL = 42f,
                armR = 115f + step * 26f, elbowR = 42f
            };
        }

        static Pose EvalWallKickPose(float u)
        {
            return new Pose
            {
                pelvisY = StandPelvisY + 0.08f,
                spineAngle = Mathf.Lerp(18f, -24f, u),
                headAngle = 10f,
                coatAngle = -60f,
                thighL = Mathf.Lerp(-52f, 24f, u), kneeL = Mathf.Lerp(-16f, -72f, u), footL = -24f,
                thighR = Mathf.Lerp(64f, 48f, u), kneeR = Mathf.Lerp(-92f, -44f, u), footR = 16f,
                armL = Mathf.Lerp(-44f, 64f, u), elbowL = 45f,
                armR = Mathf.Lerp(78f, -22f, u), elbowR = 54f
            };
        }

        static Pose EvalMantlePose(float u)
        {
            // Smooth 4-stage ledge grab -> pull-up -> knee drive -> push up onto roof!
            return new Pose
            {
                pelvisY = Mathf.Lerp(-0.34f, StandPelvisY + 0.05f, u),
                spineAngle = Mathf.Lerp(-16f, -34f, Mathf.Sin(u * Mathf.PI)),
                headAngle = 22f,
                coatAngle = -35f,
                thighL = Mathf.Lerp(-14f, 28f, u), kneeL = Mathf.Lerp(-48f, -68f, u), footL = 10f,
                thighR = Mathf.Lerp(16f, 84f, Mathf.Sin(u * Mathf.PI * 0.85f)), kneeR = -96f, footR = 18f,
                armL = Mathf.Lerp(158f, 24f, u), elbowL = Mathf.Lerp(22f, 78f, Mathf.Sin(u * Mathf.PI)),
                armR = Mathf.Lerp(152f, 34f, u), elbowR = Mathf.Lerp(26f, 84f, Mathf.Sin(u * Mathf.PI))
            };
        }

        static Pose EvalDashPose()
        {
            return new Pose
            {
                pelvisY = StandPelvisY - 0.14f,
                spineAngle = -48f,
                headAngle = 38f,
                coatAngle = -82f,
                thighL = -58f, kneeL = -42f, footL = -30f,
                thighR = 64f, kneeR = -88f, footR = 12f,
                armL = -78f, elbowL = 22f,
                armR = 58f, elbowR = 62f
            };
        }

        static Pose EvalAnchorDropPose()
        {
            return new Pose
            {
                pelvisY = StandPelvisY - 0.10f,
                spineAngle = -38f,
                headAngle = -14f,
                coatAngle = 82f, // Coat whips straight upward from meteor dive velocity!
                thighL = 78f, kneeL = -124f, footL = -16f,
                thighR = 86f, kneeR = -128f, footR = -16f,
                armL = 44f, elbowL = 96f,
                armR = 52f, elbowR = 102f
            };
        }

        static Pose EvalMeleePose(int style, int combo, float u)
        {
            float snap = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
            if (style == 2) // Low sweep kick
            {
                return new Pose
                {
                    pelvisY = -0.54f, spineAngle = 36f, headAngle = -24f, coatAngle = -64f,
                    thighL = 18f, kneeL = -120f, footL = 0f,
                    thighR = 96f * snap + 22f, kneeR = -8f, footR = 18f,
                    armL = -64f, elbowL = 20f, armR = 54f, elbowR = 56f
                };
            }
            if (style == 3 || combo == 1) // Flying high kick!
            {
                return new Pose
                {
                    pelvisY = StandPelvisY + 0.08f, spineAngle = 26f * snap - 10f, headAngle = -10f, coatAngle = -65f,
                    thighL = -34f, kneeL = -62f, footL = -18f,
                    thighR = 108f * snap + 16f, kneeR = -12f, footR = 24f,
                    armL = -58f, elbowL = 42f, armR = 38f, elbowR = 88f
                };
            }
            // Crisp forward kinetic punch cross
            return new Pose
            {
                pelvisY = StandPelvisY - 0.08f, spineAngle = -26f - snap * 12f, headAngle = 22f, coatAngle = -48f,
                thighL = -36f, kneeL = -24f, footL = 12f,
                thighR = 46f, kneeR = -44f, footR = 4f,
                armL = -42f, elbowL = 86f,
                armR = 96f * snap + 24f, elbowR = Mathf.Lerp(82f, 10f, snap)
            };
        }

        void ApplyPose(in Pose p)
        {
            pelvis.localPosition = new Vector3(p.pelvisX, p.pelvisY + landCompress, 0f);
            pelvis.localRotation = Quaternion.Euler(0f, 0f, p.pelvisRot);
            spine.localRotation = Quaternion.Euler(0f, 0f, p.spineAngle);
            head.localRotation = Quaternion.Euler(0f, 0f, p.headAngle);
            if (coatTail) coatTail.localRotation = Quaternion.Euler(0f, 0f, p.coatAngle);

            hipL.localRotation = Quaternion.Euler(0f, 0f, p.thighL);
            kneeL.localRotation = Quaternion.Euler(0f, 0f, p.kneeL);
            ankleL.localRotation = Quaternion.Euler(0f, 0f, p.footL);

            hipR.localRotation = Quaternion.Euler(0f, 0f, p.thighR);
            kneeR.localRotation = Quaternion.Euler(0f, 0f, p.kneeR);
            ankleR.localRotation = Quaternion.Euler(0f, 0f, p.footR);

            shoulderL.localRotation = Quaternion.Euler(0f, 0f, p.armL);
            elbowL.localRotation = Quaternion.Euler(0f, 0f, p.elbowL);
            shoulderR.localRotation = Quaternion.Euler(0f, 0f, p.armR);
            elbowR.localRotation = Quaternion.Euler(0f, 0f, p.elbowR);
        }

        void Update()
        {
            if (!game || game.Paused) return;

            bool inSandy = (game.clock && game.clock.Slow) || Time.unscaledTime < introSandyFlashUntil;
            float udt = Time.unscaledDeltaTime;
            float dt = agent ? udt * (game.clock ? game.clock.WorldTimeScale : 1f) : udt;

            float rawVx = body ? Mathf.Abs(body.linearVelocity.x) : 0f;
            float rawVy = body ? body.linearVelocity.y : 0f;
            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.045f, 140f, udt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.045f, 140f, udt);
            recoilKick = Mathf.MoveTowards(recoilKick, 0f, udt * 6.5f);

            int dirSign = runner ? runner.Facing : (facingLeft ? -1 : 1);
            if (agent && body && Mathf.Abs(body.linearVelocity.x) > 0.35f)
            {
                facingLeft = body.linearVelocity.x < 0f;
                dirSign = facingLeft ? -1 : 1;
            }
            root.localScale = new Vector3(dirSign, 1f, 1f);

            // Landing knee compression & wet-rooftop water splashes
            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f && runner)
                {
                    if (footDust) footDust.Emit(5);
                    if (waterSplash) waterSplash.Emit(6);
                }
                peakFall = Mathf.Max(peakFall, -rawVy);
            }
            else if (wasAirborne)
            {
                float f = Mathf.Clamp01(peakFall / 15f);
                landCompress = -Mathf.Lerp(0.06f, 0.28f, f);
                if (runner)
                {
                    if (footDust) footDust.Emit(Mathf.RoundToInt(Mathf.Lerp(4, 11, f)));
                    if (waterSplash) waterSplash.Emit(Mathf.RoundToInt(Mathf.Lerp(5, 14, f)));
                    if (game.audioFx && peakFall > 3.5f) game.audioFx.PlayLand(f);
                }
                peakFall = 0f;
            }
            wasAirborne = airborne;
            landCompress = Mathf.SmoothDamp(landCompress, 0f, ref landVel, 0.085f, 20f, udt);

            if (slashFade > 0f && slashArc)
            {
                slashFade = Mathf.Max(0f, slashFade - udt * 7.5f);
                if (slashFade <= 0.01f) slashArc.enabled = false;
                else
                {
                    Color sc = slashArc.color; sc.a = slashFade; slashArc.color = sc;
                    float stretch = 1f + (1f - slashFade) * 0.45f;
                    slashArc.transform.localScale = new Vector3(1.45f * stretch, 0.42f * slashFade, 1f);
                }
            }

            idleTime += dt;
            actionTime += dt;

            // Advance continuous 60-FPS gait phase locked to real physical horizontal speed (ZERO foot sliding!)
            float speed01 = Mathf.Clamp01(smoothVx / 11.8f);
            if (!airborne && !low && !rolling && !wall && smoothVx > 0.35f)
            {
                // Stride wavelength ~2.45m per full 2*PI cycle -> true grounded foot velocity!
                gaitPhase += dt * (smoothVx * 2.55f);
                int strideHalf = Mathf.FloorToInt(gaitPhase / Mathf.PI) & 1;
                if (strideHalf != lastStrideHalf && smoothVx > 2.0f && runner)
                {
                    lastStrideHalf = strideHalf;
                    if (footDust) footDust.Emit(2);
                    if (waterSplash) waterSplash.Emit(3);
                    if (game.audioFx && game.Active) game.audioFx.PlayStep();
                }
            }

            // Select target pose & silky exponential blend rate!
            Pose target;
            float blendRate = 22f;
            bool attacking = Time.unscaledTime < attackUntil;
            bool anchored = runner && runner.core && runner.core.Anchored;
            var motion = runner ? runner.Motion : KineticRunner.Move.Idle;
            bool isDashing = runner && motion == KineticRunner.Move.Dash;
            bool isVaulting = runner && motion == KineticRunner.Move.Vault;
            bool isMantling = runner && motion == KineticRunner.Move.Mantle;
            bool isWallKick = runner && motion == KineticRunner.Move.WallKick;
            bool isSliding = (runner && motion == KineticRunner.Move.Slide) || (low && smoothVx > 2.2f);
            bool hideWeapon = false;

            if (anchored) { target = EvalAnchorDropPose(); blendRate = 26f; hideWeapon = true; }
            else if (rolling) { target = EvalRollPose(Mathf.Clamp01(runner ? runner.MoveElapsed / 0.42f : actionTime * 2.4f)); blendRate = 38f; hideWeapon = true; }
            else if (attacking && strike > 0) { target = EvalMeleePose(strike, comboStep, actionTime / 0.32f); blendRate = 32f; hideWeapon = true; }
            else if (isDashing) { target = EvalDashPose(); blendRate = 30f; hideWeapon = true; }
            else if (isVaulting) { target = EvalVaultPose(Mathf.Clamp01(runner.MoveElapsed / 0.34f)); blendRate = 30f; hideWeapon = true; }
            else if (isMantling) { target = EvalMantlePose(Mathf.Clamp01(runner.MoveElapsed / 0.34f)); blendRate = 28f; hideWeapon = true; }
            else if (isWallKick) { target = EvalWallKickPose(Mathf.Clamp01(runner.MoveElapsed / 0.28f)); blendRate = 30f; hideWeapon = true; }
            else if (wall) { target = EvalWallRunPose(idleTime); blendRate = 24f; hideWeapon = true; }
            else if (runner && runner.IntroCrouching) { target = EvalCrouchPose(idleTime); blendRate = 18f; }
            else if (isSliding)
            {
                target = EvalSlidePose(smoothVx);
                blendRate = 26f;
                hideWeapon = true;
                if (runner && Time.frameCount % 3 == 0) { if (footDust) footDust.Emit(1); if (waterSplash) waterSplash.Emit(2); }
            }
            else if (low) { target = EvalCrouchPose(idleTime); blendRate = 22f; }
            else if (airborne) { target = EvalAirPose(smoothVy, smoothVx); blendRate = 18f; }
            else if (smoothVx > 0.38f) { target = EvalSprintPose(gaitPhase, speed01); blendRate = 24f; }
            else { target = EvalIdlePose(idleTime); blendRate = 16f; }

            // Additive upper-body weapon aiming! Legs keep sprinting smoothly at 60 FPS while front arm tracks mouse!
            if (runner && !hideWeapon && game.Active)
            {
                Vector2 localAim = new Vector2(Mathf.Abs(aim.x), aim.y);
                float aimDeg = Mathf.Atan2(localAim.y, Mathf.Max(0.15f, localAim.x)) * Mathf.Rad2Deg;
                float clampedAim = Mathf.Clamp(aimDeg, -55f, 65f);
                float recoilKickDeg = recoilKick * 24f;
                // Arm points straight down (-90 deg) at 0, so +90 points straight forward!
                target.armR = 90f + clampedAim - target.spineAngle + recoilKickDeg;
                target.elbowR = 14f + recoilKick * 18f;
            }

            // Smooth exponential pose interpolation (ZERO frame pop / ZERO slideshow!)
            float alpha = 1f - Mathf.Exp(-blendRate * udt);
            currentPose = Pose.Lerp(currentPose, target, alpha);
            ApplyPose(currentPose);

            if (!runner) return;

            UpdateScarves(udt, dirSign, inSandy);

            Color bodyTint = (runner.core && runner.core.Phased)
                ? new Color(0.78f, 0.36f, 1.0f, 0.62f)
                : Art.Ink;
            if (bodyParts != null)
                for (int i = 0; i < bodyParts.Length; i++)
                    if (bodyParts[i]) bodyParts[i].color = bodyTint;

            // Glowing Edgerunners 5-node dorsal cyber-spine
            if (spineLights != null)
            {
                for (int s = 0; s < spineLights.Length; s++)
                {
                    if (!spineLights[s]) continue;
                    if (inSandy)
                    {
                        float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 18f - s * 0.9f);
                        spineLights[s].color = Color.Lerp(Art.NeonPurple, Art.Signal, wave) * 1.75f;
                    }
                    else
                    {
                        spineLights[s].color = new Color(0.78f, 0.28f, 1f, 0.16f);
                    }
                }
            }

            // Held weapon sprite from fb1226-5-extra.png aligned cleanly along front forearm
            if (weaponRenderer && weaponAnchor && game.sprites && game.sprites.weapons != null && game.weapon < game.sprites.weapons.Length)
            {
                Sprite wSp = game.sprites.weapons[game.weapon];
                bool showW = wSp != null && !hideWeapon;
                weaponRenderer.enabled = showW;
                if (showW)
                {
                    weaponRenderer.sprite = wSp;
                    weaponRenderer.color = bodyTint;
                    weaponAnchor.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    weaponRenderer.flipX = game.weapon < 3;
                }
            }

            // 60-FPS full-silhouette Sandevistan chromatic clones
            TickSandevistanGhosts(udt, inSandy);
            bool spawnGhost = inSandy || isDashing || isVaulting || isWallKick || smoothVx > 11.4f;
            ghostTimer -= udt;
            if (spawnGhost && ghostTimer <= 0f)
            {
                Color col = inSandy
                    ? SandevistanSpectrum[sandyColorStep++ % SandevistanSpectrum.Length]
                    : new Color(0.76f, 0.26f, 1.0f, isDashing ? 0.56f : 0.36f);
                SpawnSpriteGhost(col, inSandy ? 1.0f : 0.72f);
                ghostTimer = inSandy ? 0.026f : 0.052f;
            }

            if (rimHalo)
            {
                float pulse = 0.32f + Mathf.Sin(Time.unscaledTime * (inSandy ? 14f : 3.2f)) * 0.05f;
                rimHalo.color = inSandy
                    ? Color.Lerp(Art.NeonPurple, Art.Signal, Mathf.PingPong(Time.unscaledTime * 5f, 1f)) * new Color(1, 1, 1, 0.68f)
                    : new Color(0.84f, 0.78f, 0.94f, pulse);
            }
        }
    }
}
