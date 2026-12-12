using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Cyberpunk Squad Enemy AI & Physics Agent.
    /// Fully Dual-Time Sandevistan aware: slows velocity, gravity, laser locks, and patrols
    /// smoothly to game.clock.WorldTimeScale (0.12x) while the player runs at 100% real-time speed!
    /// </summary>
    public sealed class Agent : MonoBehaviour
    {
        public Role role;
        public Rigidbody2D Body { get; private set; }
        public bool Dead { get; private set; }
        public bool Heavy => role == Role.Shield && !disarmed;

        EscapeGame game;
        FluidKineticAnimator rig;
        EnforcerRagdoll ragdoll;
        Collider2D hull;
        LineRenderer sight;
        Transform shield;
        SpriteRenderer eye, machineSprite;
        bool disarmed;
        float health, nextAction, stagger, hoverY, jumpReady, lockAt, firedUntil;
        float worldTime, lastWorldScale = 1f;
        public const float KineticThreshold = 12f;

        public void Init(EscapeGame owner, Role species)
        {
            role = species;
            game = owner;
            gameObject.layer = Layers.Squad;
            Body = gameObject.AddComponent<Rigidbody2D>();
            Body.freezeRotation = true;
            Body.gravityScale = KineticRunner.Gravity;
            Body.mass = Heavy ? 4f : 1f;
            health = role == Role.Chaser ? 100f : Heavy ? 90f : 42f;
            var art = owner.fx.art;
            if (role == Role.Drone || role == Role.Turret)
            {
                Body.bodyType = RigidbodyType2D.Kinematic;
                hoverY = Body.position.y;
                hull = gameObject.AddComponent<BoxCollider2D>();
                ((BoxCollider2D)hull).size = new Vector2(1f, 0.5f);
                var v = owner.sprites;
                Sprite initial = v ? (role == Role.Drone
                    ? (v.sniperDrone != null && v.sniperDrone.Length > 0 ? v.sniperDrone[0] : null)
                    : (v.autoTurret != null && v.autoTurret.Length > 0 ? v.autoTurret[0] : null)) : null;
                if (initial)
                {
                    Art.Shape(transform, art.glow, 0f, 0f, 2.8f, 2.2f, new Color(0.76f, 0.28f, 1.0f, 0.34f), 4);
                    var node = Art.Node(transform, role == Role.Drone ? "SniperDroneSprite" : "AutoTurretSprite");
                    float sc = role == Role.Drone ? 2.20f : 2.40f;
                    node.localScale = new Vector3(-sc, sc, 1f);
                    machineSprite = node.gameObject.AddComponent<SpriteRenderer>();
                    machineSprite.sprite = initial;
                    machineSprite.color = Color.black;
                    machineSprite.sortingOrder = 6;
                    if (owner.unlit) machineSprite.sharedMaterial = owner.unlit;
                }
                else
                {
                    Art.Shape(transform, art.taper, 0, 0, 0.96f, 0.5f, Color.black, 5);
                }
                eye = Art.Shape(transform, art.glow, -0.32f, 0, 0.36f, 0.36f, Art.Signal, 7);
                sight = owner.fx.Line(transform, 0.025f, Art.Signal);
                return;
            }

            var box = gameObject.AddComponent<CapsuleCollider2D>();
            hull = box;
            box.size = new Vector2(0.65f, 1.8f);
            if (role == Role.Chaser) box.excludeLayers = 1 << Layers.Destructible;
            if (Heavy)
            {
                gameObject.layer = Layers.Destructible;
                box.size = new Vector2(0.76f, 0.88f);
                box.offset = Vector2.up * 0.46f;
                Body.bodyType = RigidbodyType2D.Kinematic;
                shield = Art.Shape(transform, art.box, -0.42f, 0.42f, 0.055f, 1.18f, new Color(0.78f, 0.28f, 1f, 0.92f), 8, -6).transform;
            }
            rig = gameObject.AddComponent<FluidKineticAnimator>();
            rig.Init(game, Body, role != Role.Chaser);
            ragdoll = gameObject.AddComponent<EnforcerRagdoll>();
            ragdoll.Bind(Body, rig);
        }

        void FixedUpdate()
        {
            if (Dead || !game.Active) return;

            // Dual-Time Sandevistan scaling: enemies slow to 0.12x smoothly while MC moves at 100% speed!
            float ws = game.clock ? game.clock.WorldTimeScale : 1f;
            if (Body.bodyType == RigidbodyType2D.Dynamic)
            {
                if (Mathf.Abs(ws - lastWorldScale) > 0.001f && lastWorldScale > 0.01f)
                {
                    Body.linearVelocity *= (ws / lastWorldScale);
                }
                Body.gravityScale = KineticRunner.Gravity * ws * ws;
            }
            lastWorldScale = ws;
            worldTime += Time.fixedDeltaTime * ws;

            Vector2 p = Body.position;
            var runner = game.runner;
            Vector2 delta = runner.Body.position - p;
            if (p.y < -5f)
            {
                if (role == Role.Chaser) Recover();
                else Strike(999f, Vector2.down * 13f);
                return;
            }
            if (worldTime < stagger || Heavy) return;
            if (sight)
            {
                if (!disarmed) Track(runner, delta, ws);
                return;
            }
            if (role == Role.Shield || role == Role.Interceptor && Mathf.Abs(delta.x) > 12f) return;

            bool chase = role == Role.Chaser;
            float chaseSign = delta.x >= 0 ? 1f : -1f;
            float baseSpeed = chase ? chaseSign * Mathf.Clamp(6.2f + (Mathf.Abs(delta.x) - 8f) * 0.75f, 4.8f, 13.2f) : chaseSign * 5.2f;
            float scaledTarget = baseSpeed * ws;
            Vector2 v = Body.linearVelocity;
            Body.AddForce(Vector2.right * Mathf.Clamp((scaledTarget - v.x) * 10f * ws, -40f * ws, 40f * ws));

            int mask = chase ? 1 << Layers.Ground : Layers.Solid;
            bool landed = Physics2D.Raycast(p, Vector2.down, 1.02f, mask);
            rig.airborne = !landed;
            var direction = Vector2.right * chaseSign;
            bool obstacle = Physics2D.Raycast(p - Vector2.up * 0.5f, direction, 1.7f, mask);
            bool gap = !Physics2D.Raycast(p + direction * 1.6f, Vector2.down, 2f, mask);
            bool overhead = Physics2D.Raycast(p + Vector2.up * 0.5f, direction, 2f, mask);
            var cap = (CapsuleCollider2D)hull;
            bool slide = overhead && !obstacle || rig.low &&
                Physics2D.OverlapBox(p + Vector2.up * 0.45f, new Vector2(0.7f, 0.88f), 0, mask);
            if (slide != rig.low)
            {
                rig.low = slide;
                cap.size = new Vector2(0.65f, slide ? 0.8f : 1.8f);
                cap.offset = slide ? Vector2.down * 0.5f : Vector2.zero;
            }

            bool pinned = chase && delta.x > 2f && Mathf.Abs(v.x) < 1.2f * ws && Mathf.Abs(v.y) < 0.45f * ws && !overhead;
            bool climb = pinned || chase && !landed && obstacle && v.x < 2f * ws && v.y < 2f * ws;
            if (!slide && (landed && (obstacle || gap) || climb) && worldTime > jumpReady)
            {
                float launch = (pinned ? 9f : overhead || gap || climb ? 14.3f : 9f) * ws;
                Body.AddForce(Vector2.up * (launch - v.y), ForceMode2D.Impulse);
                jumpReady = worldTime + 0.5f;
            }
            if (chase && Mathf.Abs(delta.x) < 0.7f && Mathf.Abs(delta.y) < 1.1f && !runner.core.Phased) Contact(runner, null);
            if (!chase && Mathf.Abs(delta.x) < 1.2f) rig.Attack(Vector2.left, 1);
        }

        void Track(KineticRunner runner, Vector2 delta, float ws)
        {
            if (role == Role.Drone)
                Body.linearVelocity = new Vector2(0, (hoverY + Mathf.Sin(worldTime * 2f) * 0.4f - Body.position.y) * 4f * ws);
            if (Mathf.Abs(delta.x) > 11f || worldTime < nextAction)
            {
                sight.enabled = false;
                lockAt = 0f;
                UpdateMachineFrame(worldTime < firedUntil ? 2 : 0);
                return;
            }
            if (lockAt == 0f) lockAt = worldTime + (role == Role.Drone ? 1.05f : 0.68f);
            Vector2 aim = delta + Vector2.up * 0.38f;
            if (role == Role.Turret) aim += runner.Body.linearVelocity * delta.magnitude / 21f;
            sight.enabled = true;
            sight.SetPosition(0, Body.position);
            sight.SetPosition(1, Body.position + aim.normalized * 18f);
            eye.color = worldTime > lockAt - 0.2f ? Color.white : Art.Signal;
            UpdateMachineFrame(worldTime < firedUntil ? 2 : 1);
            if (worldTime < lockAt) return;
            KineticBolt.Spawn(game, Body.position, aim, Shot.Hostile, this);
            game.fx.Flash(Body.position, Art.Signal);
            firedUntil = worldTime + 0.18f;
            UpdateMachineFrame(2);
            nextAction = worldTime + 1.25f;
            lockAt = 0f;
            sight.enabled = false;
        }

        void UpdateMachineFrame(int idx)
        {
            if (!machineSprite || !game || !game.sprites) return;
            var arr = role == Role.Drone ? game.sprites.sniperDrone : game.sprites.autoTurret;
            if (arr != null && arr.Length > 0)
                machineSprite.sprite = arr[Mathf.Clamp(idx, 0, arr.Length - 1)];
            if (role == Role.Drone)
            {
                float bank = Mathf.Sin(worldTime * 3.2f) * 6f;
                machineSprite.transform.localRotation = Quaternion.Euler(0f, 0f, bank);
            }
        }

        public void Contact(KineticRunner r, Collision2D hit)
        {
            if (Dead || r.core.Phased || worldTime < stagger) return;
            if (r.core.Siphoning)
            {
                float impulse = hit != null ? hit.GetContact(0).normalImpulse : Body.mass * Body.linearVelocity.magnitude;
                r.core.Siphon(this, Mathf.Abs(impulse));
            }
            else if (r.combat.Parrying && !Heavy) Strike(55f, new Vector2(18f, 5f));
            else if (role == Role.Chaser) game.FinishRun("RETRIEVAL SQUAD CAUGHT UP");
            else if (Heavy && r.Low) return;
            else if (!Heavy && r.Low) Strike(50f, new Vector2(12f, 2f), true);
            else r.Hurt(Heavy ? 5f : 3f);
        }

        public void Disarm()
        {
            disarmed = true;
            if (shield)
            {
                shield.gameObject.SetActive(false);
                gameObject.layer = Layers.Squad;
                Body.mass = 1f;
                var cap = (CapsuleCollider2D)hull;
                cap.offset = Vector2.zero;
                cap.size = new Vector2(0.65f, 1.8f);
            }
            if (sight) sight.enabled = false;
            Body.bodyType = RigidbodyType2D.Dynamic;
        }

        public void Strike(float damage, Vector2 impulse, bool trip = false)
        {
            if (Dead) return;
            float ws = game && game.clock ? game.clock.WorldTimeScale : 1f;
            health -= damage;
            stagger = worldTime + 0.28f;
            if (sight) sight.enabled = false;
            game.fx.Impact(transform.position, impulse.magnitude * 0.6f);
            float momentumNs = impulse.magnitude * 60f;
            if (momentumNs > 250f)
                game.fx.Popup(transform.position + Vector3.up * 1.1f, $"{momentumNs:0} N·s", Art.Signal);

            bool topple = health <= 0f || impulse.magnitude >= KineticThreshold || trip && !Heavy;
            if (topple)
            {
                Dead = true;
                hull.enabled = false;
                if (ragdoll)
                {
                    if (shield) shield.gameObject.SetActive(false);
                    ragdoll.Release(impulse * Mathf.Max(0.32f, ws));
                }
                else
                {
                    Body.bodyType = RigidbodyType2D.Dynamic;
                    Body.freezeRotation = false;
                    Body.angularVelocity = 380f * ws;
                    Body.AddForce(impulse * Mathf.Max(0.28f, ws), ForceMode2D.Impulse);
                }
                if (role == Role.Chaser) Invoke(nameof(Recover), 2.6f);
                else Destroy(gameObject, 3f);
            }
            else if (Body.bodyType == RigidbodyType2D.Dynamic)
            {
                Body.AddForce(impulse * ws, ForceMode2D.Impulse);
            }
        }

        void Recover()
        {
            if (!game.Active) return;
            float x = game.Distance - 10f;
            var roof = Physics2D.Raycast(new Vector2(x, 6f), Vector2.down, 12f, 1 << Layers.Ground);
            game.director.chaser = game.director.Spawn(Role.Chaser, x, roof ? roof.point.y + 1f : 2f);
            Destroy(gameObject);
        }
    }
}
