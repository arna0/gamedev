using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Dynamic physics-reactive props (Heavy Kinetic Crates, Explosive Barrels, Wrecking Pendulums).
    /// Dual-Time Sandevistan aware: slows smoothly to 0.12x and banks kinetic impulses applied in Sandevistan,
    /// releasing stacked momentum explosively the instant world time resumes!
    /// </summary>
    public sealed class KineticProp : MonoBehaviour
    {
        public EscapeGame game;
        public bool explosive;
        public Rigidbody2D Body { get; private set; }

        bool detonated;
        float baseGravity = 2.8f;
        float lastWorldScale = 1f;
        Vector2 bankedSandevistanImpulse;

        public static KineticProp Spawn(EscapeGame owner, Transform parent, Vector2 pos, Vector2 size, float mass, bool isExplosive)
        {
            var go = Art.Node(parent, isExplosive ? "KineticBarrel" : "KineticCrate", pos.x, pos.y).gameObject;
            go.layer = Layers.Destructible;

            var prop = go.AddComponent<KineticProp>();
            prop.game = owner;
            prop.explosive = isExplosive;

            var rb = prop.Body = go.AddComponent<Rigidbody2D>();
            rb.mass = mass;
            rb.gravityScale = prop.baseGravity;
            rb.linearDamping = 0.25f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;

            var art = owner.fx.art;
            Art.Shape(go.transform, art.box, 0f, 0f, size.x, size.y, Art.Ink, 4);
            Color accent = isExplosive ? Art.Signal : Art.NeonPurple;
            Art.Shape(go.transform, art.box, 0f, 0f, size.x * 0.82f, size.y * 0.14f, accent, 5);
            Art.Shape(go.transform, art.box, 0f, size.y * 0.44f, size.x * 0.92f, 0.045f, accent, 5);
            if (isExplosive)
            {
                Art.Shape(go.transform, art.glow, 0f, 0f, size.x * 2.4f, size.y * 2.4f, new Color(1f, 0.18f, 0.34f, 0.25f), 3);
            }
            return prop;
        }

        void Awake()
        {
            if (!Body) Body = GetComponent<Rigidbody2D>();
            if (Body) baseGravity = Body.gravityScale;
        }

        void FixedUpdate()
        {
            if (detonated || !Body || !game || !game.clock) return;
            float ws = game.clock.WorldTimeScale;
            if (Mathf.Abs(ws - lastWorldScale) > 0.001f && lastWorldScale > 0.01f)
            {
                Body.linearVelocity *= (ws / lastWorldScale);
                Body.angularVelocity *= (ws / lastWorldScale);
            }
            Body.gravityScale = baseGravity * ws * ws;

            // Release banked Sandevistan impulse explosively once world time resumes!
            if (ws > 0.85f && bankedSandevistanImpulse.sqrMagnitude > 0.1f)
            {
                Vector2 burst = bankedSandevistanImpulse;
                bankedSandevistanImpulse = Vector2.zero;
                Body.AddForce(burst, ForceMode2D.Impulse);
                game.fx.Shockwave(transform.position, explosive ? Art.Signal : Art.NeonPurple, 3.2f);
                if (explosive && burst.magnitude >= 5.5f) Detonate();
            }
            lastWorldScale = ws;
        }

        public void ApplyKineticHit(Vector2 impulse)
        {
            if (detonated || !Body) return;
            float ws = game && game.clock ? game.clock.WorldTimeScale : 1f;
            float pNs = impulse.magnitude * 60f;
            game.fx.Sparks(transform.position, explosive ? Art.Signal : Art.NeonPurple, 8);

            if (ws < 0.5f)
            {
                bankedSandevistanImpulse += impulse;
                Body.AddForce(impulse * ws, ForceMode2D.Impulse);
                game.fx.Popup(transform.position + Vector3.up * 0.9f, $"+{pNs:0} N·s STORED", Art.NeonLavender);
                return;
            }

            Body.AddForce(impulse, ForceMode2D.Impulse);
            if (explosive && impulse.magnitude >= 5.5f)
            {
                Detonate();
            }
        }

        public void Detonate()
        {
            if (detonated) return;
            detonated = true;
            Vector2 p = transform.position;
            if (game.audioFx) game.audioFx.PlaySlam();
            game.fx.Shockwave(p, Art.Signal, 6.4f);
            game.fx.Shockwave(p, Art.NeonPurple, 4.6f);
            game.fx.Sparks(p, Art.Signal, 22);
            game.fx.Popup(p + Vector2.up * 1.1f, "BLAST // 15.6 kJ", Art.Signal);
            game.fx.HitStop(0.045f);
            CombatSystem.Pulse(game, p, 5.2f, 26f);
            Destroy(gameObject);
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (detonated || !game || !game.Active || !Body) return;
            float kinetic = hit.relativeVelocity.magnitude * Body.mass;

            if (explosive && kinetic > 14f)
            {
                Detonate();
                return;
            }

            if (kinetic > 8.5f)
            {
                if (hit.collider.TryGetComponent(out Agent npc) && !npc.Dead)
                {
                    npc.Strike(kinetic * 3.2f, Body.linearVelocity.normalized * Mathf.Clamp(kinetic, 10f, 26f) + Vector2.up * 4f);
                    game.fx.Sparks(hit.GetContact(0).point, Art.NeonPurple, 10);
                }
                else if (hit.collider.TryGetComponent(out Breakable glass))
                {
                    glass.TryShatter(Body.mass * 60f, Body.linearVelocity * 1.35f);
                }
            }
        }
    }
}
