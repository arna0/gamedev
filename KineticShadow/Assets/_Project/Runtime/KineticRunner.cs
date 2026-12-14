using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public enum DashState { Blocked, Launching, Anchored, StandFirst, Cooling, SpareReady, Ready }

    /// <summary>
    /// Vector-Grade Physics-Driven Manual Parkour Runner with Measured SI Mechanics:
    /// - 100% Manual keyboard controls, Dual-Time Slipstream (100%+ MC speed while world = 0.12x)
    /// - Variable Jump Height (short hop vs full chasm jump), Coyote Time (0.15s), Input Buffer (0.20s),
    ///   Speed Vault, Slide-Launch Cancel, Break-Fall Roll Energy Conversion (converts 85% of vertical fall kJ
    ///   into forward velocity!), Wall-Run/Wall-Kick, Ledge Mantle, and Flow Multiplier.
    /// - Real Surface Friction (mu): Slick wet-steel slide zones (mu=0.03) and High-Grip traction launch strips (mu=1.40).
    /// </summary>
    public sealed class KineticRunner : MonoBehaviour
    {
        public enum Move { Idle, Sprint, Vault, Slide, WallRun, WallKick, Roll, Mantle, Jump, Dash, Stumble, LedgeHang, WallSlide }

        public Rigidbody2D Body { get; private set; }
        public CapsuleCollider2D Hull { get; private set; }
        public Move Motion { get; private set; } = Move.Idle;
        public int VaultStyle { get; private set; }
        public Vector2 LedgePoint { get; private set; }
        public int WallFacing => wallDir;
        public bool Hanging => Motion == Move.LedgeHang;
        public bool WallSliding => Motion == Move.WallSlide;
        public float HangElapsed => Hanging ? Time.time - hangStartedAt : 0f;
        public float MantleProgress => mantling && mantleDuration > 0f ? Mathf.Clamp01(mantleElapsed / mantleDuration) : Mathf.Clamp01(MoveElapsed / 0.28f);
        public Rigidbody2D Support { get; private set; }
        public bool Grounded { get; private set; }
        public bool Low => Hull && Hull.size.y < 1f;
        public int Facing { get; private set; } = 1;
        public float MoveInput { get; private set; }
        public float currentMaxSpeed = 10.6f;
        public int Chain { get; private set; }
        public float FlowTimer { get; private set; }
        public string LastTrick { get; private set; } = "";
        public int Integrity { get; private set; } = 3;
        public bool ReadKeyboard { get; set; } = true;
        public bool IntroCrouching { get; set; }
        public float MoveElapsed => Time.time - moveStartedAt;

        // Real SI Physics Telemetry
        public float MassKg => Body ? Body.mass * 60f : 72f;
        public float SpeedMs => Body ? Body.linearVelocity.magnitude : 0f;
        public float MomentumNs => MassKg * SpeedMs;
        public float KineticEnergyKJ => Body ? 0.5f * MassKg * Body.linearVelocity.sqrMagnitude / 1000f : 0f;
        public float FallImpactKJ => (!Grounded && Body && Body.linearVelocity.y < -6.5f)
            ? 0.5f * MassKg * Body.linearVelocity.y * Body.linearVelocity.y / 1000f
            : 0f;
        public float SurfaceMu { get; private set; } = 0.65f;

        public ImplantCore core;
        public CombatSystem combat;
        public FluidKineticAnimator rig;
        public EscapeGame game;

        float jumpUntil, rollUntil, moveUntil, moveStartedAt, protectUntil, wallUntil, dashUntil, dashReady, nextVault, lastFall, nextWall, coyoteUntil;
        int wallDir = 1;
        bool down, jumpHeld;
        float bufferedDashUntil, takeoffEdge, dodgeJumpUntil;
        bool crossingJump, railKick, ledgeLatchForward, mantling;
        float ledgeCooldown, hangStartedAt, hangEntryVx, wallSlideSparkAt, mantleElapsed, mantleDuration, mantleCarryVx;
        Vector2 mantleStart, mantleApex, mantleEnd;
        public MagneticAcceleratorRail Rail { get; internal set; }
        public bool ReboundQueued { get; private set; }
        public const float Restitution=.82f;
        public float ReboundSpeed { get; private set; }
        public bool JumpQueued => takeoffEdge>0;
        PhysicsMaterial2D slideMat, gripMat, stopMat;
        public const float Gravity = 3.1f;
        public const float JumpSpeed = 13.2f;
        public const float RollEfficiency = 0.85f;
        public static float RollSpeed(float vx, float fallSpeed) =>
            Mathf.Sqrt(vx * vx + RollEfficiency * fallSpeed * fallSpeed);
        public static float LevelJumpSpeed(float gap, float gravity) =>
            gap / (2f * JumpSpeed / gravity - Time.fixedDeltaTime);
        public bool InFlight { get; private set; }
        float apexY;
        public float RecoveredJ { get; private set; }
        public float LastRollKJ { get; private set; }
        public bool Invulnerable => Time.time < protectUntil;
        public float DashRemaining => Mathf.Max(0, dashReady - Time.time);
        public void Launch(Vector2 velocity)
        {
            if (Low) Posture(false);
            ClearBuffer();
            railKick=false;
            mantling=false;
            InFlight = true;
            ReboundQueued=false;
            ReboundSpeed=0;
            lastFall = wallUntil = dashUntil = jumpUntil = coyoteUntil = 0;
            rig.TakeOff(.5f*MassKg*velocity.sqrMagnitude);
            RecoveredJ=0;
            Body.gravityScale = 1f;
            Body.linearVelocity = velocity;
            Perform(Move.Jump, 0.3f, Vector2.zero, "CURVE LAUNCH");
            game.audioFx.PlayDash();
        }

        public void Init(EscapeGame owner)
        {
            game = owner;
            gameObject.layer = Layers.Runner;
            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.mass = 1.2f; // 72 kg SI equivalent
            Body.freezeRotation = true;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.gravityScale = Gravity;
            Hull = gameObject.AddComponent<CapsuleCollider2D>();
            gripMat = new PhysicsMaterial2D("Boots") { friction = 0.22f };
            stopMat = new PhysicsMaterial2D("Brakes") { friction = 2.6f };
            slideMat = new PhysicsMaterial2D("Skids") { friction = 0f };
            Posture(false);
            rig = gameObject.AddComponent<FluidKineticAnimator>();
            rig.Init(owner, Body, false);
            core = gameObject.AddComponent<ImplantCore>();
            core.Init(this);
            combat = gameObject.AddComponent<CombatSystem>();
            combat.Init(this);
            owner.fx.Trail(transform, 0.26f, 0.16f);
        }

        void OnDestroy()
        {
            if (slideMat) Destroy(slideMat);
            if (gripMat) Destroy(gripMat);
            if (stopMat) Destroy(stopMat);
        }

        public void AwardFlowTrick(string trickName, float speedBonus = 0.65f)
        {
            Chain = Mathf.Min(99, Chain + 1);
            FlowTimer = 4.8f;
            LastTrick = trickName;
            currentMaxSpeed = Mathf.Min(14.0f, currentMaxSpeed + speedBonus);
            if (!game.CalmRun || game.ShowTelemetry) game.fx.Popup(Body.position + Vector2.up * 1.18f, $"{trickName}  x{Chain}", Art.NeonLavender);
        }

        public DashState GetDashState()
        {
            if (!game.Active || game.Training || game.ReflexLessonActive) return DashState.Blocked;
            if (InFlight) return DashState.Launching;
            if (core.Anchored) return DashState.Anchored;
            if (Low) return DashState.StandFirst;
            if (DashRemaining<=0) return DashState.Ready;
            return game.Reserve ? DashState.SpareReady : DashState.Cooling;
        }

        public string DashHint => GetDashState() switch {
            DashState.Ready => "C   Dash ready", DashState.SpareReady => "C   Spare dash",
            DashState.Launching => "In flight", DashState.Anchored => "Anchored",
            DashState.StandFirst => "Stand to dash", DashState.Cooling => "Recharging", _ => ""
        };

        public void ClearBuffer()
        {
            jumpUntil=rollUntil=takeoffEdge=bufferedDashUntil=dodgeJumpUntil=0;
        }

        bool TryDash(float now)
        {
            var state=GetDashState();
            if (state!=DashState.Ready && (state!=DashState.SpareReady || !game.SpendReserve())) return false;
            TriggerDash(now);
            return true;
        }

        public void InputMove(float horizontal, bool jump, bool crouch, bool pressedDown, bool dash, bool holdingJump = true)
        {
            MoveInput = Mathf.Clamp(horizontal, -1f, 1f);
            if (Mathf.Abs(MoveInput) > 0.1f) Facing = MoveInput > 0f ? 1 : -1;
            down = crouch;
            jumpHeld = holdingJump;
            float now = Time.time;
            if (jump)
            {
                takeoffEdge=0;
                jumpUntil=now+.20f;
            }
            if (pressedDown) rollUntil = now + 0.36f;
            if (jump || crouch || horizontal<0) bufferedDashUntil=0;
            if (dash && !TryDash(now) && !crouch)
            {
                var state=GetDashState();
                if (state==DashState.StandFirst || state==DashState.Cooling && dashReady-now<=.16f)
                    bufferedDashUntil=now+.22f;
                else if (ReadKeyboard && game.Active && Motion!=Move.Dash) game.audioFx.PlayRefusal();
            }
        }

        public void InputMove(bool jump, bool crouch, bool pressedDown)
            => InputMove(MoveInput, jump, crouch, pressedDown, false, jump);

        void TriggerDash(float unscaledNow)
        {
            bufferedDashUntil=0;
            railKick=false;
            mantling=false;
            dashReady = unscaledNow + 0.85f;
            dashUntil = unscaledNow + 0.18f;
            Motion = Move.Dash;
            moveStartedAt = unscaledNow;
            moveUntil = unscaledNow + 0.22f;
            AwardFlowTrick("KINETIC DASH", 0.55f);

            Vector2 v = Body.linearVelocity;
            Body.linearVelocity = new Vector2(Mathf.Clamp(v.x * 0.25f, -3.5f, 3.5f), Mathf.Max(0f, v.y * 0.2f));
            bool inSandy = game && game.clock && game.clock.Slow;
            float impulseMag = inSandy ? 22f : 18.8f;
            Impulse(new Vector2(Facing * impulseMag, 0.9f));
            // A runner pushing on glass already has a contact, so Unity will
            // not emit another OnCollisionEnter for the dash. Test its impulse.
            var touch=Physics2D.Raycast(Body.position,Vector2.right*Facing,.34f,1<<Layers.Destructible);
            if (touch && touch.collider.TryGetComponent(out Breakable pane) &&
                pane.TryShatter(MassKg,Body.linearVelocity))
            {
                Body.linearVelocity*=.88f;
                AwardFlowTrick("GLASS BREACH",.65f);
            }
            if (game.audioFx) game.audioFx.PlayDash();
            game.fx.Shockwave(Body.position, Art.NeonPurple, 3.6f);
            game.fx.Impact(Body.position, 8f, new Vector2(Facing, 0f));
        }

        void Update()
        {
            if (!game.Active)
            {
                if (game.Paused) return;
                MoveInput = 0f;
                return;
            }
            if (FlowTimer > 0f)
            {
                FlowTimer -= Time.deltaTime;
                if (FlowTimer <= 0f) { Chain = 0; LastTrick = ""; }
            }

            var k = Keyboard.current;
            if (k == null || !ReadKeyboard || game.InputBlocked || game.ReflexLessonActive) return;

            float h = 0f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) h += 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) h -= 1f;

            bool jump = k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            bool holdingJump = k.wKey.isPressed || k.upArrowKey.isPressed || k.spaceKey.isPressed;
            bool crouch = k.sKey.isPressed || k.downArrowKey.isPressed;
            bool pressedDown = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
            bool dash = k.cKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame;

            ReadMovement(h,jump,crouch,pressedDown,dash,holdingJump);
        }

        // A single press in the indicated approach zone is enough. Leave ordinary
        // hops and backward movement alone. Launch pads have their own trajectory.
        public void ReadMovement(float h,bool jump,bool crouch,bool pressedDown,bool dash,bool holdingJump)
        {
            if (game.reflex.Live)
            {
                takeoffEdge=0;
                if (crouch || pressedDown) game.reflex.Duck();
                if (jump && game.Relaxed && game.reflex.CanLeap) dodgeJumpUntil=Time.time+.3f;
            }
            crouch|=game.reflex.HoldingLow;
            // Use a fresh press, never the held jump that got us onto this rail.
            if (game.Active && !game.reflex.Live && !crouch && jump && !dash &&
                Rail && Rail.TryRelease(this))
            {
                ClearBuffer();
                coyoteUntil=0;
                crossingJump=true;
                railKick=true;
                Perform(Move.Jump,.28f,Vector2.zero,"RAIL KICK");
                game.audioFx.PlayJump();
                jump=false;
            }
            // Jump cleanly out of a Grav-Tether swing with a tangential slingshot burst.
            if (game.Active && !game.reflex.Live && !crouch && jump && !dash &&
                core && core.Tethered)
            {
                ClearBuffer();
                coyoteUntil=0;
                core.ReleaseGrapple(true);
                Perform(Move.Jump,.30f,Vector2.zero,"GRAPPLE LAUNCH");
                game.audioFx.PlayDash();
                jump=false;
            }
            if (InFlight)
            {
                if (crouch || pressedDown) ReboundQueued=false;
                else if (jump && game.Active && Body.linearVelocity.y<0 && !core.Anchored)
                {
                    ReboundQueued=true;
                    rollUntil=0;
                }
                // Do not buffer a second ordinary jump across a ballistic landing.
                jump=false;
            }
            if (!game.reflex.Live && game.CalmRun && h>0 && !crouch && Grounded && jump && !InFlight)
            {
                float edge=game.NextJumpEdge(Body.position.x);
                if (edge-Body.position.x<=5.5f)
                {
                    takeoffEdge=edge;
                    jump=false;
                }
            }
            if (h<=0 || crouch || !game.CalmRun) takeoffEdge=0;
            InputMove(h,jump,crouch,pressedDown,dash,holdingJump);
        }

        public void Impulse(Vector2 delta) => Body.AddForce(delta * Body.mass, ForceMode2D.Impulse);

        public void Posture(bool low)
        {
            Hull.size = new Vector2(0.57f, low ? 0.8f : 1.8f);
            Hull.offset = new Vector2(0f, low ? -0.5f : 0f);
            Hull.sharedMaterial = low ? slideMat : gripMat;
        }

        void Perform(Move move, float seconds, Vector2 boost, string trickLabel = null)
        {
            Motion = move;
            moveStartedAt = Time.time;
            moveUntil = moveStartedAt + seconds;
            if (!string.IsNullOrEmpty(trickLabel))
                AwardFlowTrick(trickLabel, 0.55f);
            if (boost.sqrMagnitude > 0.001f) Impulse(boost);
        }

        public void RestoreRoomVitals(int health,float cooldown,float rollJ)
        {
            RecoveredJ=rollJ;
            Integrity=Mathf.Clamp(health,1,3);
            dashReady=Time.time+cooldown;
        }

        public void RestorePoint()
        {
            bool repaired = Integrity < 3;
            if (repaired) Integrity++;
            if (repaired || !game.CalmRun) game.fx.Popup(Body.position + Vector2.up * 1.5f, repaired ? "SAVED  /  CORE +1" : "SAVED", Art.SafeGreen);
        }

        public void Repel(float direction,float incoming,float carried)
        {
            rig.ReactToCounter(false);
            Motion=Move.Stumble;
            moveStartedAt=Time.time;
            moveUntil=moveStartedAt+.28f;
            protectUntil=moveStartedAt+.42f;
            float deficit=Mathf.Max(0,incoming-carried)/MassKg;
            Body.linearVelocity=new Vector2(-direction*Mathf.Clamp(deficit,2,11),2f);
            game.audioFx.PlayRefusal();
        }

        public void Hurt(float strength)
        {
            if (!game.Active || Time.time < protectUntil || core.Phased) return;
            if (Hanging || mantling) Body.gravityScale = Gravity;
            mantling = false;
            protectUntil = Time.time + 0.85f;
            Motion = Move.Stumble;
            moveStartedAt = Time.time;
            moveUntil = moveStartedAt + 0.40f;
            Chain = 0;
            FlowTimer = 0f;
            LastTrick = "";
            currentMaxSpeed = 9.0f;
            Impulse(Vector2.left * Facing * Mathf.Clamp(strength, 1f, 7f) + Vector2.up * 2f);
            game.fx.Impact(transform.position, strength + 6f);
            game.fx.HitStop(0.04f);
            game.reflex.Cancel();
            game.Hits++;
            game.audioFx.PlayDamage();
            game.fx.Popup(Body.position + Vector2.up * 1.5f, "CORE -1", Art.Signal);
            if (--Integrity <= 0) game.FinishRun("CORE OFFLINE");
        }

        void FixedUpdate()
        {
            if (!Body || !Hull || !Body.simulated) return;

            Vector2 p = Body.position, v = Body.linearVelocity;
            int mask = core && core.Phased ? 1 << Layers.Ground : Layers.Solid;
            bool wasGrounded = Grounded;
            var floor = Physics2D.CapsuleCast(p + Hull.offset, Hull.size * 0.97f, CapsuleDirection2D.Vertical, 0, Vector2.down, 0.13f, mask);
            Grounded = floor && floor.normal.y > 0.48f && v.y < 1.8f;

            // The forgiveness cast reaches below the boots. A rebound needs
            // a real collision impulse, not the proximity of a nearby roof.
            if (ReboundQueued && InFlight && v.y<-.1f) Grounded=false;
            Support = Grounded ? floor.rigidbody : null;
            SurfaceMu = Grounded && floor.collider.sharedMaterial
                ? floor.collider.sharedMaterial.friction : 0f;

            if (!game.Active)
            {
                rig.low = IntroCrouching;
                rig.rolling = false;
                rig.wall = false;
                rig.airborne = !Grounded;
                if (Grounded && !game.InIntro)
                    Body.AddForce(Vector2.right * Body.mass * Mathf.Clamp(-v.x * 12f, -30f, 30f));
                return;
            }

            float unscaledNow = Time.time;
            bool inSandy = game.clock && game.clock.Slow;
            float reflexAccel = inSandy ? 1.38f : 1.0f;
            float topSpeed = inSandy ? Mathf.Max(currentMaxSpeed * 1.25f, 14.0f) : currentMaxSpeed;

            // Traction on the runway still requires forward input and distance to accelerate.
            if (Grounded && game.NextField && game.NextField.startPos.x-p.x<=12f &&
                MoveInput>0 && !Low && !game.reflex.Live) topSpeed=Mathf.Max(topSpeed,16.5f);
            if (wasGrounded || !Grounded && p.y>apexY) apexY=p.y;

            // A missed crossing stays ballistic. A ledge auto-vault cannot rescue a short vector.
            bool fieldLanding=InFlight && Grounded;
            if (Grounded) { InFlight=false; ReboundQueued=false; }
            if (Grounded)
            {
                coyoteUntil=unscaledNow+.15f;
                crossingJump=false;
            }
            if (takeoffEdge>0)
            {
                if (!game.CalmRun || p.x>takeoffEdge+.4f || InFlight) takeoffEdge=0;
                else if (p.x>=takeoffEdge-(game.sector==2 && takeoffEdge==game.FirstEdge ? .24f : .75f)
                    && (Grounded || unscaledNow<coyoteUntil))
                {
                    jumpUntil=unscaledNow+.20f;
                    crossingJump=true;
                    takeoffEdge=0;
                }
            }

            // Variable jump height (short crisp hops when releasing Jump early!)
            if (!InFlight && !Grounded && Motion == Move.Jump && !crossingJump && Time.time>=dodgeJumpUntil && !jumpHeld && v.y > 4.2f)
            {
                Body.linearVelocity = new Vector2(v.x, v.y * 0.88f);
                v = Body.linearVelocity;
            }

            if (core && core.Tethered)
            {
                // Active gymnastic swing pumping: horizontal input drives tangential acceleration
                // perpendicular to the taut grapple cable, while W/S reels the line smoothly.
                Vector2 toAnchor = core.AnchorPoint - p;
                float dist = toAnchor.magnitude;
                if (dist > 0.35f)
                {
                    Vector2 ropeDir = toAnchor / dist;
                    Vector2 tangent = new Vector2(ropeDir.y, -ropeDir.x);
                    if (tangent.x < 0f) tangent = -tangent;
                    if (Mathf.Abs(MoveInput) > 0.1f)
                        Body.AddForce(tangent * (MoveInput * Body.mass * 24f));
                    core.AdjustCable((jumpHeld ? -1f : (down ? 1f : 0f)) * Time.fixedDeltaTime * 3.8f);
                }
                rig.low = rig.rolling = rig.wall = false;
                rig.airborne = true;
                return;
            }

            if (mantling)
            {
                TickMantle();
                return;
            }

            if (Hanging)
            {
                TickLedgeHang(unscaledNow, mask);
                return;
            }

            if (unscaledNow >= moveUntil && Motion != Move.LedgeHang)
                Motion = Mathf.Abs(v.x) > 0.40f ? Move.Sprint : Move.Idle;

            if (!wasGrounded) lastFall = Mathf.Max(lastFall, -v.y);
            if (Grounded && !wasGrounded)
            {
                if (core.Anchored) core.Slam(lastFall);
                else
                {
                    rig.TouchDown(.5f*MassKg*lastFall*lastFall);
                    if (lastFall > 3.5f && game.audioFx)
                        game.audioFx.PlayLand(Mathf.InverseLerp(3.5f, 15f, lastFall));

                    // A deliberate field roll uses the measured energy even on
                    // a shallow arc. Ordinary steps still need a substantial drop.
                    if (lastFall > (fieldLanding ? 2f : 8.5f))
                    {
                        float impactKJ = 0.5f * MassKg * lastFall * lastFall / 1000f;
                        if (rollUntil > unscaledNow || down)
                        {
                            // Add recovered energy, not speeds. Use the landing velocity before motor forces.
                            float speed = RollSpeed(v.x, lastFall);
                            LastRollKJ = impactKJ * RollEfficiency;
                            rig.ChargeSpine();
                            // The roll has already returned 85% to horizontal kinetic energy.
                            // Bank only the remaining part of a measured fall, once.
                            float potential=MassKg*(-Physics2D.gravity.y)*Mathf.Max(0,apexY-p.y);
                            RecoveredJ+=(1-RollEfficiency)*Mathf.Min(potential,impactKJ*1000);
                            if (!InFlight) game.RollReport(LastRollKJ);
                            Perform(Move.Roll, 0.42f, new Vector2(Facing * speed - v.x, 0f));
                            AwardFlowTrick($"ROLL +{LastRollKJ:0.0} kJ", 0.75f);
                            game.fx.Shockwave(p - Vector2.up * 0.85f, Art.SafeGreen, 2.6f);
                        }
                        else if (lastFall > 17.8f)
                        {
                            game.fx.Popup(p + Vector2.up * 0.9f, $"HARD IMPACT {impactKJ:0.0} kJ!", Art.Signal);
                            Hurt(3f);
                        }
                    }
                }
                lastFall = 0f;
            }

            bool crouch = Motion == Move.Roll || (down && Grounded);
            if (Low && !crouch)
                crouch = Physics2D.OverlapBox(p + Vector2.up * 0.41f, new Vector2(0.56f, 0.96f), 0f, mask);
            if (Low != crouch)
            {
                Posture(crouch);
                if (crouch && Motion != Move.Roll && Mathf.Abs(v.x) > 3.0f)
                {
                    float slickBoost = SurfaceMu < 0.1f ? 5.6f : 3.8f;
                    Perform(Move.Slide, 0.36f, new Vector2(Facing * slickBoost, 0f),
                        SurfaceMu < 0.1f ? "CRYO-SLIDE μ=0.03" : "POWER SLIDE");
                    if (game.audioFx) game.audioFx.PlaySlide();
                }
            }

            if (bufferedDashUntil>unscaledNow && !down && TryDash(unscaledNow)) v=Body.linearVelocity;
            Vector2 dirVec = Vector2.right * Facing;
            Vector2 foot = p - Vector2.up * 0.9f;
            bool shin = Physics2D.Raycast(foot + Vector2.up * 0.45f, dirVec, 1.18f, mask);
            bool lip = Physics2D.Raycast(foot + Vector2.up * 0.08f, dirVec, 0.62f, mask);
            var chestHit = Physics2D.Raycast(foot + Vector2.up * 1.25f, dirVec, 0.74f, mask);
            bool chest = chestHit && chestHit.collider.name != "Slide gate" && chestHit.collider.gameObject.layer == Layers.Ground;
            bool head = Physics2D.Raycast(foot + Vector2.up * 1.89f, dirVec, 0.74f, mask);
            bool pushingIntoWall = Mathf.Abs(MoveInput) > 0.15f && Mathf.Sign(MoveInput) == Facing;

            // Vector Slide-Cancel Launch
            if (InFlight)
            {
                if(game.FlightWind!=0) Body.AddForce(Vector2.right*(Body.mass*game.FlightWind));
                rig.airborne=true;
                rig.low=rig.rolling=rig.wall=false;
                return;
            }
            if (Low && Grounded && jumpUntil > unscaledNow && !Physics2D.OverlapBox(p + Vector2.up * 0.45f, new Vector2(0.56f, 0.96f), 0f, mask))
            {
                jumpUntil = 0f;
                Posture(false);
                Perform(Move.Jump, 0.24f, new Vector2(Facing * 3.6f, 13.1f - v.y), "SLIDE-LAUNCH");
                game.fx.Shockwave(foot, Art.NeonLavender, 2.3f);
                if (game.audioFx) game.audioFx.PlayDash();
            }
            else if (!Low && !core.Anchored)
            {
                // Pro Horizontal Vaults: Kong Vault (two-handed dive-tuck at high speed or jump-vault)
                // vs Speed Vault (sleek one-handed side-pass at moderate pace).
                bool canVault = Grounded && shin && !Physics2D.Raycast(foot + Vector2.up * 1.25f, dirVec, 1.18f, mask) && unscaledNow > nextVault;
                if (canVault && (jumpUntil > unscaledNow || pushingIntoWall))
                {
                    bool kong = Mathf.Abs(v.x) >= 8.6f || jumpUntil > unscaledNow;
                    VaultStyle = kong ? 1 : 0;
                    jumpUntil = 0f;
                    nextVault = unscaledNow + 0.36f;
                    Perform(Move.Vault, kong ? 0.36f : 0.34f,
                        new Vector2(Facing * (kong ? 4.6f : 3.5f), (kong ? 9.6f : 9.1f) - v.y),
                        kong ? "KONG VAULT" : "SPEED VAULT");
                    if (kong)
                    {
                        game.fx.Shockwave(foot + dirVec * 0.65f + Vector2.up * 0.65f, Art.NeonLavender, 2.2f);
                        if (game.audioFx) game.audioFx.PlayKong();
                    }
                    else if (game.audioFx) game.audioFx.PlayDash();
                }
                else if (unscaledNow >= wallUntil && Motion != Move.WallSlide && (Grounded || unscaledNow < coyoteUntil) && jumpUntil > unscaledNow)
                {
                    jumpUntil = 0f;
                    coyoteUntil = 0f;
                    float rampBoost = floor && floor.normal.x * Facing < -0.1f ? 1.8f : 0f;
                    // Hot air does work only if the player jumps off the grille.
                    // It supplies enough lift for a 4.9 m apex at local suit gravity.
                    float takeoff=JumpSpeed;
                    if(game.AtVent && Grounded && !game.reflex.Live)
                    {
                        takeoff=Mathf.Sqrt(2*4.9f*(-Physics2D.gravity.y)*Gravity);
                        crossingJump=true;
                        game.FireVent();
                    }
                    Perform(Move.Jump, 0.24f, new Vector2(Facing * rampBoost, takeoff - v.y));
                    if (game.audioFx) game.audioFx.PlayJump();
                }
                else if ((unscaledNow < wallUntil || Motion == Move.WallSlide) && jumpUntil > unscaledNow)
                {
                    wallUntil = jumpUntil = 0f;
                    ledgeCooldown = unscaledNow + 0.24f;
                    Facing = -wallDir;
                    Perform(Move.WallKick, 0.28f, new Vector2(-wallDir * 10.8f - v.x, 12.6f - v.y), "WALL-KICK");
                    game.fx.Shockwave(p + Vector2.right * wallDir * 0.35f, Art.NeonPurple, 2.8f);
                    game.fx.FootContact(p + Vector2.right * wallDir * 0.30f, new Vector2(wallDir * 6f, -3f), 0.7f);
                    if (game.audioFx) game.audioFx.PlayDash();
                }
                else if (chest && head && pushingIntoWall && unscaledNow > nextWall && !core.Tethered)
                {
                    coyoteUntil = 0f;
                    wallDir = Facing;
                    wallUntil = unscaledNow + 0.56f;
                    nextWall = unscaledNow + 0.88f;
                    Perform(Move.WallRun, 0.56f, new Vector2(0f, 8.6f - v.y), "WALL-RUN");
                    game.fx.FootContact(p + dirVec * 0.34f, new Vector2(Facing * 4f, 6f), 0.45f);
                }
                else if (!Grounded && !down && unscaledNow > ledgeCooldown && unscaledNow > nextVault &&
                    v.y < 5.2f && (pushingIntoWall || jumpHeld) && TryFindLedge(p, dirVec, mask, out Vector2 corner))
                {
                    LedgePoint = corner;
                    wallDir = Facing;
                    bool fastPopUp = pushingIntoWall && (Mathf.Abs(v.x) > 6.5f || unscaledNow < wallUntil) && corner.y <= p.y + 0.48f;
                    if (fastPopUp)
                    {
                        float popCarry = Mathf.Clamp(Mathf.Abs(v.x) * 0.90f + 2.6f, 6.4f, 11.4f);
                        StartMantle(corner, Facing, popCarry, 0.22f, "POP-UP MANTLE", unscaledNow);
                        return;
                    }
                    else
                    {
                        wallUntil = jumpUntil = 0f;
                        lastFall = 0f;
                        hangStartedAt = unscaledNow;
                        hangEntryVx = Mathf.Abs(v.x);
                        ledgeLatchForward = pushingIntoWall;
                        Motion = Move.LedgeHang;
                        moveStartedAt = unscaledNow;
                        moveUntil = unscaledNow + 12f;
                        Body.position = new Vector2(corner.x - wallDir * 0.34f, corner.y - 0.82f);
                        Body.linearVelocity = Vector2.zero;
                        Body.gravityScale = 0f;
                        AwardFlowTrick("CAT-GRAB", 0.35f);
                        game.fx.FootContact(corner, new Vector2(wallDir * 4f, -4f), 0.52f);
                        if (game.audioFx) game.audioFx.PlayGrab();
                        rig.low = rig.rolling = false;
                        rig.wall = rig.airborne = true;
                        return;
                    }
                }
                else if (!Grounded && !down && chest && head && pushingIntoWall && v.y < -1.1f && unscaledNow >= wallUntil && !core.Tethered)
                {
                    wallDir = Facing;
                    Motion = Move.WallSlide;
                    moveStartedAt = unscaledNow;
                    moveUntil = unscaledNow + 0.14f;
                    if (v.y < -5.2f) Body.linearVelocity = new Vector2(v.x, -5.2f);
                    if (unscaledNow >= wallSlideSparkAt)
                    {
                        wallSlideSparkAt = unscaledNow + 0.14f;
                        game.fx.Sparks(p + dirVec * 0.32f, Art.NeonLavender, 3);
                        if (game.audioFx) game.audioFx.PlayWallScrape();
                    }
                }
                else if (!InFlight && !Grounded && !head && (chest || shin || lip) && pushingIntoWall && unscaledNow > nextVault && v.y < 7.5f)
                {
                    nextVault = unscaledNow + 0.40f;
                    wallUntil = 0f;
                    Perform(Move.Mantle, 0.34f, new Vector2(Facing * Mathf.Max(0f, 6.4f - Mathf.Abs(v.x)), 10.2f - v.y), "LEDGE MANTLE");
                }
            }

            bool dashing = unscaledNow < dashUntil;
            Body.gravityScale = core.Anchored
                ? Gravity * 5f
                : dashing
                    ? 0.20f
                    : Motion == Move.WallSlide
                        ? 0.45f
                        : (unscaledNow < wallUntil && chest ? 0.30f : Gravity);

            bool stopping = Grounded && !Low && Mathf.Abs(MoveInput) < 0.08f && !dashing;
            Hull.sharedMaterial = (Low || !Grounded || dashing || SurfaceMu < 0.1f) ? slideMat : (stopping ? stopMat : gripMat);

            float baseCap = 10.6f + Mathf.Min(Chain, 5) * 0.54f;
            currentMaxSpeed = Mathf.MoveTowards(currentMaxSpeed, baseCap, Time.fixedDeltaTime * 0.65f);

            // Preserve the rail's horizontal component through the rising arc.
            // Letting go, reversing or reaching the apex restores normal air control.
            if (railKick && (Grounded || MoveInput*v.x<=0 || v.y<=0 || core.Anchored))
                railKick=false;

            // Real Friction-Scaled Force-Driven Movement (F_traction scales with surface mu!)
            if (!railKick && !InFlight && Motion != Move.Roll && Motion != Move.WallKick && Motion != Move.Stumble && !core.Tethered && !dashing)
            {
                float muAccelScale = Grounded ? (SurfaceMu > 1.0f ? 1.32f : (SurfaceMu < 0.1f ? 0.35f : 1.0f)) : 1.0f;
                if (Mathf.Abs(MoveInput) > 0.08f)
                {
                    float targetSpeed = MoveInput * (Low ? (SurfaceMu < 0.1f ? topSpeed * 1.15f : topSpeed * 0.80f) : topSpeed);
                    // Holding forward preserves existing airborne momentum on the runway.
                    if (!Grounded && MoveInput>0 && v.x>targetSpeed && game.NextField &&
                        game.NextField.startPos.x-p.x<12f) targetSpeed=v.x;
                    float diff = targetSpeed - v.x;
                    float accelRate = Grounded ? (Mathf.Sign(diff) == Mathf.Sign(v.x) ? 11.4f : 17.8f) * muAccelScale : 6.2f;
                    float forceX = Mathf.Clamp(diff * accelRate * reflexAccel, -64f * reflexAccel * muAccelScale, 64f * reflexAccel * muAccelScale);
                    Body.AddForce(Vector2.right * Body.mass * forceX);
                }
                else if (Grounded && !Low)
                {
                    float brakeMu = SurfaceMu < 0.1f ? 0.18f : (SurfaceMu > 1.0f ? 1.45f : 1.0f);
                    float brake = Mathf.Clamp(-v.x * 12.5f * brakeMu * reflexAccel, -46f, 46f);
                    Body.AddForce(Vector2.right * Body.mass * brake);
                }
            }

            rig.low = Low;
            rig.rolling = Motion == Move.Roll;
            rig.wall = Motion == Move.WallRun || Motion == Move.Mantle || Motion == Move.LedgeHang || Motion == Move.WallSlide;
            rig.airborne = !Grounded;
        }

        bool TryFindLedge(Vector2 pos, Vector2 dir, int mask, out Vector2 corner)
        {
            corner = Vector2.zero;
            int groundMask = 1 << Layers.Ground;
            var wallHit = Physics2D.Raycast(pos + Vector2.up * 0.42f, dir, 0.78f, groundMask);
            if (!wallHit || wallHit.collider.name == "Slide gate")
                wallHit = Physics2D.Raycast(pos + Vector2.up * 0.12f, dir, 0.78f, groundMask);
            if (!wallHit || wallHit.collider.name == "Slide gate" || Mathf.Abs(wallHit.normal.x) < 0.65f)
                return false;
            Vector2 probeTop = new Vector2(wallHit.point.x + dir.x * 0.18f, pos.y + 1.28f);
            var topHit = Physics2D.Raycast(probeTop, Vector2.down, 1.56f, groundMask);
            if (!topHit || topHit.normal.y < 0.75f) return false;
            float dy = topHit.point.y - pos.y;
            if (dy < -0.18f || dy > 1.05f) return false;
            // Ensure standing clearance on top of the ledge so Mara never climbs into a low ceiling.
            Vector2 standCenter = new Vector2(wallHit.point.x + dir.x * 0.44f, topHit.point.y + 0.96f);
            if (Physics2D.OverlapBox(standCenter, new Vector2(0.46f, 1.52f), 0f, mask)) return false;
            corner = new Vector2(wallHit.point.x, topHit.point.y);
            return true;
        }

        void TickLedgeHang(float unscaledNow, int mask)
        {
            Facing = wallDir;
            Body.gravityScale = 0f;
            Body.linearVelocity = Vector2.zero;
            Body.position = new Vector2(LedgePoint.x - wallDir * 0.34f, LedgePoint.y - 0.82f);
            float held = unscaledNow - hangStartedAt;
            bool pushingToward = MoveInput * wallDir > 0.15f;
            bool pushingAway = MoveInput * wallDir < -0.15f;
            if (!pushingToward) ledgeLatchForward = false;

            if (down)
            {
                ledgeCooldown = unscaledNow + 0.32f;
                Body.gravityScale = Gravity;
                Perform(Move.Jump, 0.18f, new Vector2(-wallDir * 1.4f, -1.5f));
                rig.low = rig.rolling = rig.wall = false;
                rig.airborne = true;
                return;
            }

            if (pushingAway && jumpUntil > unscaledNow)
            {
                jumpUntil = 0f;
                ledgeCooldown = unscaledNow + 0.28f;
                Body.gravityScale = Gravity;
                Facing = -wallDir;
                Perform(Move.WallKick, 0.28f, new Vector2(-wallDir * 11.2f, 12.6f), "CAT-KICK");
                game.fx.Shockwave(LedgePoint + Vector2.down * 0.45f, Art.NeonPurple, 2.8f);
                if (game.audioFx) game.audioFx.PlayDash();
                rig.low = rig.rolling = rig.wall = false;
                rig.airborne = true;
                return;
            }

            bool climbCommand = (jumpUntil > unscaledNow && !pushingAway) ||
                (pushingToward && held >= (ledgeLatchForward ? 0.12f : 0.18f));
            if (climbCommand)
            {
                // Conserve part of approach momentum on quick climbs; stalling in a hang decays to a standing pull-up.
                float preserved = hangEntryVx * Mathf.Exp(-held * 2.4f);
                float climbCarry = Mathf.Clamp(preserved * 0.82f + 5.6f, 5.6f, 10.6f);
                StartMantle(LedgePoint, wallDir, climbCarry, 0.26f, "CLIMB-UP", unscaledNow);
                return;
            }

            rig.low = rig.rolling = false;
            rig.wall = rig.airborne = true;
        }

        void StartMantle(Vector2 corner, int dir, float carrySpeed, float duration, string trick, float unscaledNow)
        {
            jumpUntil = 0f;
            wallUntil = 0f;
            lastFall = 0f;
            nextVault = unscaledNow + duration + 0.16f;
            ledgeCooldown = unscaledNow + duration + 0.16f;
            mantling = true;
            mantleElapsed = 0f;
            mantleDuration = duration;
            mantleCarryVx = dir * carrySpeed;
            mantleStart = Body.position;
            mantleApex = new Vector2(corner.x - dir * 0.32f, corner.y + 0.94f);
            mantleEnd = new Vector2(corner.x + dir * 0.44f, corner.y + 0.93f);
            Body.gravityScale = 0f;
            Body.linearVelocity = Vector2.zero;
            Perform(Move.Mantle, duration, Vector2.zero, trick);
            game.fx.FootContact(corner, new Vector2(dir * 3f, 4f), 0.55f);
            if (game.audioFx) game.audioFx.PlayJump();
            rig.low = rig.rolling = false;
            rig.wall = rig.airborne = true;
        }

        void TickMantle()
        {
            mantleElapsed += Time.fixedDeltaTime;
            float u = Mathf.Clamp01(mantleElapsed / mantleDuration);
            // Smooth 2-stage traceur climb: rise vertically clear of the corner, then press onto the deck.
            float s = Mathf.SmoothStep(0f, 1f, u);
            float inv = 1f - s;
            Vector2 pos = inv * inv * mantleStart + 2f * inv * s * mantleApex + s * s * mantleEnd;
            Body.gravityScale = 0f;
            Body.linearVelocity = Vector2.zero;
            Body.position = pos;
            rig.low = rig.rolling = false;
            rig.wall = true;
            rig.airborne = u < 0.85f;
            if (u >= 1f)
            {
                mantling = false;
                Body.gravityScale = Gravity;
                Body.linearVelocity = new Vector2(mantleCarryVx, 0f);
                Grounded = true;
                Motion = Move.Sprint;
                rig.wall = rig.airborne = false;
            }
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (!game.Active) return;
            if (hit.contactCount==0) return;
            var surface=hit.GetContact(0);
            if (surface.normal.y>.55f)
            {
                game.RecordLanding(Body.position.x);
                if (ReboundQueued && InFlight && !down && !core.Anchored && surface.normal.y>.95f &&
                    hit.gameObject.layer==Layers.Ground)
                {
                    // Preserve tangential velocity and return e² of the incoming
                    // normal energy. Only the first actual impact can return it.
                    ReboundQueued=InFlight=false;
                    float incoming=Mathf.Abs(Vector2.Dot(hit.relativeVelocity,surface.normal));
                    ReboundSpeed=incoming*Restitution;
                    if (ReboundSpeed>2)
                    {
                        Body.gravityScale=Gravity;
                        var relative=Body.linearVelocity-(hit.rigidbody ? hit.rigidbody.GetPointVelocity(surface.point) : Vector2.zero);
                        float current=Vector2.Dot(relative,surface.normal);
                        Body.linearVelocity+=surface.normal*(ReboundSpeed-current);
                        lastFall=coyoteUntil=rollUntil=jumpUntil=0;
                        crossingJump=true;
                        Perform(Move.Jump,.28f,Vector2.zero,"REBOUND");
                        game.fx.FootContact(surface.point,new Vector2(Body.linearVelocity.x,-incoming),.9f);
                        game.audioFx.PlayJump();
                        rig.ChargeSpine();
                        return;
                    }
                }
            }
            float impact = hit.relativeVelocity.magnitude * Body.mass;
            if (impact > 9f)
                game.fx.Impact(hit.GetContact(0).point, impact * 0.55f, hit.GetContact(0).normal);

            if (hit.GetContact(0).normal.y > 0.55f && !Grounded)
                lastFall = Mathf.Max(lastFall, Mathf.Abs(hit.relativeVelocity.y));
            if (hit.collider.TryGetComponent(out Agent npc)) npc.Contact(this, hit);
            if (hit.collider.TryGetComponent(out Breakable panel))
            {
                // Contact velocity is available even after the solver stops the body.
                Vector2 incoming = hit.relativeVelocity;
                if (Vector2.Dot(incoming, hit.GetContact(0).normal) > 0) incoming = -incoming;
                if (game.Distance<=game.GlassX+1)
                    game.Notify(GuideKind.Physics,$"Impact {MassKg*incoming.sqrMagnitude/2000:0.0} kJ    Required {panel.shatterThresholdKJ:0.0} kJ");
                if (panel.TryShatter(MassKg, incoming))
                {
                    Body.linearVelocity = incoming * 0.88f;
                    AwardFlowTrick("GLASS BREACH", 0.65f);
                }
            }
            if (hit.collider.TryGetComponent(out KineticProp prop) && (Motion == Move.Dash || impact > 6.5f))
            {
                prop.ApplyKineticHit(new Vector2(Facing * Mathf.Max(11f, Mathf.Abs(Body.linearVelocity.x) * 1.4f), 3.6f));
            }
        }
    }
}
