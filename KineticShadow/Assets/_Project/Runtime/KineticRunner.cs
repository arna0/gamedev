using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public sealed class KineticRunner : MonoBehaviour
    {
        public enum Move { Sprint, Vault, Slide, WallRun, WallKick, Roll, Mantle, Jump, Stumble }
        public Rigidbody2D Body { get; private set; }
        public CapsuleCollider2D Hull { get; private set; }
        public Move Motion { get; private set; }
        public bool Grounded { get; private set; }
        public bool Low => Hull.size.y < 1;
        public float currentMaxSpeed = 7;
        public int Chain { get; private set; }
        public int Integrity { get; private set; } = 3;
        public bool ReadKeyboard { get; set; } = true;
        public ImplantCore core;
        public CombatSystem combat;
        public FluidKineticAnimator rig;
        public EscapeGame game;
        float jumpUntil, rollUntil, moveUntil, protectUntil, wallUntil, nextVault, lastFall, nextWall;
        bool down;
        PhysicsMaterial2D slide, grip;
        public const float Gravity = 3.1f;

        public void Init(EscapeGame owner)
        {
            game = owner;
            gameObject.layer = Layers.Runner;
            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.freezeRotation = true;
            Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            Body.interpolation = RigidbodyInterpolation2D.Interpolate;
            Body.gravityScale = Gravity;
            Hull = gameObject.AddComponent<CapsuleCollider2D>();
            grip = new PhysicsMaterial2D("Boots"){ friction=.12f };
            slide = new PhysicsMaterial2D("Skids"){ friction=0 };
            Posture(false);
            rig = gameObject.AddComponent<FluidKineticAnimator>();
            rig.Init(owner,Body,false);
            core = gameObject.AddComponent<ImplantCore>();
            core.Init(this);
            combat = gameObject.AddComponent<CombatSystem>();
            combat.Init(this);
            owner.fx.Trail(transform,.18f,.12f);
        }
        void OnDestroy() { Destroy(slide); Destroy(grip); }

        public void InputMove(bool jump, bool crouch, bool pressedDown)
        {
            down = crouch;
            if (jump) jumpUntil = Time.time + .15f;
            if (pressedDown) rollUntil = Time.time + .26f;
        }

        void Update()
        {
            if (!game.Active) return;
            var k = Keyboard.current;
            if (k == null || !ReadKeyboard) return;
            InputMove(k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame,
                k.sKey.isPressed || k.downArrowKey.isPressed,
                k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame);
        }
        public void Impulse(Vector2 delta) => Body.AddForce(delta * Body.mass,ForceMode2D.Impulse);
        public void Posture(bool low)
        {
            Hull.size = new Vector2(.57f,low ? .8f : 1.8f);
            Hull.offset = new Vector2(0,low ? -.5f : 0);
            Hull.sharedMaterial = low ? slide : grip;
        }

        void Perform(Move move,float seconds,Vector2 boost)
        {
            Motion = move;
            moveUntil = Time.time + seconds;
            if (move != Move.Jump)
            {
                Chain++;
                currentMaxSpeed = Mathf.Min(13, currentMaxSpeed+.55f);
            }
            Impulse(boost);
        }

        public void Hurt(float strength)
        {
            if (!game.Active || Time.time < protectUntil || core.Phased) return;
            protectUntil = Time.time + .85f;
            Motion = Move.Stumble;
            moveUntil = Time.time + .42f;
            Chain = 0;
            currentMaxSpeed = 5;
            Impulse(Vector2.left * Mathf.Clamp(strength,1,7));
            game.fx.Impact(transform.position,strength+4);
            if (--Integrity <= 0) game.FinishRun("CORE OFFLINE");
        }

        void FixedUpdate()
        {
            if (!game.Active) return;
            float now = Time.time;
            Vector2 p = Body.position, v = Body.linearVelocity;
            int mask = core.Phased ? 1 << Layers.Ground : Layers.Solid;
            bool wasGrounded = Grounded;
            var floor = Physics2D.CapsuleCast(p+Hull.offset,Hull.size*.97f,CapsuleDirection2D.Vertical,0,Vector2.down,.105f,mask);
            Grounded = floor && floor.normal.y>.48f && v.y < 1.1f;
            if (now >= moveUntil) Motion = Move.Sprint;
            if (!Grounded) lastFall = Mathf.Max(lastFall,-v.y);
            if (Grounded && !wasGrounded)
            {
                if (core.Anchored) core.Slam();
                else if (lastFall > 11)
                {
                    if (rollUntil > now) Perform(Move.Roll,.38f,Vector2.right*lastFall*.52f);
                    else if (lastFall > 16) Hurt(3);
                }
                lastFall = 0;
            }
            bool crouch = Motion == Move.Roll || down && Grounded;
            if (Low && !crouch)
                crouch = Physics2D.OverlapBox(p+Vector2.up*.41f,new Vector2(.56f,.96f),0,mask);
            if (Low != crouch)
            {
                Posture(crouch);
                if (crouch && Motion != Move.Roll) Perform(Move.Slide,.25f,Vector2.right*1.2f);
            }

            Vector2 foot = p - Vector2.up*.9f;
            bool shin = Physics2D.Raycast(foot+Vector2.up*.45f,Vector2.right,1.05f,mask);
            bool lip = Physics2D.Raycast(foot+Vector2.up*.08f,Vector2.right,.56f,mask);
            bool chest = Physics2D.Raycast(foot+Vector2.up*1.25f,Vector2.right,.65f,mask);
            bool head = Physics2D.Raycast(foot+Vector2.up*1.89f,Vector2.right,.68f,mask);
            if (!Low && !core.Anchored)
            {
                if (Grounded && jumpUntil>now)
                {
                    jumpUntil=0;
                    Perform(Move.Jump,.18f,new Vector2(0,11.9f-v.y));
                }
                else if (Grounded && shin && !Physics2D.Raycast(foot+Vector2.up*1.25f,Vector2.right,1.05f,mask) && now>nextVault)
                {
                    nextVault = now+.4f;
                    Perform(Move.Vault,.32f,new Vector2(1.8f,8.3f-v.y));
                }
                else if (chest && head && now>nextWall && !core.Tethered)
                {
                    wallUntil = now+.46f;
                    nextWall = now+1.15f;
                    Perform(Move.WallRun,.46f,new Vector2(0,6.8f-v.y));
                }
                else if (now<wallUntil && jumpUntil>now)
                {
                    wallUntil = jumpUntil = 0;
                    Perform(Move.WallKick,.23f,new Vector2(-4-v.x,10-v.y));
                }
                else if (!Grounded && !head && (chest || shin || lip) && now>nextVault && v.y<7)
                {
                    nextVault=now+.48f;
                    wallUntil=0;
                    Perform(Move.Mantle,.35f,new Vector2(Mathf.Max(0,5-v.x),11.8f-v.y));
                }
            }
            Body.gravityScale = core.Anchored ? Gravity*5 : now<wallUntil && chest ? 0 : Gravity;
            Hull.sharedMaterial = Low || !Grounded ? slide : grip;
            currentMaxSpeed = Mathf.MoveTowards(currentMaxSpeed,Mathf.Max(7,currentMaxSpeed),Time.fixedDeltaTime*1.7f);
            if (Motion != Move.WallKick && Motion != Move.Stumble && !core.Tethered)
            {
                float diff = currentMaxSpeed-v.x;
                float acceleration = Mathf.Clamp(diff*(diff>0 ? 7 : 1.45f),-7,32);
                Body.AddForce(Vector2.right*Body.mass*acceleration);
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
            if (impact>9) game.fx.Impact(hit.GetContact(0).point,impact*.45f);
            if (hit.collider.TryGetComponent(out Agent npc)) npc.Contact(this,hit);
            if (hit.collider.TryGetComponent(out Breakable panel) && (core.Anchored || impact>10))
                panel.Shatter(Body.linearVelocity);
        }
    }
}
