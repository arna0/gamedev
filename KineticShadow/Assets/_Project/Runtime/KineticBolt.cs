using UnityEngine;
using System.Collections.Generic;

namespace KineticShadow.Escape
{
    public enum Shot { Burst, Arc, Rail, Charge, Hostile }
    public sealed class KineticBolt : MonoBehaviour
    {
        EscapeGame game;
        Agent source;
        Rigidbody2D body;
        Shot kind;
        float born;
        bool spent,stuck;
        readonly HashSet<Agent> pierced=new();
        public static KineticBolt Spawn(EscapeGame game,Vector2 origin,Vector2 dir,Shot type,Agent sender)
        {
            var go=Art.Node(game.stage,type.ToString(),origin.x,origin.y).gameObject;
            go.layer=Layers.Projectile;
            var b=go.AddComponent<KineticBolt>();
            b.game=game; b.kind=type; b.source=sender; b.born=Time.time;
            b.body=go.AddComponent<Rigidbody2D>();
            b.body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            bool charge=type==Shot.Charge;
            b.body.gravityScale=charge ? 1.7f:0;
            b.body.linearVelocity=dir.normalized*(type==Shot.Rail ? 55 : charge ? 14 : type==Shot.Hostile ? 19:32);
            var col=go.AddComponent<CircleCollider2D>();
            col.radius=charge ? .14f:.075f;
            col.isTrigger=true;
            if(!sender) col.excludeLayers=1<<Layers.Runner;
            Art.Shape(go.transform,game.fx.art.oval,0,0,col.radius*2,col.radius*2,charge?Color.black:Color.white,13);
            var trail=game.fx.Trail(go.transform,type==Shot.Rail?.25f:.08f,type==Shot.Rail?.075f:.04f);
            trail.startColor=type==Shot.Rail ? Art.NeonPurple*2 : Art.Signal*2;
            Destroy(go,type==Shot.Arc?.32f:4);
            return b;
        }
        public void Reflect()
        {
            if(kind!=Shot.Hostile) return;
            body.linearVelocity=source ? (source.Body.position-body.position).normalized*28 : -body.linearVelocity;
            kind=Shot.Burst;
            GetComponent<Collider2D>().excludeLayers=1<<Layers.Runner;
        }
        void FixedUpdate()
        {
            if(kind!=Shot.Charge || spent || Time.time-born<.2f) return;
            if(Time.time-born>2.5f || Physics2D.OverlapCircle(body.position,2.6f,1<<Layers.Squad))
            {
                CombatSystem.Pulse(game,body.position,4,18);
                Consume();
            }
        }
        void Consume() { spent=true; Destroy(gameObject); }
        void OnTriggerEnter2D(Collider2D hit)
        {
            if(spent || hit.gameObject.layer==Layers.Projectile || hit.gameObject.layer==Layers.Anchor) return;
            var npc=hit.GetComponentInParent<Agent>();
            if(kind==Shot.Hostile)
            {
                if(npc) return;
                if(hit.TryGetComponent(out KineticRunner player))
                {
                    if(player.core.Phased) return;
                    player.Hurt(3);
                }
                Consume();
                return;
            }
            if(kind==Shot.Charge)
            {
                if(!stuck)
                {
                    stuck=true;
                    body.linearVelocity=Vector2.zero;
                    body.bodyType=RigidbodyType2D.Kinematic;
                    transform.SetParent(hit.transform,true);
                }
                return;
            }
            bool rail=kind==Shot.Rail, arc=kind==Shot.Arc;
            if(npc)
            {
                if(!pierced.Add(npc)) return;
                float f=npc.Heavy && !arc ? .16f:1;
                npc.Strike((rail?60:arc?30:14)*f,body.linearVelocity.normalized*(arc?29:rail?14:4)*f);
            }
            else if(hit.TryGetComponent(out Breakable panel)) panel.Shatter(body.linearVelocity);
            else if(hit.TryGetComponent(out KineticProp prop)) prop.ApplyKineticHit(body.linearVelocity.normalized * (rail ? 18f : arc ? 12f : 7f));
            else if(rail && hit.gameObject.layer==Layers.Ground) return;
            else game.fx.Sparks(body.position, rail ? Art.NeonPurple : Art.Signal, 5);
            if(!rail) Consume();
        }
    }
}
