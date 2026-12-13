using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace KineticShadow.Escape
{
    /// <summary>
    /// 60-FPS Vector Silhouette Skeletal Animator tailored 1:1 to the Official MC Concept Art:
    /// - Exact proportions & multi-tone techwear silhouette from "MAIN CHARACTER CONCEPT & TURNAROUND":
    ///   angular hood + slanted glowing neon-purple visor slit, wrapped neck scarf + thick whipped scarf ribbon,
    ///   fitted cropped zip-hoodie with charcoal seams & 7 glowing purple Sandevistan spine vertebrae,
    ///   muscular arms with glowing purple cyber-bracer gauntlets + armored gloves,
    ///   baggy-athletic cargo jogger thighs + tapered calves with glowing purple shin struts + chunky high-top boots!
    /// - Silky 60-FPS exponential pose-blending matching Panel 01 (Side Profile Stance) & Panel 02 (Dynamic Forward Sprint),
    ///   plus Speed Vault, Power Slide, 360° Break-Fall Roll, Wall-Run/Kick, Ledge Mantle, Braking Skid,
    ///   Kinetic Dash, Density Drop, 3-Hit Melee, and additive mouse-tracked weapon aiming!
    /// </summary>
    public sealed class FluidKineticAnimator : MonoBehaviour
    {
        public readonly Transform[] bones = new Transform[8];
        public readonly float[] lengths = { 0.44f, 0.43f, 0.44f, 0.43f, 0.31f, 0.30f, 0.31f, 0.30f };

        struct Pose
        {
            public float pelvisX, pelvisY, pelvisRot;
            public float spineAngle, headAngle;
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

        Transform root, pelvis, spine, head;
        Transform hipL, kneeL, ankleL, hipR, kneeR, ankleR;
        Transform shoulderL, elbowL, shoulderR, elbowR, weaponAnchor, scarfAnchor;

        SpriteRenderer[] bodyParts;
        SpriteRenderer[] sandyGlowBoost; // Extra additive bloom highlights on visor, spine & bracers in Sandevistan!
        SpriteRenderer weaponRenderer, rimHalo, slashArc, enemyEye;
        Light2D rimLight;
        ParticleSystem footDust, waterSplash;

        // Bold sculpted single tattered scarf ribbon matching Panel 01 & Panel 02!
        LineRenderer scarfRibbon;
        readonly Vector2[] scarfPos = new Vector2[8];
        readonly Vector2[] scarfPrev = new Vector2[8];

        // Pooled 60-FPS full-silhouette Sandevistan chromatic clones (12 poses x 9 solid athletic silhouette parts!)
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
        float launchEnergy, launchAt=-1, counterAt=-1, recoilAt=-1;
        float impactWeight, chargeAt=-2;
        SpriteRenderer chargeLight;
        public void ChargeSpine()
        {
            chargeAt=Time.time;
            if (!game.ReducedFX) game.fx.Sparks(body.position+Vector2.down*.45f,Art.SafeGreen,5);
        }
        public void TakeOff(float joules)
        {
            launchEnergy=Mathf.InverseLerp(1300,10000,joules);
            launchAt=Time.time;
        }
        public void ReactToCounter(bool success)
        {
            if(success) counterAt=Time.time;
            else recoilAt=Time.time;
        }
        public void TouchDown(float joules)
        {
            impactWeight=Mathf.Clamp01(joules/7200);
        }
        float previousX, previousSupportX, acceleration, previousVelocity, clothTime;
        int footSide=-1;
        Vector2 plantedPoint, floorNormal;
        Transform plantedSupport;
        Rigidbody2D previousSupport;
        float gaitPhase, strideBlend, idleTime, actionTime, attackUntil, landCompress, landVel, peakFall;
        float smoothVx, smoothVy, vxVel, vyVel, slashFade, introSandyFlashUntil, recoilKick;
        bool wasAirborne, facingLeft;
        int strike, comboStep, lastStrideHalf = -1;
        Vector2 aim = Vector2.right;

        // Ground height of pelvis matching the 1.80m collider so boots touch the wet rooftop cleanly!
        const float StandPelvisY = -0.02f;

#if UNITY_EDITOR
        public Transform PlantedAnkle => !plantedSupport || footSide<0 || footSide!=lastStrideHalf || strideBlend<.99f ||
            Mathf.Repeat(gaitPhase,.5f)>.145f ? null : lastStrideHalf==0 ? ankleL : ankleR;
#endif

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

            bool isMC = runner != null;
            bool isHeavy = agent && agent.role == Role.Shield;
            bool isInterceptor = agent && agent.role == Role.Interceptor;
            bool isEnforcer = agent && !isInterceptor;
            float bulk = isHeavy ? 1.16f : (isEnforcer ? 1.06f : 1.0f);
            Color baseTint = isMC ? Color.white : Art.Ink;

            if (isMC)
            {
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.08f, 4.0f, 3.8f,
                    new Color(0.84f, 0.78f, 0.96f, 0.36f), 4);

                rimLight = Art.Node(transform, "RunnerRimLight", 0f, 0.35f).gameObject.AddComponent<Light2D>();
                rimLight.lightType = Light2D.LightType.Point;
                rimLight.pointLightOuterRadius = 5.4f;
                rimLight.pointLightInnerRadius = 1.2f;
                rimLight.color = new Color(0.82f, 0.56f, 1.0f, 1f);
                rimLight.intensity = 0.80f;
            }
            else if (agent)
            {
                Color eHalo = agent.role == Role.Chaser
                    ? new Color(1.0f, 0.28f, 0.44f, 0.34f)
                    : new Color(0.72f, 0.66f, 0.86f, 0.26f);
                rimHalo = Art.Shape(transform, art.glow, 0f, 0.06f, 3.5f, 3.3f, eHalo, 4);
            }

            var list = new System.Collections.Generic.List<SpriteRenderer>(18);
            int baseOrd = agent ? 6 : 9;
            // Notice: Art.cs uses height as PPU, so (scaleX = scaleY = targetWorldHeight) preserves exact muscular artwork proportions!
            SpriteRenderer Part(Transform parent, Sprite sp, float x, float y, float scaleW, float scaleH, int ordOff = 0, float ang = 0f)
            {
                var sr = Art.Shape(parent, sp, x, y, scaleW, scaleH, baseTint, baseOrd + ordOff, ang, game.unlit);
                list.Add(sr);
                return sr;
            }

            pelvis = Art.Node(root, "Pelvis", 0f, StandPelvisY);
            spine = Art.Node(pelvis, "Spine", 0f, 0.01f);

            // Muscular fitted techwear zip-hoodie torso (exact Panel 01/02 athletic proportions!)
            var torsoSr = Part(spine, isMC ? art.mcTorso : (isEnforcer ? art.armorTorso : art.torso),
                0f, 0f, 0.52f * bulk, 0.65f, 1);

            // Angular cyberpunk hood + wrapped scarf + slanted purple visor slit (exact Panel 01/02 head-to-body ratio!)
            head = Art.Node(spine, "Head", 0.03f, 0.55f);
            var headSr = Part(head, isMC ? art.mcHead : (isEnforcer ? art.enforcerHelmet : art.hood),
                0f, 0f, 0.45f * bulk, 0.45f * bulk, 3);

            if (!isMC)
            {
                enemyEye = Art.Shape(head, art.glow, 0.14f, 0.17f, 0.09f, 0.055f, Art.Signal, baseOrd + 5, 0f, game.unlit);
            }

            // Back Leg (L) — full athletic cargo-jogger thigh + tapered cyber-shin + chunky high-top boot!
            hipL = Art.Node(pelvis, "HipL", -0.04f, 0.01f);
            var thighLSr = Part(hipL, isMC ? art.mcThigh : art.thigh, 0f, 0f, 0.38f * bulk, 0.50f, -2);
            kneeL = Art.Node(hipL, "KneeL", 0f, -lengths[0]);
            var shinLSr = Part(kneeL, isMC ? art.mcShin : art.shin, 0f, 0f, 0.40f * bulk, 0.48f, -2);
            ankleL = Art.Node(kneeL, "AnkleL", 0f, -lengths[1]);
            var bootLSr = Part(ankleL, isMC ? art.mcBoot : art.boot, 0f, 0.02f, 0.20f * bulk, 0.17f, -2);

            // Front Leg (R)
            hipR = Art.Node(pelvis, "HipR", 0.04f, 0.01f);
            var thighRSr = Part(hipR, isMC ? art.mcThigh : art.thigh, 0f, 0f, 0.39f * bulk, 0.50f, 2);
            kneeR = Art.Node(hipR, "KneeR", 0f, -lengths[2]);
            var shinRSr = Part(kneeR, isMC ? art.mcShin : art.shin, 0f, 0f, 0.41f * bulk, 0.48f, 2);
            ankleR = Art.Node(kneeR, "AnkleR", 0f, -lengths[3]);
            var bootRSr = Part(ankleR, isMC ? art.mcBoot : art.boot, 0f, 0.02f, 0.20f * bulk, 0.17f, 2);

            // Back Arm (L) — muscular jacket sleeve + cyber-bracer forearm + armored glove!
            shoulderL = Art.Node(spine, "ShoulderL", -0.05f, 0.47f);
            var uArmLSr = Part(shoulderL, isMC ? art.mcUpperArm : art.upperArm, 0f, 0f, 0.30f * bulk, 0.36f, -3);
            elbowL = Art.Node(shoulderL, "ElbowL", 0f, -lengths[4]);
            var fArmLSr = Part(elbowL, isMC ? art.mcForearm : (isInterceptor ? art.bladeArm : art.forearm),
                0f, 0f, 0.30f * bulk, isInterceptor ? 0.46f : 0.35f, -3);

            // Front Arm (R) + Held Weapon Mount
            shoulderR = Art.Node(spine, "ShoulderR", 0.05f, 0.47f);
            var uArmRSr = Part(shoulderR, isMC ? art.mcUpperArm : art.upperArm, 0f, 0f, 0.31f * bulk, 0.36f, 3);
            elbowR = Art.Node(shoulderR, "ElbowR", 0f, -lengths[6]);
            var fArmRSr = Part(elbowR, isMC ? art.mcForearm : (isInterceptor ? art.bladeArm : art.forearm),
                0f, 0f, 0.31f * bulk, isInterceptor ? 0.46f : 0.35f, 3);

            bones[0] = hipL; bones[1] = kneeL; bones[2] = hipR; bones[3] = kneeR;
            bones[4] = shoulderL; bones[5] = elbowL; bones[6] = shoulderR; bones[7] = elbowR;

            bodyParts = list.ToArray();

            if (isMC)
            {
                chargeLight=Art.Shape(spine,art.glow,-.14f,.12f,.44f,.36f,Color.clear,baseOrd+5,0,game.unlit);
                // Tight crisp emissive accents (no foggy blur washing out the dark techwear silhouette!)
                sandyGlowBoost = new[]
                {
                    Art.Shape(head, art.glow, 0.14f, 0.19f, 0.14f, 0.06f, new Color(0.82f, 0.30f, 1f, 0.42f), baseOrd + 5, -18f, game.unlit),
                    Art.Shape(spine, art.glow, -0.14f, 0.29f, 0.11f, 0.42f, new Color(0.82f, 0.28f, 1f, 0.36f), baseOrd + 5, 0f, game.unlit),
                    Art.Shape(elbowR, art.glow, -0.02f, -0.14f, 0.08f, 0.16f, new Color(0.82f, 0.28f, 1f, 0.32f), baseOrd + 5, 0f, game.unlit),
                    Art.Shape(kneeR, art.glow, 0.02f, -0.31f, 0.07f, 0.15f, new Color(0.82f, 0.28f, 1f, 0.30f), baseOrd + 5, 0f, game.unlit)
                };

                // Real sliced weapon sprite from fb1226-5-extra.png held cleanly in front armored glove!
                weaponAnchor = Art.Node(elbowR, "WeaponMount", 0.01f, -0.27f);
                weaponRenderer = weaponAnchor.gameObject.AddComponent<SpriteRenderer>();
                weaponRenderer.color = new Color(0.05f, 0.05f, 0.08f, 1f);
                weaponRenderer.sortingOrder = baseOrd + 5;
                weaponAnchor.localScale = Vector3.one * 0.34f;
                if (game.unlit) weaponRenderer.sharedMaterial = game.unlit;

                // Bold tattered single scarf tail anchored cleanly at back of neck collar (matching Panel 01 & 02!)
                scarfAnchor = Art.Node(head, "ScarfCollar", -0.12f, 0.02f);
                InitScarfRibbon();

                // Neon-purple melee slash arc FX
                slashArc = Art.Shape(root, art.beam, 0.90f, 0.14f, 1.50f, 0.44f, Color.clear, 14, 18f);
                slashArc.enabled = false;

                ghostSources = new[]
                {
                    torsoSr.transform, headSr.transform,
                    thighLSr.transform, shinLSr.transform, bootLSr.transform,
                    thighRSr.transform, shinRSr.transform, bootRSr.transform,
                    uArmLSr.transform, fArmLSr.transform, uArmRSr.transform, fArmRSr.transform
                };
                InitSandevistanGhosts();
                InitFootParticles();
            }

            currentPose = EvalIdlePose(0f);
            ApplyPose(currentPose);
        }

        void InitScarfRibbon()
        {
            var go = Art.Node(transform, "MCScarfRibbon").gameObject;
            scarfRibbon = go.AddComponent<LineRenderer>();
            scarfRibbon.sharedMaterial = art.streak;
            scarfRibbon.positionCount = scarfPos.Length;
            scarfRibbon.useWorldSpace = true;

            // Sculpted wide tattered cloth taper matching Panel 01 & Panel 02!
            var curve = new AnimationCurve(
                new Keyframe(0.00f, 0.145f),
                new Keyframe(0.35f, 0.125f),
                new Keyframe(0.75f, 0.085f),
                new Keyframe(1.00f, 0.015f));
            scarfRibbon.widthCurve = curve;
            scarfRibbon.startColor = scarfRibbon.endColor = new Color(0.032f, 0.030f, 0.045f, 1f);
            scarfRibbon.sortingOrder = 8;
            scarfRibbon.numCapVertices = 2;

            Vector2 p = scarfAnchor.position;
            for (int i = 0; i < scarfPos.Length; i++)
            {
                scarfPos[i] = scarfPrev[i] = p - new Vector2(i * 0.11f, -0.02f * i);
                scarfRibbon.SetPosition(i, scarfPos[i]);
            }
        }

        void UpdateScarfRibbon(float dt, int dirSign, bool inSandy)
        {
            if (!scarfRibbon || !scarfAnchor) return;
            Vector2 anchor = scarfAnchor.position;
            if(dt<=0) return;
            float distance=Vector2.Distance(anchor,scarfPos[0]);
            if (distance>2)
                for(int i=0;i<scarfPos.Length;i++)
                    scarfPos[i]=scarfPrev[i]=anchor-Vector2.right*(dirSign*i*.115f);
            float elapsed=Mathf.Min(dt,.0667f);
            int steps=Mathf.Clamp(Mathf.CeilToInt(elapsed*90),1,6);
            float h=elapsed/steps;
            float drag=Mathf.Exp(-9*h);
            Vector2 velocity=body.linearVelocity;
            Vector2 wind=new Vector2(-dirSign*4-velocity.x*1.55f,-3.6f-velocity.y*.56f);
            Vector2 start=scarfPos[0];
            for(int step=1;step<=steps;step++)
            {
                clothTime+=h;
                scarfPos[0]=Vector2.Lerp(start,anchor,(float)step/steps);
                for(int i=1;i<scarfPos.Length;i++)
                {
                    Vector2 p=scarfPos[i];
                    float ripple=Mathf.Sin(clothTime*(inSandy ? 17 : 11)-i*.92f)*(2+smoothVx*.42f);
                    Vector2 next=p+(p-scarfPrev[i])*drag+(wind+Vector2.up*ripple)*(h*h);
                    scarfPrev[i]=p;
                    Vector2 offset=next-scarfPos[i-1];
                    if(offset.sqrMagnitude<.000001f) offset=Vector2.left*dirSign;
                    // Resist folding over the face as the anchor changes direction.
                    Vector2 flow=new Vector2(-dirSign,Mathf.Clamp(-velocity.y*.04f+.11f*ripple,-.72f,.72f));
                    float tension=Mathf.Clamp01(h*(6+smoothVx*.62f)*(1-i*.055f));
                    offset=Vector2.Lerp(offset,flow.normalized*.115f,tension);
                    scarfPos[i]=scarfPos[i-1]+offset.normalized*.115f;
                }
            }
            for (int i = 0; i < scarfPos.Length; i++) scarfRibbon.SetPosition(i, scarfPos[i]);

            bool phased = runner.core && runner.core.Phased;
            Color scBase = phased ? new Color(0.78f, 0.36f, 1f, 0.62f) : new Color(0.032f, 0.030f, 0.045f, 1f);
            scarfRibbon.startColor = scBase;
            scarfRibbon.endColor = inSandy ? Color.Lerp(scBase, Art.NeonPurple, 0.65f) : scBase;
        }

        void InitSandevistanGhosts()
        {
            // Uses solid alpha silhouette templates so Sandevistan clones render as pure luminous violet/magenta/crimson!
            Sprite[] shapes =
            {
                art.torso, art.hood,
                art.thigh, art.shin, art.boot,
                art.thigh, art.shin, art.boot,
                art.upperArm, art.forearm, art.upperArm, art.forearm
            };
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
            if (game.ReducedFX || game.reflex.Live || game.Editing || ghostSources == null || ghosts[ghostCursor].segs == null) return;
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
            float decay = game.reflex.Live || game.Editing || game.ReducedFX ? 32f : inSandy ? 2.1f : 5.0f;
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

        public void EmitSplash(int count) { if (waterSplash && game.rain && !game.ReducedFX) waterSplash.Emit(count); }

        public void Attack(Vector2 axis, int pose)
        {
            aim = axis.sqrMagnitude > 0.001f ? axis.normalized : Vector2.right;
            strike = pose;
            actionTime = 0f;
            attackUntil = Time.time + (pose == 0 ? 0.24f : 0.32f);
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
                        slashArc.transform.localPosition = new Vector3(dir * 0.90f, pose == 2 ? -0.35f : 0.14f, 0f);
                        slashArc.transform.localRotation = Quaternion.Euler(0f, 0f, dir * (pose == 2 ? -18f : (comboStep * 28f - 18f)));
                        slashArc.color = Color.Lerp(Art.NeonPurple, Art.NeonLavender, 0.4f) * 1.6f;
                    }
                }
            }
        }

        public void StopPose()
        {
            if (rimHalo) rimHalo.enabled = false;
            if (enemyEye) enemyEye.enabled = false;
            enabled = false;
        }

        // === EXACT CONCEPT-ART 60-FPS POSE EVALUATORS ===
        // Panel 01: Side Profile Stance (wide grounded parkour stance, relaxed arms, gentle breathing!)
        static Pose EvalIdlePose(float t)
        {
            float breathe = Mathf.Sin(t * 2.4f);
            return new Pose
            {
                pelvisY = StandPelvisY - 0.04f + breathe * 0.016f,
                spineAngle = -11f + breathe * 1.6f,
                headAngle = 10f - breathe * 1.2f,
                thighL = -22f, kneeL = -10f, footL = 16f,
                thighR = 26f, kneeR = -16f, footR = -4f,
                armL = -14f, elbowL = 22f,
                armR = 20f, elbowR = 28f
            };
        }

        // One complete running cycle. X and Y describe the ankle relative to
        // its hip and the collider centre respectively. Z is the sole angle.
        // Contact, compression, push-off, heel recovery, knee drive, reach.
        static readonly Vector3[] Stride = {
            new(.29f,-.794f,  3), new(-.08f,-.794f,  0), new(-.44f,-.726f,-33),
            new(-.64f,-.51f,-66), new(-.61f,-.32f,-85), new(-.46f,-.21f,-86),
            new(-.25f,-.22f,-70), new( .01f,-.28f,-46), new( .30f,-.27f,-22),
            new( .50f,-.375f, -5), new( .54f,-.57f,  7), new( .51f,-.69f, 10)
        };

        static Vector3 AnklePath(float phase)
        {
            float u = phase * Stride.Length;
            int i = Mathf.FloorToInt(u), count = Stride.Length;
            float t = u - i;
            Vector3 a = Stride[(i+count-1)%count], b = Stride[i%count];
            Vector3 c = Stride[(i+1)%count], d = Stride[(i+2)%count];
            return b + .5f*t*((c-a) + t*(2*a-5*b+4*c-d + t*(3*(b-c)+d-a)));
        }

        void SolveStride(float phase, float speed, float pelvisY,
            out float thigh, out float knee, out float foot)
        {
            Vector3 point = AnklePath(phase);
            float x = point.x * Mathf.Lerp(.45f,1f,speed);
            float y = Mathf.Lerp(-.794f, point.y, Mathf.Lerp(.43f,1f,speed));
            float down = pelvisY + .01f - y;
            SolveLeg(x,down,point.z*Mathf.Lerp(.62f,1f,speed),out thigh,out knee,out foot);
        }

        void SolveLeg(float x,float down,float angle,out float thigh,out float knee,out float foot)
        {
            float upper = lengths[0], lower = lengths[1];
            float cosine = (x*x+down*down-upper*upper-lower*lower)/(2*upper*lower);
            float flex = Mathf.Acos(Mathf.Clamp(cosine,-.98f,.998f));
            float offset = Mathf.Atan2(lower*Mathf.Sin(flex),upper+lower*Mathf.Cos(flex));
            thigh = (Mathf.Atan2(x,down)+offset)*Mathf.Rad2Deg;
            knee = -flex*Mathf.Rad2Deg;
            foot=angle-thigh-knee;
        }

        // Solve only the loaded part of each stride. The target follows the contact
        // surface in local space, so a moving deck never drags the leg behind it.
        void PlantFoot(ref Pose pose,bool striding,int direction)
        {
            float phase=Mathf.Repeat(gaitPhase,.5f);
            if (!striding || !runner.Grounded || body.gravityScale<=0 || phase>=.19f)
            {
                footSide=-1;
                return;
            }
            bool left=lastStrideHalf==0;
            float hip=pose.pelvisX+(left ? -.04f : .04f);
            Vector2 center=transform.position;
            if(footSide!=lastStrideHalf)
            {
                footSide=lastStrideHalf;
                float reach=(.29f-4.44f*phase)*Mathf.Lerp(.45f,1,Mathf.Clamp01(smoothVx/11.8f));
                var hit=Physics2D.Raycast(center+Vector2.right*(direction*(hip+reach)),Vector2.down,1.18f,1<<Layers.Ground);
                plantedSupport=hit && hit.normal.y>.48f ? hit.transform : null;
                if(!plantedSupport) return;
                plantedPoint=plantedSupport.InverseTransformPoint(hit.point);
                floorNormal=plantedSupport.InverseTransformDirection(hit.normal);
            }
            if(!plantedSupport) return;
            Vector2 normal=plantedSupport.TransformDirection(floorNormal);
            Vector2 point=(Vector2)plantedSupport.TransformPoint(plantedPoint)+normal*.085f;
            float x=Mathf.Clamp((point.x-center.x)*direction-hip,-.405f,.36f);
            float down=center.y+pose.pelvisY+landCompress+.01f-point.y;
            float weight=Mathf.SmoothStep(0,1,strideBlend)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.145f,.19f,phase)));
            float reachY=Mathf.Sqrt(Mathf.Max(.01f,.862f*.862f-x*x));
            float correction=Mathf.Clamp(down-reachY,0,.075f)*weight;
            pose.pelvisY-=correction;
            float slope=Mathf.Atan2(-direction*normal.x,normal.y)*Mathf.Rad2Deg;
            SolveLeg(x,Mathf.Max(.42f,down-correction),slope,out float thigh,out float knee,out float foot);
            if(left)
            {
                pose.thighL=Mathf.LerpAngle(pose.thighL,thigh,weight);
                pose.kneeL=Mathf.LerpAngle(pose.kneeL,knee,weight);
                pose.footL=Mathf.LerpAngle(pose.footL,foot,weight);
            }
            else
            {
                pose.thighR=Mathf.LerpAngle(pose.thighR,thigh,weight);
                pose.kneeR=Mathf.LerpAngle(pose.kneeR,knee,weight);
                pose.footR=Mathf.LerpAngle(pose.footR,foot,weight);
            }
        }

        Pose EvalSprintPose(float phase, float speed)
        {
            float cycle = 2*Mathf.PI*phase;
            float load = Mathf.Cos(2*cycle-1.0f);
            float lean = Mathf.Lerp(7,24,speed)+Mathf.Clamp(acceleration*.27f,-8,10);
            float swing = Mathf.Sin(cycle+.42f);
            float reach = Mathf.Lerp(30,59,speed)*swing;
            // Let the shoulders lead the arm swing and the wrists trail it.
            float pump = Mathf.Sin(cycle-.06f);
            shoulderL.localPosition = new Vector3(-.05f+.037f*speed*swing,.47f+.012f*pump,0);
            shoulderR.localPosition = new Vector3(.05f-.037f*speed*swing,.47f-.012f*pump,0);
            Pose p = new Pose {
                pelvisY = -.046f - load*Mathf.Lerp(.018f,.047f,speed),
                spineAngle = -lean-2.4f*load,
                headAngle = lean*.78f+1.6f*load,
                armL = lean-31+reach, armR = lean-31-reach,
                elbowL = 85+17*pump, elbowR = 85-17*pump
            };
            SolveStride(phase,speed,p.pelvisY+landCompress,out p.thighL,out p.kneeL,out p.footL);
            SolveStride(phase+.5f,speed,p.pelvisY+landCompress,out p.thighR,out p.kneeR,out p.footR);
            return p;
        }

        static Pose EvalBrakePose()
        {
            return new Pose
            {
                pelvisY = StandPelvisY - 0.12f,
                spineAngle = 14f,
                headAngle = -10f,
                thighL = -16f, kneeL = -44f, footL = 24f,
                thighR = 46f, kneeR = -18f, footR = 14f,
                armL = -34f, elbowL = 52f,
                armR = 48f, elbowR = 62f
            };
        }

        static Pose EvalAirPose(float vy, float vx)
        {
            float rise01 = Mathf.InverseLerp(-10f, 11f, vy);
            float apex01 = 1f - Mathf.Clamp01(Mathf.Abs(vy) / 5.5f);
            return new Pose
            {
                pelvisY = StandPelvisY + 0.04f,
                spineAngle = Mathf.Lerp(-12f, -28f, rise01) - apex01 * 10f,
                headAngle = 16f,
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
            float sweep = Mathf.Sin(u * Mathf.PI);
            return new Pose
            {
                pelvisY = StandPelvisY + 0.06f + sweep * 0.14f,
                pelvisRot = -sweep * 26f,
                spineAngle = -38f - sweep * 24f,
                headAngle = 32f,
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
                pelvisY = -0.56f,
                spineAngle = 42f + spd * 10f,
                headAngle = -34f,
                thighL = 28f, kneeL = -124f, footL = -12f,
                thighR = 88f, kneeR = -12f, footR = 24f,
                armL = -54f, elbowL = 26f,
                armR = 46f, elbowR = 54f
            };
        }

        static Pose EvalCrouchPose(float t)
        {
            return new Pose
            {
                pelvisY = -0.42f + Mathf.Sin(t * 3f) * 0.012f,
                spineAngle = -42f,
                headAngle = 34f,
                thighL = 42f, kneeL = -116f, footL = 44f,
                thighR = 72f, kneeR = -100f, footR = 28f,
                armL = -24f, elbowL = 62f,
                armR = 38f, elbowR = 64f
            };
        }

        static Pose EvalRollPose(float u)
        {
            float tuck = Mathf.Sin(u * Mathf.PI);
            return new Pose
            {
                pelvisY = Mathf.Lerp(-0.34f, -0.46f, tuck),
                pelvisRot = -u * 360f,
                spineAngle = -44f * tuck - 18f,
                headAngle = -28f * tuck,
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
                thighL = Mathf.Lerp(-52f, 24f, u), kneeL = Mathf.Lerp(-16f, -72f, u), footL = -24f,
                thighR = Mathf.Lerp(64f, 48f, u), kneeR = Mathf.Lerp(-92f, -44f, u), footR = 16f,
                armL = Mathf.Lerp(-44f, 64f, u), elbowL = 45f,
                armR = Mathf.Lerp(78f, -22f, u), elbowR = 54f
            };
        }

        static Pose EvalMantlePose(float u)
        {
            return new Pose
            {
                pelvisY = Mathf.Lerp(-0.34f, StandPelvisY + 0.05f, u),
                spineAngle = Mathf.Lerp(-16f, -34f, Mathf.Sin(u * Mathf.PI)),
                headAngle = 22f,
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
                thighL = 78f, kneeL = -124f, footL = -16f,
                thighR = 86f, kneeR = -128f, footR = -16f,
                armL = 44f, elbowL = 96f,
                armR = 52f, elbowR = 102f
            };
        }

        static Pose EvalMeleePose(int style, int combo, float u)
        {
            float snap = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI);
            if (style == 2)
            {
                return new Pose
                {
                    pelvisY = -0.54f, spineAngle = 36f, headAngle = -24f,
                    thighL = 18f, kneeL = -120f, footL = 0f,
                    thighR = 96f * snap + 22f, kneeR = -8f, footR = 18f,
                    armL = -64f, elbowL = 20f, armR = 54f, elbowR = 56f
                };
            }
            if (style == 3 || combo == 1)
            {
                return new Pose
                {
                    pelvisY = StandPelvisY + 0.08f, spineAngle = 26f * snap - 10f, headAngle = -10f,
                    thighL = -34f, kneeL = -62f, footL = -18f,
                    thighR = 108f * snap + 16f, kneeR = -12f, footR = 24f,
                    armL = -58f, elbowL = 42f, armR = 38f, elbowR = 88f
                };
            }
            return new Pose
            {
                pelvisY = StandPelvisY - 0.08f, spineAngle = -26f - snap * 12f, headAngle = 22f,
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
            if (runner && (game.Editing || game.reflex.Live || game.ReducedFX))
                TickSandevistanGhosts(EscapeGame.RealStep,false);
            if (game.Editing || game.LessonPaused || game.ReadingWarning ||
                game.Active && Time.deltaTime<=0) return;

            bool settling=runner && (game.Ending || game.EndProgress>=1);
            if (settling)
            {
                float u=Mathf.Clamp01(game.EndProgress*1.7f);
                root.localPosition=Vector3.down*(game.FinishDrop*u*u);
            }
            bool inSandy = !settling && ((game.clock && game.clock.Slow) || Time.unscaledTime < introSandyFlashUntil);
            float udt = game.Playing && !game.Ending ? Time.deltaTime : EscapeGame.RealStep;
            float dt = agent ? udt * (game.clock ? game.clock.WorldTimeScale : 1f) : udt;

            var support=runner ? runner.Support : null;
            float px=body ? body.transform.position.x : 0;
            float sx=support ? support.transform.position.x : 0;
            float travel=Mathf.Abs((px-previousX)-(support==previousSupport ? sx-previousSupportX : 0));
            previousSupport=support;
            previousSupportX=sx;
            previousX=px;
            float rawVx = body && !settling ? Mathf.Abs(body.linearVelocity.x-(support ? support.linearVelocity.x : 0)) : 0f;
            float rawVy = body && !settling ? body.linearVelocity.y : 0f;
            smoothVx = Mathf.SmoothDamp(smoothVx, rawVx, ref vxVel, 0.045f, 140f, udt);
            smoothVy = Mathf.SmoothDamp(smoothVy, rawVy, ref vyVel, 0.045f, 140f, udt);
            recoilKick = Mathf.MoveTowards(recoilKick, 0f, udt * 6.5f);

            int dirSign = runner ? runner.Facing : (facingLeft ? -1 : 1);
            if (agent && body && Mathf.Abs(body.linearVelocity.x) > 0.35f)
            {
                facingLeft = body.linearVelocity.x < 0f;
                dirSign = facingLeft ? -1 : 1;
            }
            float forward=body ? body.linearVelocity.x*dirSign : 0;
            if (dt>0)
            {
                float change=Mathf.Clamp((forward-previousVelocity)/dt,-42,42);
                acceleration=Mathf.Lerp(acceleration,change,1-Mathf.Exp(-dt*12));
                previousVelocity=forward;
            }
            if (root.localScale.x!=dirSign)
            {
                footSide=lastStrideHalf=-1;
                strideBlend=0;
            }
            root.localScale = new Vector3(dirSign, 1f, 1f);

            if (airborne)
            {
                if (!wasAirborne && rawVy > 3.5f && runner)
                {
                    if (footDust) footDust.Emit(5);
                    if (waterSplash && game.rain && !game.ReducedFX) waterSplash.Emit(6);
                }
                peakFall = Mathf.Max(peakFall, -rawVy);
            }
            else if (wasAirborne)
            {
                float f = Mathf.Max(impactWeight,Mathf.Clamp01(peakFall*peakFall/225f));
                impactWeight=0;
                landCompress = -Mathf.Lerp(.035f,.205f,f);
                if (runner)
                {
                    if (footDust) footDust.Emit(game.ReducedFX ? 2 : Mathf.RoundToInt(Mathf.Lerp(3, 15, f)));
                    if (waterSplash && game.rain && !game.ReducedFX) waterSplash.Emit(Mathf.RoundToInt(Mathf.Lerp(5, 14, f)));
                    // The physics contact plays the landing sound once.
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
                    slashArc.transform.localScale = new Vector3(1.50f * stretch, 0.44f * slashFade, 1f);
                }
            }

            idleTime += dt;
            actionTime += dt;

            float speed01 = Mathf.Clamp01(smoothVx / 11.8f);
            bool striding = false;
            Pose target;
            float blendRate = 22f;
            bool attacking = Time.time < attackUntil;
            bool anchored = runner && runner.core && runner.core.Anchored;
            var motion = runner ? runner.Motion : KineticRunner.Move.Idle;
            bool isDashing = runner && motion == KineticRunner.Move.Dash;
            bool isVaulting = runner && motion == KineticRunner.Move.Vault;
            bool isMantling = runner && motion == KineticRunner.Move.Mantle;
            bool isWallKick = runner && motion == KineticRunner.Move.WallKick;
            bool isSliding = (runner && motion == KineticRunner.Move.Slide) || (low && smoothVx > 2.2f);
            bool braking = runner && !airborne && !low && (Mathf.Abs(runner.MoveInput)<.08f || forward<-.2f) && smoothVx>2.1f;
            bool hideWeapon = false;

            if (settling)
            {
                float u=Mathf.Clamp01(game.EndProgress*1.7f);
                target=game.FinishDrop>.5f && u<.94f ? EvalAirPose(-9*u,0) : EvalIdlePose(idleTime);
                if (game.FinishDrop>.5f)
                {
                    float absorb=Mathf.Clamp01(1f-Mathf.Abs(game.EndProgress-.60f)*9);
                    target.pelvisY-=.105f*absorb;
                    target.kneeL-=24*absorb;
                    target.kneeR-=24*absorb;
                    target.thighL+=12*absorb;
                    target.thighR+=12*absorb;
                }
                blendRate=14f;
                hideWeapon=true;
            }
            else if (anchored) { target = EvalAnchorDropPose(); blendRate = 26f; hideWeapon = true; }
            else if (rolling) { target = EvalRollPose(Mathf.Clamp01(runner ? runner.MoveElapsed / 0.42f : actionTime * 2.4f)); blendRate = 38f; hideWeapon = true; }
            else if (runner && Time.time-recoilAt<.32f)
            {
                float u=Mathf.Clamp01((Time.time-recoilAt)/.32f);
                target=EvalBrakePose();
                target.spineAngle=37-47*u;
                target.headAngle=13-25*u;
                target.pelvisY=-.12f*Mathf.Sin(u*Mathf.PI);
                target.armL=-78+90*u;
                target.armR=61-45*u;
                target.thighR=55-34*u;
                blendRate=29;
                hideWeapon=true;
            }
            else if (runner && Time.time-counterAt<.31f)
            {
                float u=Mathf.Clamp01((Time.time-counterAt)/.31f);
                target=EvalMeleePose(1,0,u);
                float press=Mathf.Sin(Mathf.PI*Mathf.Sqrt(u));
                target.spineAngle=-28+16*press;
                target.pelvisY=-.12f*press;
                target.thighL=-23;
                target.thighR=43;
                target.kneeR=-41;
                target.armR=60+17*press;
                target.elbowR=56-46*press;
                blendRate=36;
                hideWeapon=true;
            }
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
                if (runner && Time.frameCount % 3 == 0) { if (footDust) footDust.Emit(1); if (waterSplash && game.rain && !game.ReducedFX) waterSplash.Emit(2); }
            }
            else if (low) { target = EvalCrouchPose(idleTime); blendRate = 22f; }
            else if (airborne)
            {
                target=EvalAirPose(smoothVy,smoothVx);
                if(runner)
                {
                    float gravity=Mathf.InverseLerp(7.85f,12.26f,-Physics2D.gravity.y);
                    float apex=1-Mathf.Clamp01(Mathf.Abs(smoothVy)/5f);
                    target.kneeR-=apex*(1-gravity)*17;
                    target.spineAngle+=gravity*Mathf.InverseLerp(0,13,-smoothVy)*12;
                    float push=runner.InFlight ? Mathf.Clamp01(1-(Time.time-launchAt)/.38f) : 0;
                    target.kneeL+=push*Mathf.Lerp(-6,74,launchEnergy);
                    target.armL-=push*launchEnergy*33;
                    target.spineAngle+=push*Mathf.Lerp(23,-9,launchEnergy);
                    target.thighR+=push*launchEnergy*12;
                    // Fold into a queued takeoff and extend after leaving the floor.
                    if(!runner.InFlight && smoothVy>3 && !rolling)
                    {
                        float drive=Mathf.Clamp01((smoothVy-3)/9);
                        target.kneeL+=drive*39;
                        target.armR+=drive*14;
                    }
                }
                blendRate=21;
            }
            else if (braking)
            {
                target = EvalBrakePose();
                blendRate = 22f;
                if (footDust && Time.frameCount % 3 == 0) footDust.Emit(1);
            }
            else if (smoothVx > .38f)
            {
                striding = true;
                // During the first twelfth of a cycle the stance ankle travels 0.37 m.
                float stride=4.44f*Mathf.Lerp(.45f,1f,speed01);
                // Re-enter with the forward leg already leading. Resetting to
                // the same foot after every jump caused a visible leg swap.
                if (lastStrideHalf<0)
                    gaitPhase=Mathf.DeltaAngle(currentPose.thighR,currentPose.thighL)>=0 ? 0 : .5f;
                else if (travel<1.5f) gaitPhase=Mathf.Repeat(gaitPhase+travel/stride,1f);
                int contact = gaitPhase < .5f ? 0 : 1;
                if (lastStrideHalf>=0 && contact!=lastStrideHalf && smoothVx>2f && runner &&
                    runner.Grounded && body.gravityScale>0 && game.Active && dt>0)
                {
                    if (footDust && !game.ReducedFX) footDust.Emit(2);
                    if (waterSplash && game.rain && !game.ReducedFX) waterSplash.Emit(3);
                    game.audioFx.PlayStep();
                }
                lastStrideHalf = contact;
                target = EvalSprintPose(gaitPhase,speed01);
                blendRate = 26f;
            }
            else { target = EvalIdlePose(idleTime); blendRate = 16f; }

            // Additive upper-body aiming ONLY when firing or aiming in Sandevistan so natural Panel 01/02 arm swing shines!
            bool aimWeaponArm = runner && !hideWeapon && game.Active && ((attacking && strike == 0) || inSandy);
            if (aimWeaponArm)
            {
                Vector2 localAim = new Vector2(Mathf.Abs(aim.x), aim.y);
                float aimDeg = Mathf.Atan2(localAim.y, Mathf.Max(0.15f, localAim.x)) * Mathf.Rad2Deg;
                float clampedAim = Mathf.Clamp(aimDeg, -55f, 65f);
                target.armR = 90f + clampedAim - target.spineAngle + recoilKick * 24f;
                target.elbowR = 14f + recoilKick * 18f;
            }

            if (!settling && !striding && !airborne && !rolling && !wall && !low)
            {
                // Bend both knees on contact, then return to the gait phase driven by travel.
                float bend = Mathf.Clamp01(-landCompress/.19f);
                target.kneeL -= bend*22;
                target.kneeR -= bend*22;
                target.thighL += bend*11;
                target.thighR += bend*11;
                target.spineAngle -= speed01*3f + bend*6f;
            }
            if(runner && runner.JumpQueued && runner.Grounded && !low && !settling)
            {
                target.pelvisY-=.07f;
                target.spineAngle-=8;
                target.armL-=15;
                target.armR-=15;
            }
            float alpha = 1f - Mathf.Exp(-blendRate * udt);
            // Blend into the cycle, then follow the solved foot path without lag.
            strideBlend = striding ? Mathf.Min(1f,strideBlend + dt*9f) : 0;
            if (!striding)
            {
                lastStrideHalf = -1;
                shoulderL.localPosition=Vector3.Lerp(shoulderL.localPosition,new Vector3(-.05f,.47f,0),alpha);
                shoulderR.localPosition=Vector3.Lerp(shoulderR.localPosition,new Vector3(.05f,.47f,0),alpha);
            }
            currentPose = Pose.Lerp(currentPose, target, Mathf.Lerp(alpha,1f,strideBlend));
            if(runner) PlantFoot(ref currentPose,striding,dirSign);
            ApplyPose(currentPose);

            if (!runner) return;

            UpdateScarfRibbon(udt, dirSign, inSandy);
            float charge=Mathf.Clamp01((Time.time-chargeAt)/.38f);
            chargeLight.enabled=charge<1 && !game.reflex.Live;
            if(chargeLight.enabled)
            {
                chargeLight.transform.localPosition=new Vector3(-.14f,.06f+.42f*charge,0);
                Color tint=Art.SafeGreen;
                tint.a=game.ReducedFX ? .45f : Mathf.Sin(charge*Mathf.PI);
                chargeLight.color=tint;
            }

            // Multi-tone MC parts stay Color.white normally so charcoal seams & glowing neon-purple cybernetics pop!
            Color bodyTint = (runner.core && runner.core.Phased)
                ? new Color(0.84f, 0.52f, 1.0f, 0.58f)
                : Color.white;
            if (bodyParts != null)
                for (int i = 0; i < bodyParts.Length; i++)
                    if (bodyParts[i]) bodyParts[i].color = bodyTint;

            // Flare glowing purple visor, dorsal spine & cyber-bracer bloom halos cleanly during Sandevistan!
            if (sandyGlowBoost != null)
            {
                float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (inSandy ? 16f : 3.2f));
                Color gCol = inSandy
                    ? Color.Lerp(Art.NeonPurple, Art.Signal, wave * 0.45f) * new Color(1.25f, 1.25f, 1.25f, 0.65f)
                    : new Color(0.80f, 0.28f, 1f, 0.14f + wave * 0.10f);
                for (int i = 0; i < sandyGlowBoost.Length; i++)
                    if (sandyGlowBoost[i]) sandyGlowBoost[i].color = gCol;
            }

            // Show held weapon cleanly when firing or in Sandevistan (keeps Panel 01 & Panel 02 silhouette uncluttered while sprinting!)
            if (weaponRenderer && weaponAnchor && game.sprites && game.sprites.weapons != null && game.weapon < game.sprites.weapons.Length)
            {
                Sprite wSp = game.sprites.weapons[game.weapon];
                bool showW = wSp != null && aimWeaponArm;
                weaponRenderer.enabled = showW;
                if (showW)
                {
                    weaponRenderer.sprite = wSp;
                    weaponRenderer.color = (runner.core && runner.core.Phased) ? bodyTint : new Color(0.05f, 0.05f, 0.08f, 1f);
                    weaponAnchor.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    weaponRenderer.flipX = game.weapon < 3;
                }
            }

            if(!game.reflex.Live && !game.ReducedFX) TickSandevistanGhosts(udt, inSandy);
            bool spawnGhost = !settling && (inSandy || isDashing || isVaulting || isWallKick || smoothVx > 17f);
            ghostTimer -= udt;
            if (spawnGhost && !game.ReducedFX && !game.reflex.Live && ghostTimer <= 0f)
            {
                Color col = inSandy
                    ? SandevistanSpectrum[sandyColorStep++ % SandevistanSpectrum.Length]
                    : new Color(0.76f, 0.26f, 1.0f, isDashing ? 0.56f : 0.36f);
                SpawnSpriteGhost(col, inSandy ? 1.0f : 0.72f);
                ghostTimer = inSandy ? 0.058f : 0.083f;
            }

            if (rimHalo)
            {
                float pulse = game.reflex.Live || game.ReducedFX ? .52f : .44f+Mathf.Sin(clothTime*3.2f)*.04f;
                rimHalo.color = inSandy && !game.ReducedFX && !game.reflex.Live
                    ? Color.Lerp(Art.NeonPurple, Art.Signal, Mathf.PingPong(Time.unscaledTime * 5f, 1f)) * new Color(1, 1, 1, 0.68f)
                    : new Color(0.84f, 0.78f, 0.94f, pulse);
            }
        }
    }
}
