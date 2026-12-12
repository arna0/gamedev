using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    /// <summary>
    /// 100% Physics-Driven Manual Keyboard Parkour Runner (NO auto-run).
    /// Runs at 100% REAL-TIME SPEED (+28% reflex boost) during Sandevistan while the world slows to 0.12x!
    /// Exposes real SI physics metrics: MassKg (72 kg / 720 kg), MomentumNs (p = m*v), KineticEnergyKJ (0.5*m*v^2).
    /// </summary>
    public sealed class KineticRunner : MonoBehaviour
    {
        public enum Move { Idle, Sprint, Vault, Slide, WallRun, WallKick, Roll, Mantle, Jump, Dash, Stumble }

        public Rigidbody2D Body { get; private set; }
        public CapsuleCollider2D Hull { get; private set; }
        public Move Motion { get; private set; } = Move.Idle;
        public bool Grounded { get; private set; }
        public bool Low => Hull && Hull.size.y < 1f;
        public int Facing { get; private set; } = 1;
        public float MoveInput { get; private set; }
        public float currentMaxSpeed = 10.2f;
        public int Chain { get; private set; }
        public int Integrity { get; private set; } = 3;
        public bool ReadKeyboard { get; set; } = true;
        public bool IntroCrouching { get; set; }

        // Real SI Physics Telemetry (1.2 unity mass == 72 kg cybernetic operative; Density Anchor == 720 kg)
        public float MassKg => Body ? Body.mass * 60f : 72f;
        public float SpeedMs => Body ? Body.linearVelocity.magnitude : 0f;
        public float MomentumNs => MassKg * SpeedMs;
        public float KineticEnergyKJ => Body ? 0.5f * MassKg * Body.linearVelocity.sqrMagnitude / 1000f : 0f;

        public ImplantCore core;
        public CombatSystem combat;
        public FluidKineticAnimator rig;
        public EscapeGame game;

        float jumpUntil, rollUntil, moveUntil, protectUntil, wallUntil, dashUntil, dashReady, nextVault, lastFall, nextWall, coyoteUntil;
        int wallDir = 1;
        bool down;
        PhysicsMaterial2D slideMat, gripMat, stopMat;
        public const float Gravity = 3.1f;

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
            owner.fx.Trail(transform, 0.24f, 0.16f);
        }

        void OnDestroy()
        {
            if (slideMat) Destroy(slideMat);
            if (gripMat) Destroy(gripMat);
            if (stopMat) Destroy(stopMat);
        }

        public void InputMove(float horizontal, bool jump, bool crouch, bool pressedDown, bool dash)
        {
            MoveInput = Mathf.Clamp(horizontal, -1f, 1f);
            if (Mathf.Abs(MoveInput) > 0.1f) Facing = MoveInput > 0f ? 1 : -1;
            down = crouch;
            float now = Time.unscaledTime;
            if (jump) jumpUntil = now + 0.15f;
            if (pressedDown) rollUntil = now + 0.28f;
            if (dash && now >= dashReady && !Low && !core.Anchored)
            {
                TriggerDash(now);
            }
        }

        public void InputMove(bool jump, bool crouch, bool pressedDown)
            => InputMove(MoveInput, jump, crouch, pressedDown, false);

        void TriggerDash(float unscaledNow)
        {
            dashReady = unscaledNow + 0.62f;
            dashUntil = unscaledNow + 0.18f;
            Motion = Move.Dash;
            moveUntil = unscaledNow + 0.20f;
            Chain++;

            Vector2 v = Body.linearVelocity;
            Body.linearVelocity = new Vector2(v.x * 0.25f, Mathf.Max(0f, v.y * 0.2f));
            bool inSandy = game && game.clock && game.clock.Slow;
            float impulseMag = inSandy ? 22f : 18.5f;
            Impulse(new Vector2(Facing * impulseMag, 0.85f));
            if (game.audioFx) game.audioFx.PlayDash();
            game.fx.Shockwave(Body.position, Art.NeonPurple, 3.4f);
            game.fx.Sparks(Body.position, Art.NeonLavender, 14);
            game.fx.Impact(Body.position, 8f, new Vector2(Facing, 0f));
        }

        void Update()
        {
            if (!game.Active)
            {
                MoveInput = 0f;
                return;
            }
            var k = Keyboard.current;
            if (k == null || !ReadKeyboard) return;

            float h = 0f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) h += 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) h -= 1f;

            bool jump = k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
            bool crouch = k.sKey.isPressed || k.downArrowKey.isPressed;
            bool pressedDown = k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame;
            bool dash = k.cKey.wasPressedThisFrame || k.leftCtrlKey.wasPressedThisFrame;

            InputMove(h, jump, crouch, pressedDown, dash);
        }

        public void Impulse(Vector2 delta) => Body.AddForce(delta * Body.mass, ForceMode2D.Impulse);

        public void Posture(bool low)
        {
            Hull.size = new Vector2(0.57f, low ? 0.8f : 1.8f);
            Hull.offset = new Vector2(0f, low ? -0.5f : 0f);
            Hull.sharedMaterial = low ? slideMat : gripMat;
        }

        void Perform(Move move, float seconds, Vector2 boost)
        {
            Motion = move;
            moveUntil = Time.unscaledTime + seconds;
            if (move != Move.Jump && move != Move.Idle && move != Move.Sprint)
            {
                Chain++;
                currentMaxSpeed = Mathf.Min(14.5f, currentMaxSpeed + 0.45f);
            }
            if (boost.sqrMagnitude > 0.001f) Impulse(boost);
        }

        public void Hurt(float strength)
        {
            if (!game.Active || Time.unscaledTime < protectUntil || core.Phased) return;
            protectUntil = Time.unscaledTime + 0.85f;
            Motion = Move.Stumble;
            moveUntil = Time.unscaledTime + 0.40f;
            Chain = 0;
            currentMaxSpeed = 9.0f;
            Impulse(Vector2.left * Facing * Mathf.Clamp(strength, 1f, 7f) + Vector2.up * 2f);
            game.fx.Impact(transform.position, strength + 6f);
            game.fx.HitStop(0.04f);
            if (--Integrity <= 0) game.FinishRun("CORE OFFLINE");
        }

        void FixedUpdate()
        {
            if (!Body || !Hull) return;

            // Keep grounded state accurate during Animated Main Menu & Cinematic Intro!
            Vector2 p = Body.position, v = Body.linearVelocity;
            int mask = core && core.Phased ? 1 << Layers.Ground : Layers.Solid;
            bool wasGrounded = Grounded;
            var floor = Physics2D.CapsuleCast(p + Hull.offset, Hull.size * 0.97f, CapsuleDirection2D.Vertical, 0, Vector2.down, 0.12f, mask);
            Grounded = floor && floor.normal.y > 0.48f && v.y < 1.8f;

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

            float unscaledNow = Time.unscaledTime;
            bool inSandy = game.clock && game.clock.Slow;
            // Dual-Time Sandevistan: Unity physics runs at 1.0x for MC (ZERO slowdown!),
            // plus a crisp +28% reflex speed & acceleration boost while the environment crawls at 0.12x!
            float reflexAccel = inSandy ? 1.38f : 1.0f;
            float topSpeed = inSandy ? Mathf.Max(currentMaxSpeed * 1.28f, 13.6f) : currentMaxSpeed;

            if (Grounded) coyoteUntil = unscaledNow + 0.12f;

            if (unscaledNow >= moveUntil)
                Motion = Mathf.Abs(v.x) > 0.45f ? Move.Sprint : Move.Idle;

            if (!Grounded) lastFall = Mathf.Max(lastFall, -v.y);
            if (Grounded && !wasGrounded)
            {
                if (core.Anchored) core.Slam();
                else
                {
                    if (lastFall > 3.5f && game.audioFx)
                        game.audioFx.PlayLand(Mathf.InverseLerp(3.5f, 15f, lastFall));

                    if (lastFall > 10.5f)
                    {
                        if (rollUntil > unscaledNow)
                        {
                            Perform(Move.Roll, 0.42f, new Vector2(Facing * lastFall * 0.56f, 0f));
                            game.fx.Shockwave(p - Vector2.up * 0.85f, Art.NeonPurple, 2.3f);
                            game.fx.Popup(p + Vector2.up * 0.8f, "BREAK-FALL ROLL", Art.NeonLavender);
                        }
                        else if (lastFall > 17.5f) Hurt(3f);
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
                if (crouch && Motion != Move.Roll && Mathf.Abs(v.x) > 3.5f)
                {
                    Perform(Move.Slide, 0.32f, new Vector2(Facing * 3.4f, 0f));
                    if (game.audioFx) game.audioFx.PlayDash();
                }
            }

            Vector2 dirVec = Vector2.right * Facing;
            Vector2 foot = p - Vector2.up * 0.9f;
            bool shin = Physics2D.Raycast(foot + Vector2.up * 0.45f, dirVec, 0.95f, mask);
            bool lip = Physics2D.Raycast(foot + Vector2.up * 0.08f, dirVec, 0.58f, mask);
            bool chest = Physics2D.Raycast(foot + Vector2.up * 1.25f, dirVec, 0.65f, mask);
            bool head = Physics2D.Raycast(foot + Vector2.up * 1.89f, dirVec, 0.68f, mask);
            bool pushingIntoWall = Mathf.Abs(MoveInput) > 0.15f && Mathf.Sign(MoveInput) == Facing;

            if (!Low && !core.Anchored)
            {
                if ((Grounded || unscaledNow < coyoteUntil) && jumpUntil > unscaledNow)
                {
                    jumpUntil = 0f;
                    coyoteUntil = 0f;
                    Perform(Move.Jump, 0.22f, new Vector2(0f, 12.8f - v.y));
                    if (game.audioFx) game.audioFx.PlayStep();
                }
                else if (Grounded && pushingIntoWall && shin && !Physics2D.Raycast(foot + Vector2.up * 1.25f, dirVec, 1.0f, mask) && unscaledNow > nextVault)
                {
                    nextVault = unscaledNow + 0.42f;
                    Perform(Move.Vault, 0.34f, new Vector2(Facing * 2.5f, 8.8f - v.y));
                }
                else if (chest && head && pushingIntoWall && unscaledNow > nextWall && !core.Tethered)
                {
                    wallDir = Facing;
                    wallUntil = unscaledNow + 0.52f;
                    nextWall = unscaledNow + 0.95f;
                    Perform(Move.WallRun, 0.52f, new Vector2(0f, 7.8f - v.y));
                }
                else if (unscaledNow < wallUntil && jumpUntil > unscaledNow)
                {
                    wallUntil = jumpUntil = 0f;
                    Facing = -wallDir;
                    Perform(Move.WallKick, 0.26f, new Vector2(-wallDir * 9.8f - v.x, 11.6f - v.y));
                    game.fx.Shockwave(p + Vector2.right * wallDir * 0.35f, Art.NeonPurple, 2.5f);
                    if (game.audioFx) game.audioFx.PlayDash();
                }
                else if (!Grounded && !head && (chest || shin || lip) && pushingIntoWall && unscaledNow > nextVault && v.y < 7f)
                {
                    nextVault = unscaledNow + 0.46f;
                    wallUntil = 0f;
                    Perform(Move.Mantle, 0.36f, new Vector2(Facing * Mathf.Max(0f, 5.5f - Mathf.Abs(v.x)), 11.8f - v.y));
                }
            }

            bool dashing = unscaledNow < dashUntil;
            Body.gravityScale = core.Anchored
                ? Gravity * 5f
                : dashing
                    ? 0.22f
                    : (unscaledNow < wallUntil && chest ? 0.35f : Gravity);

            bool stopping = Grounded && !Low && Mathf.Abs(MoveInput) < 0.08f && !dashing;
            Hull.sharedMaterial = (Low || !Grounded || dashing) ? slideMat : (stopping ? stopMat : gripMat);

            currentMaxSpeed = Mathf.MoveTowards(currentMaxSpeed, 10.2f, Time.fixedDeltaTime * 0.7f);

            // 100% Pure Manual Keyboard Force-Driven Movement (Zero Auto-Run!)
            if (Motion != Move.WallKick && Motion != Move.Stumble && !core.Tethered && !dashing)
            {
                if (Mathf.Abs(MoveInput) > 0.08f)
                {
                    float targetSpeed = MoveInput * (Low ? topSpeed * 0.72f : topSpeed);
                    float diff = targetSpeed - v.x;
                    float accelRate = Grounded ? (Mathf.Sign(diff) == Mathf.Sign(v.x) ? 10.5f : 16.5f) : 5.6f;
                    float forceX = Mathf.Clamp(diff * accelRate * reflexAccel, -58f * reflexAccel, 58f * reflexAccel);
                    Body.AddForce(Vector2.right * Body.mass * forceX);
                }
                else if (Grounded && !Low)
                {
                    float brake = Mathf.Clamp(-v.x * 12.5f * reflexAccel, -44f, 44f);
                    Body.AddForce(Vector2.right * Body.mass * brake);
                }
            }

            rig.low = Low;
            rig.rolling = Motion == Move.Roll;
            rig.wall = Motion == Move.WallRun || Motion == Move.Mantle;
            rig.airborne = !Grounded;
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (!game.Active) return;
            float impact = hit.relativeVelocity.magnitude * Body.mass;
            if (impact > 9f)
                game.fx.Impact(hit.GetContact(0).point, impact * 0.55f, hit.GetContact(0).normal);

            if (hit.collider.TryGetComponent(out Agent npc)) npc.Contact(this, hit);
            if (hit.collider.TryGetComponent(out Breakable panel))
            {
                panel.TryShatter(MassKg, Body.linearVelocity, core.Anchored || Motion == Move.Dash);
            }
            if (hit.collider.TryGetComponent(out KineticProp prop) && (Motion == Move.Dash || impact > 6.5f))
            {
                prop.ApplyKineticHit(new Vector2(Facing * Mathf.Max(11f, Mathf.Abs(Body.linearVelocity.x) * 1.4f), 3.6f));
            }
        }
    }
}
