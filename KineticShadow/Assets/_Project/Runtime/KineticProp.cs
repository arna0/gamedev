using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Dynamic physics-reactive props (Heavy Kinetic Crates & Explosive Pressurized Barrels)
    /// that transfer real mass*velocity damage to Enemies and Breakable Glass when kicked, shot, or slammed!
    /// </summary>
    public sealed class KineticProp : MonoBehaviour
    {
        public EscapeGame game;
        public bool explosive;
        public Rigidbody2D Body { get; private set; }
        bool detonated;

        public static KineticProp Spawn(EscapeGame owner, Transform parent, Vector2 pos, Vector2 size, float mass, bool isExplosive)
        {
            var go = Art.Node(parent, isExplosive ? "KineticBarrel" : "KineticCrate", pos.x, pos.y).gameObject;
            go.layer = Layers.Destructible;

            var prop = go.AddComponent<KineticProp>();
            prop.game = owner;
            prop.explosive = isExplosive;

            var rb = prop.Body = go.AddComponent<Rigidbody2D>();
            rb.mass = mass;
            rb.gravityScale = 2.8f;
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

        public void ApplyKineticHit(Vector2 impulse)
        {
            if (detonated || !Body) return;
            Body.AddForce(impulse, ForceMode2D.Impulse);
            game.fx.Sparks(transform.position, explosive ? Art.Signal : Art.NeonPurple, 8);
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
            game.fx.Shockwave(p, Art.Signal, 6.2f);
            game.fx.Shockwave(p, Art.NeonPurple, 4.4f);
            game.fx.Sparks(p, Art.Signal, 22);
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
                    glass.Shatter(Body.linearVelocity * 1.4f);
                }
            }
        }
    }
}
