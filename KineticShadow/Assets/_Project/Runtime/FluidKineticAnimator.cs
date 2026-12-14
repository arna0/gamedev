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
        bool leftLeads;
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

        public Vector2 GrappleHandPosition => elbowR
            ? (Vector2)elbowR.TransformPoint(new Vector3(0.01f, -0.28f, 0f))
            : (Vector2)transform.position;

#if UNITY_EDITOR
        public Transform PlantedAnkle => !plantedSupport || footSide<0 || footSide!=lastStrideHalf || strideBlend<.99f ||
            Mathf.Repeat(gaitPhase,.5f)>ContactEnd ? null : lastStrideHalf==0 ? ankleL : ankleR;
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

        Pose EvalIdlePose(float t)
        {
            float breathe = Mathf.Sin(t * 2.4f);
            if (runner)
            {
                // Stagger the feet, shift weight over the lead knee and keep the
                // hands clear of the visor. Only the rib cage rises on an inhale.
                Pose ready=new Pose {
                    pelvisX=.025f, pelvisY=-.108f+.008f*breathe,
                    spineAngle=-18+1.3f*breathe, headAngle=14-breathe,
                    armL=46-2*breathe, elbowL=81+3*breathe,
                    armR=7+breathe, elbowR=113-2*breathe
                };
                SetStance(ref ready);
                return ready;
            }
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
            new(.27f,-.794f,   1), new(-.13f,-.794f,  0), new(-.49f,-.690f,-38),
            new(-.72f,-.435f,-63), new(-.71f,-.185f,-82), new(-.52f,-.085f,-94),
            new(-.26f,-.102f,-82), new( .045f,-.191f,-56), new(.30f,-.215f,-29),
            new( .57f,-.302f, -9), new( .68f,-.505f,  6), new(.555f,-.677f,  9)
        };

        // Short forefoot loading, extension behind the hip, then heel recovery.
        // Keep the ankle below the pelvis as the knee passes the standing leg.
        static readonly Vector3[] RunnerStride = {
            new(.27f,-.802f,  0), new(-.13f,-.802f,  0), new(-.48f,-.696f,-32),
            new(-.67f,-.550f,-54), new(-.67f,-.398f,-69), new(-.54f,-.292f,-79),
            new(-.34f,-.278f,-77), new(-.14f,-.320f,-65), new( .04f,-.354f,-44),
            new( .27f,-.406f,-23), new( .49f,-.530f, -5), new( .54f,-.684f,  5)
        };

        static Vector3 AnklePath(float phase, Vector3[] path)
        {
            float u = phase * path.Length;
            int i = Mathf.FloorToInt(u), count = path.Length;
            float t = u - i;
            Vector3 a = path[(i+count-1)%count], b = path[i%count];
            Vector3 c = path[(i+1)%count], d = path[(i+2)%count];
            return b + .5f*t*((c-a) + t*(2*a-5*b+4*c-d + t*(3*(b-c)+d-a)));
        }

        // Walking has a long supporting phase. In a sprint both feet can be
        // clear of the roof. Use displacement for both so changing pace is seamless.
        static float RunBlend(float speed) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(.20f,.53f,speed));
        static float StrideScale(float speed) => Mathf.Lerp(.295f,1f,speed);
        float ContactEnd
        {
            get
            {
                float speed=Mathf.Clamp01(smoothVx/11.8f);
                // Release before the stance leg runs out of reach, even at a jog.
                return Mathf.Min(.40f,.67f/(4.8f*StrideScale(speed)));
            }
        }

        void SolveStride(float phase, float speed, float pelvisY,
            out float thigh, out float knee, out float foot)
        {
            Vector3 point = AnklePath(phase,runner ? RunnerStride : Stride);
            float x = point.x * StrideScale(speed);
            float y = Mathf.Lerp(-.794f, point.y, Mathf.Lerp(.13f,1f,speed));
            float blend=RunBlend(speed);
            if (blend<1)
            {
                float walk=Mathf.Repeat(phase,1);
                float release=runner ? ContactEnd : .4f;
                float swing=Mathf.InverseLerp(release,1,walk);
                float toeOff=Mathf.Sin(swing*Mathf.PI);
                float step=walk<release ? .29f-walk*4.8f*StrideScale(speed) : Mathf.SmoothStep(-.36f,.29f,swing);
                x=Mathf.Lerp(step,x,blend);
                y=Mathf.Lerp(-.802f+.14f*toeOff,y,blend);
                point.z=Mathf.Lerp(-34*toeOff+14*swing,point.z,blend);
            }
            float down = pelvisY + .01f - y;
            if(runner)
            {
                // During a deep landing the recovering foot follows the hips.
                // Avoid a singular knee fold when the ankle crosses the hip.
                down=Mathf.Max(down,Mathf.Sqrt(Mathf.Max(0,.224f*.224f-x*x)));
            }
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

        void SetStance(ref Pose p)
        {
            float down=.805f+p.pelvisY+landCompress;
            SolveLeg(-.315f-p.pelvisX,down,0,out p.thighL,out p.kneeL,out p.footL);
            SolveLeg( .280f-p.pelvisX,down,0,out p.thighR,out p.kneeR,out p.footR);
        }

        // Interpolating two safe poses can still send the toe beneath the floor.
        // Fold the free leg as needed, leaving the loaded ankle to PlantFoot.
        void ClearFloor(float height,ref float thigh,ref float knee,ref float foot)
        {
            float upper=thigh*Mathf.Deg2Rad, lower=(thigh+knee)*Mathf.Deg2Rad;
            float angle=thigh+knee+foot;
            float tilt=angle*Mathf.Deg2Rad;
            float projection=Mathf.Sin(tilt);
            float sole=.105f*Mathf.Cos(tilt)+(projection<0 ? -.19f : .064f)*projection;
            float down=height-sole;
            if(lengths[0]*Mathf.Cos(upper)+lengths[1]*Mathf.Cos(lower)<=down) return;
            float x=lengths[0]*Mathf.Sin(upper)+lengths[1]*Mathf.Sin(lower);
            SolveLeg(x,Mathf.Max(.06f,down),angle,out thigh,out knee,out foot);
        }

        // Solve only the loaded part of each stride. The target follows the contact
        // surface in local space, so a moving deck never drags the leg behind it.
        void PlantFoot(ref Pose pose,bool striding,int direction)
        {
            float phase=Mathf.Repeat(gaitPhase,.5f);
            if (!striding || !runner.Grounded || body.gravityScale<=0 || phase>=ContactEnd+.045f)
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
                float speed=Mathf.Clamp01(smoothVx/11.8f);
                float reach=Mathf.Lerp(.29f,.27f*StrideScale(speed),RunBlend(speed))-4.8f*phase*StrideScale(speed);
                var hit=Physics2D.Raycast(center+Vector2.right*(direction*(hip+reach)),Vector2.down,1.18f,1<<Layers.Ground);
                plantedSupport=hit && hit.normal.y>.48f ? hit.transform : null;
                if(!plantedSupport) return;
                if (game.Active && smoothVx>2 && strideBlend>.5f)
                    game.fx.FootContact(hit.point,body.linearVelocity,.3f);
                plantedPoint=plantedSupport.InverseTransformPoint(hit.point);
                floorNormal=plantedSupport.InverseTransformDirection(hit.normal);
            }
            if(!plantedSupport) return;
            Vector2 normal=plantedSupport.TransformDirection(floorNormal);
            Vector2 point=(Vector2)plantedSupport.TransformPoint(plantedPoint)+normal*.105f;
            float x=Mathf.Clamp((point.x-center.x)*direction-hip,-.50f,.36f);
            float down=center.y+pose.pelvisY+landCompress+.01f-point.y;
            float weight=Mathf.SmoothStep(0,1,strideBlend)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(ContactEnd,ContactEnd+.045f,phase)));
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
            if(runner) return EvalRunnerStride(phase,speed);
            // Drive the opposite elbow as the thigh comes up. The shoulder
            // leads the forearm and the head stays level over the supporting leg.
            float cycle=2*Mathf.PI*phase;
            float load=Mathf.Cos(2*cycle-.86f);
            float drive=Mathf.Clamp(acceleration/28f,-.55f,1);
            float lean=6+15*speed+14*drive;
            float swing=Mathf.Cos(cycle-1.17f);
            float wrist=Mathf.Cos(cycle-1.52f);
            float reach=Mathf.Lerp(22,58,speed)*swing;
            float twist=.074f*speed*Mathf.Cos(cycle-1.02f);
            shoulderL.localPosition=new Vector3(-.05f+twist,.47f+.023f*swing,0);
            shoulderR.localPosition=new Vector3(.05f-twist,.47f-.023f*swing,0);
            float shock=Mathf.Clamp01(-landCompress/.18f);
            Pose p=new Pose {
                pelvisX=.035f*drive-.022f*load,
                pelvisY=-.042f-load*Mathf.Lerp(.011f,.061f,speed),
                spineAngle=-lean-3.6f*load-shock*19,
                headAngle=lean*.78f+3.2f*load+shock*11,
                armL=lean-21+reach, armR=lean-21-reach,
                elbowL=80+22*wrist, elbowR=80-22*wrist
            };
            // The shoulders counter-rotate against the hips. At a walk the
            // hand hangs below the elbow, folding up only as Mara accelerates.
            float run=RunBlend(speed);
            p.elbowL=Mathf.Lerp(23+8*wrist,p.elbowL,run);
            p.elbowR=Mathf.Lerp(23-8*wrist,p.elbowR,run);
            p.spineAngle+=4*(1-run);
            p.pelvisY+=.036f*(1-run);
            p.pelvisY-=.052f*Mathf.Max(0,drive);
            p.headAngle-=2*Mathf.Sin(2*cycle-.5f);
            SolveStride(phase,speed,p.pelvisY+landCompress,out p.thighL,out p.kneeL,out p.footL);
            SolveStride(phase+.5f,speed,p.pelvisY+landCompress,out p.thighR,out p.kneeR,out p.footR);
            return p;
        }

        Pose EvalRunnerStride(float phase,float speed)
        {
            float cycle=2*Mathf.PI*phase;
            float run=RunBlend(speed);
            float drive=Mathf.Clamp(acceleration/36,-.35f,1);
            float shock=Mathf.Clamp01(-landCompress/.18f);
            // Compress shortly after contact. The visor stays on the horizon
            // while the chest pitches into the first two accelerating steps.
            float load=Mathf.Cos(2*cycle-.94f);
            float lean=16+10*speed+13*drive+2*load+12*shock;
            float swing=Mathf.Cos(cycle-1.80f);
            float fold=Mathf.Cos(cycle-2.08f);
            float twist=(.027f+.042f*speed)*swing;
            shoulderL.localPosition=new Vector3(-.05f+twist,.47f+.014f*swing,0);
            shoulderR.localPosition=new Vector3(.05f-twist,.47f-.014f*swing,0);
            // A compact high guard at low speed opens into opposing elbow drives.
            // Express arm angles relative to vertical, independent of chest lean.
            float center=Mathf.Lerp(1,-16,run);
            float reach=Mathf.Lerp(14,46,speed)*swing;
            float bend=Mathf.Lerp(102,91,run);
            Pose p=new Pose {
                pelvisX=.03f*drive-.012f*load,
                pelvisY=-.105f+.032f*run-load*Mathf.Lerp(.011f,.035f,speed)-.04f*Mathf.Max(0,drive),
                spineAngle=-lean, headAngle=lean-4-3*shock-1.2f*Mathf.Sin(2*cycle),
                armL=lean+center+reach, armR=lean+center-reach,
                elbowL=bend+16*fold, elbowR=bend-16*fold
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

        Pose EvalAirPose(float vy, float vx)
        {
            // A long trailing leg leaves the ground, then folds under the hip.
            // Open the legs and spread both hands on descent to prepare for contact.
            float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,10,vy));
            float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,11,-vy));
            float tuck=1-rise-fall;
            float run=Mathf.InverseLerp(0,12,vx);
            float lean=10+run*14+8*tuck-12*fall;
            Pose p=new Pose {
                pelvisY=.025f+.045f*tuck,
                spineAngle=-lean, headAngle=lean*.78f-9*fall,
                thighL=-34*rise+39*tuck-13*fall, kneeL=-26*rise-133*tuck-30*fall,
                thighR=94*rise+109*tuck+30*fall, kneeR=-102*rise-91*tuck-27*fall,
                armL=76*rise+50*tuck+81*fall, elbowL=73*rise+56*tuck+18*fall,
                armR=-54*rise-64*tuck-38*fall, elbowR=36*rise+25*tuck+26*fall
            };
            if(runner)
            {
                // Drive the opposite hand and knee up together. Keep both
                // elbows flexed as the legs open for the next contact.
                p.armL=lean+32*rise+14*tuck+34*fall;
                p.elbowL=96*rise+101*tuck+53*fall;
                p.armR=lean-60*rise-42*tuck-28*fall;
                p.elbowR=72*rise+84*tuck+75*fall;
                p.thighR-=12*tuck;
                p.kneeR-=9*tuck;
            }
            p.footL=-58-p.thighL-p.kneeL+44*fall;
            p.footR=-p.thighR-p.kneeR-24*rise-12*tuck;
            return p;
        }

        static void ExchangeSides(ref Pose p)
        {
            (p.thighL,p.thighR)=(p.thighR,p.thighL);
            (p.kneeL,p.kneeR)=(p.kneeR,p.kneeL);
            (p.footL,p.footR)=(p.footR,p.footL);
            (p.armL,p.armR)=(p.armR,p.armL);
            (p.elbowL,p.elbowR)=(p.elbowR,p.elbowL);
        }

        static Pose EvalVaultPose(float u, int style)
        {
            if (style == 1)
            {
                // Kong (Monkey) Vault: horizontal dive with double-palm slap,
                // explosive push-off as both knees tuck tightly through the arms,
                // then whip legs forward into sprint stride.
                float dive = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, .28f, u));
                float tuck = Mathf.Sin(Mathf.PI * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .78f, u)));
                float exit = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.60f, 1f, u));
                return new Pose {
                    pelvisX = .11f * tuck,
                    pelvisY = -.06f + .26f * tuck - .04f * exit,
                    spineAngle = -34f - 44f * dive + 52f * exit,
                    headAngle = 24f + 34f * dive - 34f * exit,
                    thighL = -46f * dive + 150f * tuck - 66f * exit,
                    kneeL = -22f - 106f * tuck + 62f * exit,
                    footL = -18f + 36f * tuck - 10f * exit,
                    thighR = -38f * dive + 152f * tuck - 34f * exit,
                    kneeR = -26f - 102f * tuck + 78f * exit,
                    footR = -14f + 32f * tuck - 14f * exit,
                    armL = 98f * dive - 138f * tuck + 74f * exit,
                    elbowL = 18f + 22f * tuck + 44f * exit,
                    armR = 94f * dive - 132f * tuck + 48f * exit,
                    elbowR = 20f + 24f * tuck + 52f * exit
                };
            }
            // Speed Vault: lead hand plants on the obstacle while the off-arm
            // sweeps up for balance and legs scissor cleanly through to stride.
            float clear = Mathf.Sin(Mathf.PI * u);
            float pass = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.07f, .75f, u));
            float exitS = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1f, u));
            return new Pose {
                pelvisX = .09f * clear, pelvisY = -.08f + .21f * clear,
                spineAngle = -54f - 22f * clear + 31f * exitS, headAngle = 36f + 22f * clear - 20f * exitS,
                thighL = -16f - 26f * clear + 120f * exitS, kneeL = -28f - 82f * clear - 46f * exitS, footL = 12f + 36f * clear - 41f * exitS,
                thighR = 68f + 56f * clear - 66f * exitS, kneeR = -96f - 34f * clear + 38f * exitS, footR = 11f,
                armL = 90f - 102f * pass + 16f * exitS, elbowL = 18f + 24f * clear,
                armR = -36f + 122f * pass, elbowR = 38f - 24f * clear + 36f * exitS
            };
        }

        Pose EvalSlidePose(float vx,float u)
        {
            float lean=Mathf.Clamp01(vx/13);
            float set=Mathf.SmoothStep(0,1,u);
            float bounce=Mathf.Sin(u*Mathf.PI);
            var p=new Pose {
                pelvisX=-.055f*set, pelvisY=-.48f-.13f*set-.035f*bounce,
                spineAngle=24+32*set+8*lean, headAngle=-23-27*set,
                armL=32+11*lean, elbowL=33+42*set,
                armR=-77-8*lean, elbowR=18+13*bounce
            };
            float down=.82f+p.pelvisY+landCompress;
            SolveLeg(.12f-.26f*set,down,0,out p.thighL,out p.kneeL,out p.footL);
            SolveLeg(.56f+.26f*set,down,7+6*lean,out p.thighR,out p.kneeR,out p.footR);
            return p;
        }

        Pose EvalRailPose(float t,float speed)
        {
            // Set both boots on the rail. The arms balance the lean rather
            // than cycling in mid-air while the magnet carries the body.
            float sway=Mathf.Sin(t*4.8f);
            var p=new Pose {
                pelvisY=-.16f-.09f*speed+.02f*sway, spineAngle=-24-13*speed+3*sway,
                headAngle=22+6*speed-2*sway, armL=-40+9*sway, elbowL=25,
                armR=85+7*sway, elbowR=42-11*sway
            };
            float down=body.position.y-runner.Rail.transform.position.y-.115f+p.pelvisY;
            SolveLeg(-.36f,Mathf.Clamp(down,.36f,.77f),0,out p.thighL,out p.kneeL,out p.footL);
            SolveLeg(.43f,Mathf.Clamp(down,.36f,.73f),0,out p.thighR,out p.kneeR,out p.footR);
            return p;
        }

        Pose EvalCrouchPose(float t)
        {
            if(runner)
            {
                Pose p=new Pose {
                    pelvisY=-.455f+.006f*Mathf.Sin(t*2.4f),
                    spineAngle=-47, headAngle=39,
                    armL=76, elbowL=68, armR=17, elbowR=82
                };
                SetStance(ref p);
                return p;
            }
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
            // A shoulder roll gathers angular speed as the knees draw in.
            // Plant one hand first and unfold the leading leg before standing.
            float tuck=Mathf.SmoothStep(0,1,Mathf.Sin(u*Mathf.PI));
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,1,u));
            float turn=Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),.58f);
            return new Pose {
                pelvisY=-.31f-.17f*tuck+.14f*reach,
                pelvisX=.065f*Mathf.Sin(2*Mathf.PI*u),
                pelvisRot=-turn*360,
                spineAngle=-44-22*tuck+12*reach, headAngle=14-51*tuck+11*reach,
                thighL=12+105*tuck, kneeL=-69-82*tuck, footL=14,
                thighR=66+44*tuck, kneeR=-109-43*tuck+53*reach, footR=12-17*reach,
                armL=66+24*tuck-33*reach, elbowL=16+109*tuck+25*reach,
                armR=41+43*tuck-57*reach, elbowR=25+104*tuck+41*reach
            };
        }

        void SupportRoll()
        {
            // The capsule stays upright for physics. Keep the rotating silhouette
            // above its base, even between sampled poses at low frame rates.
            float lowest=Mathf.Min(pelvis.position.y-.145f,head.position.y-.23f);
            lowest=Mathf.Min(lowest,Mathf.Min(kneeL.position.y,kneeR.position.y)-.095f);
            lowest=Mathf.Min(lowest,Mathf.Min(ankleL.position.y,ankleR.position.y)-.085f);
            lowest=Mathf.Min(lowest,Mathf.Min(elbowL.position.y,elbowR.position.y)-.06f);
            float ground=transform.position.y-.89f;
            pelvis.position+=Vector3.up*Mathf.Clamp(ground-lowest,-.11f,.52f);
        }

        static Pose EvalWallRunPose(float t)
        {
            // Vertical pop-up wall-run: rapid high-knee wall plants with the
            // lead arm reaching up toward the lip and off-arm pumping down.
            float step = Mathf.Sin(t * 17f);
            float liftL = Mathf.Max(0f, step);
            float liftR = Mathf.Max(0f, -step);
            return new Pose
            {
                pelvisX = -0.09f,
                pelvisY = StandPelvisY + 0.06f + Mathf.Abs(step) * 0.03f,
                spineAngle = -24f - Mathf.Abs(step) * 4f,
                headAngle = 22f,
                thighL = 52f + step * 34f, kneeL = -72f - liftL * 40f, footL = 22f - liftL * 14f,
                thighR = 52f - step * 34f, kneeR = -72f - liftR * 40f, footR = 22f - liftR * 14f,
                armL = 138f - step * 32f, elbowL = 34f + liftR * 28f,
                armR = 88f + step * 52f, elbowR = 52f + liftL * 24f
            };
        }

        static Pose EvalWallSlidePose(float t)
        {
            // Controlled tactical wall descent: lead palm and staggered boots
            // brace friction against the wall while head tracks the kick-off line.
            float vib = Mathf.Sin(t * 22f) * 1.5f;
            return new Pose
            {
                pelvisX = -0.07f,
                pelvisY = StandPelvisY - 0.06f,
                spineAngle = 8f + vib * 0.4f,
                headAngle = -14f,
                thighL = 24f, kneeL = -56f, footL = 26f,
                thighR = 64f, kneeR = -98f, footR = 28f,
                armL = -34f + vib, elbowL = 54f,
                armR = 104f - vib, elbowR = 40f
            };
        }

        static Pose EvalLedgeHangPose(float t, float held)
        {
            // True parkour Cat-Hang (Arm-Jump): both gauntlets locked on the
            // ledge lip with catch-impact absorption and boots braced against the wall.
            float catchDip = Mathf.Exp(-held * 14f);
            float sway = Mathf.Sin(t * 2.6f);
            return new Pose
            {
                pelvisX = -0.04f + 0.014f * sway,
                pelvisY = -0.08f - 0.08f * catchDip + 0.012f * sway,
                spineAngle = -4f + 6f * catchDip + 1.4f * sway,
                headAngle = 14f - 6f * catchDip,
                thighL = 28f + 8f * catchDip + 2f * sway, kneeL = -58f - 10f * catchDip, footL = 24f,
                thighR = 78f + 10f * catchDip - 2f * sway, kneeR = -104f - 8f * catchDip, footR = 22f,
                armL = 152f - 6f * catchDip, elbowL = 22f + 16f * catchDip,
                armR = 144f - 6f * catchDip, elbowR = 26f + 14f * catchDip
            };
        }

        static Pose EvalWallKickPose(float u)
        {
            // 2-stage Tic-Tac push-off: split-second wall-plant recoil into
            // explosive straight-leg extension and forward lead-knee drive.
            float coil = Mathf.Clamp01(1f - u / 0.20f);
            float launch = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.14f, 0.85f, u));
            return new Pose
            {
                pelvisY = StandPelvisY + 0.09f - 0.08f * coil,
                spineAngle = Mathf.Lerp(20f, -26f, launch),
                headAngle = Mathf.Lerp(-8f, 18f, launch),
                thighL = Mathf.Lerp(-12f, -54f, launch) + 46f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 1f, u)),
                kneeL = Mathf.Lerp(-76f, -14f, launch) - 42f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 1f, u)),
                footL = Mathf.Lerp(18f, -28f, launch),
                thighR = Mathf.Lerp(32f, 88f, launch),
                kneeR = Mathf.Lerp(-88f, -96f, launch) + 46f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1f, u)),
                footR = 12f,
                armL = Mathf.Lerp(-38f, 68f, launch), elbowL = Mathf.Lerp(64f, 44f, launch),
                armR = Mathf.Lerp(78f, -34f, launch), elbowR = Mathf.Lerp(72f, 48f, launch)
            };
        }

        static Pose EvalMantlePose(float u)
        {
            // Authentic 3-phase traceur Climb-Up:
            // 1) Explosive pull & wall knee-drive -> 2) Straight-arm top-out dip -> 3) Sprint step-out.
            float pull = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.42f, u));
            float topOut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.76f, u));
            float stepOut = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.70f, 1f, u));
            return new Pose
            {
                pelvisX = 0.06f * topOut,
                pelvisY = Mathf.Lerp(-0.30f, StandPelvisY + 0.08f, pull * 0.55f + topOut * 0.45f) - 0.06f * stepOut,
                spineAngle = -14f - 34f * pull + 14f * topOut + 10f * stepOut,
                headAngle = 16f + 20f * pull - 12f * topOut,
                thighL = -18f - 16f * pull + 48f * topOut + 32f * stepOut,
                kneeL = -52f - 24f * pull - 20f * topOut + 32f * stepOut,
                footL = 16f - 10f * stepOut,
                thighR = 32f + 68f * pull - 36f * topOut - 22f * stepOut,
                kneeR = -88f - 22f * pull + 46f * topOut + 24f * stepOut,
                footR = 14f,
                armL = Mathf.Lerp(160f, 44f, pull) - 66f * topOut + 64f * stepOut,
                elbowL = 22f + 86f * pull - 78f * topOut + 58f * stepOut,
                armR = Mathf.Lerp(154f, 48f, pull) - 68f * topOut + 26f * stepOut,
                elbowR = 26f + 82f * pull - 76f * topOut + 66f * stepOut
            };
        }

        Pose EvalSwingPose(Vector2 anchor, Vector2 pos, Vector2 vel, int dirSign)
        {
            // Hand-locked Grav-Tether pendulum swing: lead gauntlet aims directly
            // along the taut cable while legs whip organically with tangential momentum.
            Vector2 shoulderEst = pos + new Vector2(dirSign * 0.05f, 0.46f);
            Vector2 toAnchor = anchor - shoulderEst;
            float dx = toAnchor.x * dirSign;
            float dy = toAnchor.y;
            float ropeFromUp = Mathf.Atan2(dx, Mathf.Max(0.15f, dy)) * Mathf.Rad2Deg;
            float forwardV = vel.x * dirSign;
            float pitch = Mathf.Clamp(forwardV * 2.0f - ropeFromUp * 0.42f, -44f, 44f);
            float legWhip = Mathf.Clamp(vel.y * 2.8f + forwardV * 1.5f, -38f, 48f);

            var p = new Pose
            {
                pelvisY = StandPelvisY + 0.04f,
                pelvisRot = pitch * 0.48f,
                spineAngle = -14f + pitch * 0.34f,
                headAngle = 14f - pitch * 0.28f,
                thighL = -18f + legWhip * 0.72f,
                kneeL = -34f - Mathf.Max(0f, legWhip) * 0.9f,
                footL = -16f,
                thighR = 22f + legWhip * 0.88f,
                kneeR = -68f - Mathf.Max(0f, legWhip) * 0.75f,
                footR = -10f,
                armL = -42f - pitch * 0.35f,
                elbowL = 38f,
                elbowR = 10f
            };
            float aimFromDown = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg;
            p.armR = aimFromDown - p.pelvisRot - p.spineAngle - p.elbowR * 0.5f;
            return p;
        }

        static Pose EvalDashPose(float u)
        {
            float drive=Mathf.SmoothStep(0,1,u*3.8f);
            float gather=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.52f,1,u));
            float reach=drive-gather;
            return new Pose {
                pelvisY=-.23f+.15f*drive-.025f*gather,
                pelvisX=-.10f+.18f*drive-.08f*gather,
                spineAngle=-39-22*reach+16*gather, headAngle=32+18*reach-12*gather,
                thighL=-12-46*reach+40*gather, kneeL=-65+46*reach-44*gather,
                footL=39-16*reach, thighR=83-31*gather, kneeR=-127+67*drive+27*gather,
                footR=23-53*drive+18*gather,
                armL=34+62*reach+29*gather, elbowL=95-32*reach,
                armR=-8+4*reach, elbowR=88-23*reach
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
            // Keep the original facing while scrubbing horizontal speed. Pivot at
            // foot transfer, with the torso already leaned into the new direction.
            if (runner && !airborne && !low && forward < -2 && root.localScale.x!=dirSign)
                dirSign=-dirSign;
            if (root.localScale.x!=dirSign)
            {
                footSide=lastStrideHalf=-1;
                strideBlend=0;
            }
            root.localScale = new Vector3(dirSign, 1f, 1f);

            if (airborne && !wasAirborne) leftLeads=currentPose.thighL>currentPose.thighR;
            if (airborne)
            {
                if (!wasAirborne && rawVy>3.5f && runner && runner.Motion==KineticRunner.Move.Jump &&
                    !runner.Rail && Physics2D.Raycast(body.position,Vector2.down,1.26f,1<<Layers.Ground))
                {
                    game.fx.FootContact(body.position-Vector2.up*.88f,body.linearVelocity,.44f);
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
                    game.fx.FootContact(body.position-Vector2.up*.88f,new Vector2(body.linearVelocity.x,-peakFall),.38f+.62f*f);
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
            bool stance = false;
            Pose target;
            float blendRate = 22f;
            bool attacking = Time.time < attackUntil;
            bool anchored = runner && runner.core && runner.core.Anchored;
            var motion = runner ? runner.Motion : KineticRunner.Move.Idle;
            bool isDashing = runner && motion == KineticRunner.Move.Dash;
            bool isVaulting = runner && motion == KineticRunner.Move.Vault;
            bool isMantling = runner && motion == KineticRunner.Move.Mantle;
            bool isWallKick = runner && motion == KineticRunner.Move.WallKick;
            bool isHanging = runner && motion == KineticRunner.Move.LedgeHang;
            bool isWallSliding = runner && motion == KineticRunner.Move.WallSlide;
            bool isSwinging = runner && runner.core && runner.core.Tethered;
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
            else if (isDashing) { target = EvalDashPose(Mathf.Clamp01(runner.MoveElapsed/.22f)); blendRate = 44f; hideWeapon = true; }
            else if (isSwinging) { target = EvalSwingPose(runner.core.AnchorPoint, body.position, body.linearVelocity, dirSign); blendRate = 28f; hideWeapon = true; }
            else if (isHanging) { target = EvalLedgeHangPose(idleTime, runner.HangElapsed); blendRate = 30f; hideWeapon = true; }
            else if (isVaulting) { target = EvalVaultPose(Mathf.Clamp01(runner.MoveElapsed / (runner.VaultStyle == 1 ? 0.36f : 0.34f)), runner.VaultStyle); blendRate = 32f; hideWeapon = true; }
            else if (isMantling) { target = EvalMantlePose(runner.MantleProgress); blendRate = 34f; hideWeapon = true; }
            else if (isWallKick) { target = EvalWallKickPose(Mathf.Clamp01(runner.MoveElapsed / 0.28f)); blendRate = 34f; hideWeapon = true; }
            else if (isWallSliding) { target = EvalWallSlidePose(idleTime); blendRate = 26f; hideWeapon = true; }
            else if (wall) { target = EvalWallRunPose(idleTime); blendRate = 26f; hideWeapon = true; }
            else if (runner && runner.IntroCrouching) { target = EvalCrouchPose(idleTime); stance=true; blendRate = 18f; }
            else if (isSliding)
            {
                target = EvalSlidePose(smoothVx,runner ? Mathf.Clamp01(runner.MoveElapsed/.17f) : 1);
                blendRate = 26f;
                hideWeapon = true;
            }
            else if (low) { target = EvalCrouchPose(idleTime); stance=true; blendRate = 22f; }
            else if (runner && runner.Rail && !runner.InFlight)
            {
                target=EvalRailPose(idleTime,speed01);
                blendRate=28;
                hideWeapon=true;
            }
            else if (airborne)
            {
                target=EvalAirPose(smoothVy,smoothVx);
                if(runner)
                {
                    float push=runner.InFlight ? Mathf.Clamp01(1-(Time.time-launchAt)/.32f) : 0;
                    target.spineAngle-=push*launchEnergy*17;
                    target.armL+=push*launchEnergy*19;
                    // Reach down only near real ground. Keep the tuck across open air.
                    if (rawVy< -2)
                    {
                        var floor=Physics2D.Raycast(body.position,Vector2.down,3.6f,1<<Layers.Ground);
                        float brace=floor ? 1-Mathf.InverseLerp(.9f,2.55f,floor.distance) : 0;
                        target.spineAngle-=brace*16;
                        target.thighR=Mathf.Lerp(target.thighR,36,brace);
                        target.kneeR=Mathf.Lerp(target.kneeR,-41,brace);
                        target.footR=Mathf.Lerp(target.footR,5,brace);
                        target.armL=Mathf.Lerp(target.armL,55,brace);
                        target.elbowL=Mathf.Lerp(target.elbowL,67,brace);
                        target.armR=Mathf.Lerp(target.armR,12,brace);
                        target.elbowR=Mathf.Lerp(target.elbowR,88,brace);
                    }
                    if(runner.ReboundQueued)
                    {
                        target.spineAngle-=14;
                        target.armL=19;
                        target.armR=-10;
                        target.thighL=42;
                        target.kneeL=-85;
                        target.thighR=58;
                        target.kneeR=-88;
                    }
                    if (!runner.InFlight && rawVy < 4.5f)
                    {
                        // Subtle traceur ledge-reach anticipation when flying toward a grabbable corner.
                        Vector2 dir = Vector2.right * dirSign;
                        var edgeWall = Physics2D.Raycast(body.position + Vector2.up * 0.36f, dir, 1.55f, 1 << Layers.Ground);
                        if (edgeWall && edgeWall.collider.name != "Slide gate" &&
                            !Physics2D.Raycast(body.position + Vector2.up * 1.15f, dir, edgeWall.distance + 0.3f, 1 << Layers.Ground))
                        {
                            float reach = Mathf.InverseLerp(1.55f, 0.52f, edgeWall.distance);
                            target.armR = Mathf.LerpAngle(target.armR, 142f, reach * 0.8f);
                            target.elbowR = Mathf.Lerp(target.elbowR, 28f, reach * 0.8f);
                            target.armL = Mathf.LerpAngle(target.armL, 126f, reach * 0.65f);
                            target.elbowL = Mathf.Lerp(target.elbowL, 38f, reach * 0.65f);
                        }
                    }
                    if(leftLeads) ExchangeSides(ref target);
                }
                blendRate=21;
            }
            else if (braking)
            {
                target = EvalBrakePose();
                float stop=Mathf.InverseLerp(1,10,smoothVx);
                target.pelvisY=-.07f-.15f*stop;
                target.spineAngle=12+17*stop;
                target.headAngle=-target.spineAngle*.85f;
                SolveLeg(.41f*stop,.805f+target.pelvisY,7*stop,out target.thighR,out target.kneeR,out target.footR);
                SolveLeg(-.31f*stop,.805f+target.pelvisY,-14*stop,out target.thighL,out target.kneeL,out target.footL);
                blendRate = 32f;
            }
            else if (smoothVx > .38f)
            {
                striding = true;
                // One complete cycle per pair of steps, measured relative to the roof.
                float stride=4.8f*StrideScale(speed01);
                // Re-enter with the forward leg already leading. Resetting to
                // the same foot after every jump caused a visible leg swap.
                if (lastStrideHalf<0)
                    gaitPhase=Mathf.DeltaAngle(currentPose.thighR,currentPose.thighL)>=0 ? 0 : .5f;
                else if (travel<1.5f) gaitPhase=Mathf.Repeat(gaitPhase+travel/stride,1f);
                int contact = gaitPhase < .5f ? 0 : 1;
                if (lastStrideHalf>=0 && contact!=lastStrideHalf && smoothVx>2f && runner &&
                    runner.Grounded && body.gravityScale>0 && game.Active && dt>0)
                {
                    game.audioFx.PlayStep();
                }
                lastStrideHalf = contact;
                target = EvalSprintPose(gaitPhase,speed01);
                blendRate = 26f;
            }
            else { target = EvalIdlePose(idleTime); stance=true; blendRate = 16f; }

            // Additive upper-body aiming ONLY when firing or aiming in Sandevistan so natural Panel 01/02 arm swing shines!
            bool aimWeaponArm = runner && !hideWeapon && game.Active && ((attacking && strike == 0) || inSandy);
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
            if (runner && striding && runner.Grounded && rawVx>3 && !runner.JumpQueued)
            {
                // Anticipate only a low vaultable edge, never a tall wall.
                Vector2 dir=Vector2.right*dirSign;
                Vector2 pos=body.position;
                var lip=Physics2D.Raycast(pos-Vector2.up*.46f,dir,2.35f,1<<Layers.Ground);
                if (lip && !Physics2D.Raycast(pos+Vector2.up*.35f,dir,lip.distance+.1f,1<<Layers.Ground))
                {
                    float reach=Mathf.InverseLerp(2.35f,1.14f,lip.distance);
                    target.pelvisY-=.095f*reach;
                    target.spineAngle-=20*reach;
                    target.headAngle+=11*reach;
                    target.armL=Mathf.Lerp(target.armL,90,reach);
                    target.elbowL=Mathf.Lerp(target.elbowL,27,reach);
                }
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
            if(runner && stance) SetStance(ref currentPose);
            if (aimWeaponArm)
            {
                // Cancel the animated chest rotation after blending so neither
                // the running cycle nor a landing swings the hand off its axis.
                float angle=Mathf.Atan2(aim.y,Mathf.Max(.15f,Mathf.Abs(aim.x)))*Mathf.Rad2Deg;
                float axis=Mathf.Clamp(angle,-55,65)-currentPose.spineAngle-currentPose.pelvisRot;
                currentPose.elbowR=24+10*recoilKick;
                currentPose.armR=90+axis-currentPose.elbowR+3*recoilKick;
                currentPose.armL=52+axis;
                currentPose.elbowL=76;
            }
            if(runner && runner.Grounded && !settling && !rolling && !runner.Rail &&
                Mathf.Abs(Mathf.DeltaAngle(currentPose.pelvisRot,0))<2)
            {
                float height=.91f+currentPose.pelvisY+landCompress;
                ClearFloor(height,ref currentPose.thighL,ref currentPose.kneeL,ref currentPose.footL);
                ClearFloor(height,ref currentPose.thighR,ref currentPose.kneeR,ref currentPose.footR);
            }
            if(runner) PlantFoot(ref currentPose,striding,dirSign);
            ApplyPose(currentPose);
            if(rolling && runner && runner.Grounded) SupportRoll();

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
                    if (bodyParts[i]) bodyParts[i].color=bodyParts[i].sortingOrder<9
                        ? bodyTint*new Color(.62f,.60f,.73f,1) : bodyTint;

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
            bool spawnGhost = !settling && (inSandy || isDashing || isVaulting || isWallKick || isMantling || (isSwinging && smoothVx > 10f) || smoothVx > 17f);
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
