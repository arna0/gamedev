using UnityEngine;
using System.Collections.Generic;

namespace KineticShadow.Escape
{
    public enum Shot { Burst, Arc, Rail, Charge, Hostile }

    /// <summary>
    /// Physics Projectile:
    /// Hostile bolts slow smoothly to 0.12x during Sandevistan so the player can weave around or parry them mid-air!
    /// Player bolts stay at full velocity and deliver real SI kinetic energy to Breakable glass and KineticProps.
    /// </summary>
    public sealed class KineticBolt : MonoBehaviour
    {
        EscapeGame game;
        Agent source;
        Rigidbody2D body;
        Shot kind;
        float born, lifeRemaining;
        float baseSpeed;
        Vector2 baseDir;
        bool spent, stuck;
        public bool Reflected { get; private set; }
        public bool Hostile => !spent && kind == Shot.Hostile;
        readonly HashSet<Agent> pierced = new();

        public static KineticBolt Spawn(EscapeGame game, Vector2 origin, Vector2 dir, Shot type, Agent sender)
        {
            var go = Art.Node(game.stage, type.ToString(), origin.x, origin.y).gameObject;
            go.layer = Layers.Projectile;
            var b = go.AddComponent<KineticBolt>();
            b.game = game;
            b.kind = type;
            b.source = sender;
            b.born = Time.time;
            b.lifeRemaining = type == Shot.Arc ? 0.34f : 4.2f;
            b.baseDir = dir.normalized;
            b.baseSpeed = type == Shot.Rail ? 55f : type == Shot.Charge ? 14f : type == Shot.Hostile ? 19f : 32f;

            b.body = go.AddComponent<Rigidbody2D>();
            // Hostile energy packets use the same 60 kg per body unit as Mara.
            if (type==Shot.Hostile) b.body.mass=.4f;
            b.body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            bool charge = type == Shot.Charge;
            b.body.gravityScale = charge ? 1.7f : 0f;
            float initScale = type == Shot.Hostile && game.clock ? game.clock.WorldTimeScale : 1f;
            b.body.linearVelocity = b.baseDir * (b.baseSpeed * initScale);

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = charge ? 0.14f : 0.075f;
            col.isTrigger = true;
            if (!sender && !game.Training) col.excludeLayers = 1 << Layers.Runner;
            Art.Shape(go.transform, game.fx.art.oval, 0, 0, col.radius * 2, col.radius * 2, charge ? Color.black : Color.white, 13);
            var trail = game.fx.Trail(go.transform, type == Shot.Rail ? 0.25f : 0.08f, type == Shot.Rail ? 0.075f : 0.04f);
            trail.startColor = type == Shot.Rail ? Art.NeonPurple * 2f : Art.Signal * 2f;
            return b;
        }

        public void Reflect()
        {
            if (kind != Shot.Hostile) return;
            baseDir = source ? (source.Body.position - body.position).normalized : -baseDir;
            baseSpeed = 30f;
            body.linearVelocity = baseDir * baseSpeed;
            Reflected=true;
            kind = Shot.Burst;
            GetComponent<Collider2D>().excludeLayers = 1 << Layers.Runner;
        }

        void FixedUpdate()
        {
            if (spent) return;
            float ws = kind == Shot.Hostile && game && game.clock ? game.clock.WorldTimeScale : 1f;

            if (kind == Shot.Hostile)
            {
                body.linearVelocity = baseDir * (baseSpeed * ws);
                game.reflex.Observe(this,body);
            }

            lifeRemaining -= Time.fixedDeltaTime * ws;
            if (lifeRemaining <= 0f)
            {
                Consume();
                return;
            }

            if (kind != Shot.Charge || Time.time - born < 0.2f) return;
            if (Time.time - born > 2.5f || Physics2D.OverlapCircle(body.position, 2.6f, 1 << Layers.Squad))
            {
                CombatSystem.Pulse(game, body.position, 4.2f, 18f);
                Consume();
            }
        }

        public void Absorb() { if (Hostile) Consume(); }
        void Consume() { spent = true; Destroy(gameObject); }

        void OnTriggerEnter2D(Collider2D hit)
        {
            if (spent || hit.gameObject.layer == Layers.Projectile || hit.gameObject.layer == Layers.Anchor) return;
            var npc = hit.GetComponentInParent<Agent>();
            if (kind == Shot.Hostile)
            {
                if (npc) return;
                if (hit.TryGetComponent(out KineticRunner player))
                {
                    if (player.core.Phased) return;
                    if (game.Training) game.RecordTrainingContact();
                    else player.Hurt(3f);
                }
                Consume();
                return;
            }
            if (kind == Shot.Charge)
            {
                if (!stuck)
                {
                    stuck = true;
                    body.linearVelocity = Vector2.zero;
                    body.bodyType = RigidbodyType2D.Kinematic;
                    transform.SetParent(hit.transform, true);
                }
                return;
            }

            bool rail = kind == Shot.Rail, arc = kind == Shot.Arc;
            float equivMassKg = rail ? 18f : arc ? 14f : 5.5f;
            if (npc)
            {
                if (!pierced.Add(npc)) return;
                float f = npc.Heavy && !arc ? 0.16f : 1f;
                npc.Strike((rail ? 60f : arc ? 30f : 14f) * f, body.linearVelocity.normalized * (arc ? 29f : rail ? 14f : 4f) * f);
            }
            else if (hit.TryGetComponent(out Breakable panel))
            {
                panel.TryShatter(equivMassKg, body.linearVelocity, rail || arc);
            }
            else if (hit.TryGetComponent(out KineticProp prop))
            {
                prop.ApplyKineticHit(body.linearVelocity.normalized * (rail ? 18f : arc ? 12f : 7f));
            }
            else if (rail && hit.gameObject.layer == Layers.Ground) return;
            else game.fx.Sparks(body.position, rail ? Art.NeonPurple : Art.Signal, 5);
            if (!rail) Consume();
        }
    }
}
