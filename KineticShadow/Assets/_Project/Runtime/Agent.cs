using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Smarter, Harder Parkour-Capable Cyberpunk Squad AI:
    /// - Chaser (Tactical Enforcer Hunter): relentlessly vaults vents, slides under gates, leaps gaps, climbs
    ///   elevated catwalks, triggers crimson pursuit surges when falling behind, and lunges with a shock-baton!
    /// - Cyber-Interceptor: telegraphs a crimson dash-lunge, leaps obstacles, and air-strikes jumping runners!
    /// - Shield Enforcer: advances steadily with an active neon-purple riot shield (bashing careless runners)!
    /// - Sniper Drone & Auto-Turret: predictive lead-aiming + rapid 2-shot bursts!
    /// All enemy kinematics & timers remain 100% Dual-Time Sandevistan synchronized (0.12x world time).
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
        float health, nextAction, stagger, hoverY, jumpReady, lockAt, firedUntil, dashReady, telegraphUntil, surgeUntil;
        int burstRemaining;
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
            health = role == Role.Chaser ? 115f : Heavy ? 95f : 48f;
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
                    Art.Shape(transform, art.glow, 0f, 0f, 2.8f, 2.2f, new Color(0.76f, 0.28f, 1.0f, 0.30f), 4);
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
                box.size = new Vector2(0.78f, 1.05f);
                box.offset = Vector2.up * 0.38f;
                Body.bodyType = RigidbodyType2D.Dynamic;
                shield = Art.Shape(transform, art.box, -0.44f, 0.36f, 0.06f, 1.24f, new Color(0.80f, 0.28f, 1f, 0.95f), 8, -6).transform;
            }
            rig = gameObject.AddComponent<FluidKineticAnimator>();
            rig.Init(game, Body, role != Role.Chaser);
            ragdoll = gameObject.AddComponent<EnforcerRagdoll>();
            ragdoll.Bind(Body, rig);
        }

        void FixedUpdate()
        {
            if (Dead || !game.Active) return;

            float ws = game.clock ? game.clock.WorldTimeScale : 1f;
            if (Body.bodyType == RigidbodyType2D.Dynamic)
            {
                if (Mathf.Abs(ws - lastWorldScale) > 0.001f && lastWorldScale > 0.01f)
                    Body.linearVelocity *= (ws / lastWorldScale);
                Body.gravityScale = KineticRunner.Gravity * ws * ws;
            }
            lastWorldScale = ws;
            worldTime += Time.fixedDeltaTime * ws;

            Vector2 p = Body.position;
            var runner = game.runner;
            Vector2 delta = runner.Body.position - p;
            if (p.y < -5f)
            {
                if (role == Role.Chaser) game.director.RequestRelief(this);
                else Strike(999f, Vector2.down * 13f);
                return;
            }
            if (role == Role.Chaser && delta.x > 45f)
            {
                game.director.RequestRelief(this);
                return;
            }
            if (worldTime < stagger) return;
            if (sight)
            {
                if (!disarmed) Track(runner, delta, ws);
                return;
            }

            float absDx = Mathf.Abs(delta.x);
            if (absDx < 10f) game.reflex.Observe(this);
            float chaseSign = delta.x >= 0f ? 1f : -1f;

            // Heavy Riot Shield Enforcer: patrols/marches steadily toward the runner while facing them!
            if (Heavy)
            {
                if (shield) shield.localPosition = new Vector3(chaseSign * 0.44f, 0.36f, 0f);
                if (absDx < 12f && absDx > 1.05f)
                {
                    bool edgeAhead = !Physics2D.Raycast(p + Vector2.right * chaseSign * 1.0f, Vector2.down, 2.2f, 1 << Layers.Ground);
                    float march = edgeAhead ? 0f : chaseSign * 3.1f * ws;
                    Body.AddForce(Vector2.right * Mathf.Clamp((march - Body.linearVelocity.x) * 14f * ws, -35f * ws, 35f * ws));
                }
                else
                {
                    Body.AddForce(Vector2.right * Mathf.Clamp(-Body.linearVelocity.x * 12f * ws, -25f * ws, 25f * ws));
                }
                if (absDx < 1.3f && Mathf.Abs(delta.y) < 1.2f) rig.Attack(Vector2.right * chaseSign, 1);
                return;
            }

            if (role == Role.Interceptor && absDx > 16f) return;

            bool chase = role == Role.Chaser;
            float baseSpeed;
            if (chase)
            {
                // Vector-style relentless Hunter: triggers crimson sprint surge if runner pulls away!
                if (delta.x > 10.5f && worldTime > surgeUntil + 2.8f)
                {
                    surgeUntil = worldTime + 1.5f;
                    game.fx.Sparks(p, Art.Signal, 8);
                }
                float surgeBonus = worldTime < surgeUntil ? 2.4f : 0f;
                baseSpeed = chaseSign * Mathf.Clamp(7.4f + (absDx - 6.5f) * 0.85f + surgeBonus, 6.2f, 14.8f);
            }
            else
            {
                // Cyber-Interceptor: telegraphs & executes aggressive blade dash-lunges!
                if (absDx < 8.5f && absDx > 2.4f && worldTime > dashReady && worldTime > telegraphUntil)
                {
                    telegraphUntil = worldTime + 0.32f;
                    dashReady = worldTime + 2.6f;
                    game.fx.Flash(p + Vector2.up * 0.4f, Art.Signal);
                }
                bool lunging = worldTime > telegraphUntil && worldTime < telegraphUntil + 0.28f;
                if (lunging)
                {
                    baseSpeed = chaseSign * 13.5f;
                    rig.Attack(Vector2.right * chaseSign, 1);
                }
                else if (worldTime < telegraphUntil)
                {
                    baseSpeed = chaseSign * 1.2f; // Brief coiled crouch before strike
                }
                else
                {
                    baseSpeed = chaseSign * 7.2f;
                }
            }

            float scaledTarget = baseSpeed * ws;
            if (chase && game.Story)
                scaledTarget *= Mathf.Lerp(.70f,1.04f,(game.Level-1)/3f);
            Vector2 v = Body.linearVelocity;
            Body.AddForce(Vector2.right * Mathf.Clamp((scaledTarget - v.x) * 11.5f * ws, -48f * ws, 48f * ws));

            int mask = chase ? 1 << Layers.Ground : Layers.Solid;
            bool landed = Physics2D.Raycast(p, Vector2.down, 1.04f, mask);
            rig.airborne = !landed;
            var direction = Vector2.right * chaseSign;
            bool obstacle = Physics2D.Raycast(p - Vector2.up * 0.48f, direction, 1.85f, mask);
            bool gap = !Physics2D.Raycast(p + direction * 1.65f, Vector2.down, 2.2f, mask);
            bool overhead = Physics2D.Raycast(p + Vector2.up * 0.52f, direction, 2.1f, mask);
            bool runnerAbove = delta.y > 2.0f && absDx < 5.5f;

            var cap = (CapsuleCollider2D)hull;
            bool slide = overhead && !obstacle || rig.low &&
                Physics2D.OverlapBox(p + Vector2.up * 0.45f, new Vector2(0.7f, 0.88f), 0, mask);
            if (slide != rig.low)
            {
                rig.low = slide;
                cap.size = new Vector2(0.65f, slide ? 0.8f : 1.8f);
                cap.offset = slide ? Vector2.down * 0.5f : Vector2.zero;
            }

            bool pinned = chase && delta.x > 2f && Mathf.Abs(v.x) < 1.3f * ws && Mathf.Abs(v.y) < 0.45f * ws && !overhead;
            bool climb = pinned || chase && !landed && obstacle && Mathf.Abs(v.x) < 2.2f * ws && v.y < 2.2f * ws;
            if (!slide && (landed && (obstacle || gap || runnerAbove) || climb) && worldTime > jumpReady)
            {
                float launch = (pinned ? 10.5f : overhead || gap || climb || runnerAbove ? 14.8f : 10.2f) * ws;
                Body.AddForce(Vector2.up * (launch - v.y), ForceMode2D.Impulse);
                jumpReady = worldTime + 0.46f;
            }

            if (chase && absDx < 1.8f && Mathf.Abs(delta.y) < 1.3f) rig.Attack(Vector2.right * chaseSign, 1);
            if (chase && absDx < 0.78f && Mathf.Abs(delta.y) < 1.15f && !runner.core.Phased) Contact(runner, null);
            if (!chase && absDx < 1.45f) rig.Attack(Vector2.right * chaseSign, 1);
        }

        void Track(KineticRunner runner, Vector2 delta, float ws)
        {
            if (role == Role.Drone)
                Body.linearVelocity = new Vector2(0, (hoverY + Mathf.Sin(worldTime * 2.4f) * 0.45f - Body.position.y) * 4.2f * ws);
            if (Mathf.Abs(delta.x) > 13.5f || worldTime < nextAction)
            {
                sight.enabled = false;
                lockAt = 0f;
                UpdateMachineFrame(worldTime < firedUntil ? 2 : 0);
                return;
            }

            if (lockAt == 0f)
            {
                lockAt = worldTime + (role == Role.Drone ? 0.82f : 0.54f);
                burstRemaining = role == Role.Turret ? 2 : 1;
            }

            // Predictive lead-aiming makes Drones & Turrets genuinely dangerous without Sandevistan or smart parkour!
            Vector2 aim = delta + Vector2.up * 0.35f + runner.Body.linearVelocity * (delta.magnitude / 23f);
            sight.enabled = true;
            sight.SetPosition(0, Body.position);
            sight.SetPosition(1, Body.position + aim.normalized * 19f);
            bool imminent = worldTime > lockAt - 0.18f;
            sight.startWidth = sight.endWidth = imminent ? 0.042f : 0.022f;
            eye.color = imminent ? Color.white : Art.Signal;
            UpdateMachineFrame(worldTime < firedUntil ? 2 : 1);

            if (worldTime < lockAt) return;

            KineticBolt.Spawn(game, Body.position, aim, Shot.Hostile, this);
            game.fx.Flash(Body.position, Art.Signal);
            firedUntil = worldTime + 0.16f;
            UpdateMachineFrame(2);
            burstRemaining--;
            if (burstRemaining > 0)
            {
                lockAt = worldTime + 0.18f;
            }
            else
            {
                nextAction = worldTime + (role == Role.Turret ? 1.05f : 1.15f);
                lockAt = 0f;
                sight.enabled = false;
            }
        }

        void UpdateMachineFrame(int idx)
        {
            if (!machineSprite || !game || !game.sprites) return;
            var arr = role == Role.Drone ? game.sprites.sniperDrone : game.sprites.autoTurret;
            if (arr != null && arr.Length > 0)
                machineSprite.sprite = arr[Mathf.Clamp(idx, 0, arr.Length - 1)];
            if (role == Role.Drone)
            {
                float bank = Mathf.Sin(worldTime * 3.4f) * 6.5f;
                machineSprite.transform.localRotation = Quaternion.Euler(0f, 0f, bank);
            }
        }

        public void Contact(KineticRunner r, Collision2D hit)
        {
            if (Dead || r.core.Phased || worldTime < stagger) return;
            if (role == Role.Chaser) game.reflex.Cancel();
            if (r.core.Siphoning)
            {
                float impulse = hit != null ? hit.GetContact(0).normalImpulse : Body.mass * Body.linearVelocity.magnitude;
                r.core.Siphon(this, Mathf.Abs(impulse));
            }
            else if (r.combat.Parrying && !Heavy) Strike(55f, new Vector2(r.Facing * 18f, 5f));
            else if (role == Role.Chaser) game.FinishRun("CAUGHT BY HUNTER");
            else if (Heavy && r.Low) return;
            else if (!Heavy && r.Low) Strike(55f, new Vector2(r.Facing * 13f, 2.5f), true);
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
                if (role == Role.Chaser) Invoke(nameof(Recover), 2.4f);
                else Destroy(gameObject, 3f);
            }
            else if (Body.bodyType == RigidbodyType2D.Dynamic)
            {
                Body.AddForce(impulse * ws, ForceMode2D.Impulse);
            }
        }

        void Recover()
        {
            if (game.Active) game.director.RequestRelief(this);
        }
    }
}
