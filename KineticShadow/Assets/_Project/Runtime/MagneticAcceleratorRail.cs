using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// High-speed glowing neon-purple Magnetic Accelerator Rail:
    /// Riding it locks Y-velocity, zeroes gravity, and accelerates the runner to supersonic speed with purple sparks.
    /// Triggering Density Anchor (4) while riding derails explosively with a massive shockwave!
    /// </summary>
    public enum RailRole { Standard, Express, Relay }

    public sealed class MagneticAcceleratorRail : MonoBehaviour
    {
        public EscapeGame game;
        float sparkTimer;
        RailRole role;
        KineticRunner rider, released;
        public const float KickAngle=38f;

        public bool TryRelease(KineticRunner runner)
        {
            if (runner!=rider || !game.Active || runner.InFlight || runner.core.Anchored) return false;
            var velocity=runner.Body.linearVelocity;
            if (Mathf.Abs(velocity.x)<5) return false;
            // Only the tangential speed survives detachment. The magnetic
            // centring force does not supply extra height on the way out.
            Vector2 kick=Course.Redirect(Mathf.Abs(velocity.x),KickAngle);
            kick.x*=Mathf.Sign(velocity.x);
            released=runner;
            rider=null;
            runner.Rail=null;
            runner.Body.gravityScale=KineticRunner.Gravity;
            runner.Body.linearVelocity=kick;
            game.fx.RailSparks(runner.Body.position-Vector2.up*.86f,kick);
            return true;
        }

        public static MagneticAcceleratorRail Spawn(EscapeGame owner, Transform parent, float x, float y, float length, RailRole role=RailRole.Standard)
        {
            var go = Art.Node(parent, "MagneticRail", x, y).gameObject;
            go.layer = Layers.Rail;

            var rail = go.AddComponent<MagneticAcceleratorRail>();
            rail.game = owner;
            rail.role=role;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(length, 0.72f);
            col.isTrigger = true;

            var art = owner.fx.art;
            Art.Shape(go.transform, art.box, 0f, -0.06f, length, 0.16f, Art.Ink, 3);
            Art.Shape(go.transform, art.box, 0f, 0.04f, length, 0.065f, Art.NeonPurple * 1.3f, 4);
            Art.Shape(go.transform, art.glow, 0f, 0f, length * 1.05f, 1.35f, new Color(0.76f, 0.26f, 1f, 0.30f), 2);
            return rail;
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!game || !game.Active) return;
            if (!other.TryGetComponent(out KineticRunner r)) return;
            // A runner on the lower track must deliberately leave the floor.
            if (role==RailRole.Relay && !rider && (r.Grounded || r.Body.position.y<1.45f)) return;
            if (r==released || r.InFlight || r.Body.linearVelocity.y > 7f) return;
            rider=r;
            r.Rail=this;
            if (r.core && r.core.Anchored)
            {
                Vector2 p = r.Body.position;
                game.fx.Shockwave(p, Art.Signal, 5.5f);
                game.fx.Sparks(p, Art.NeonPurple, 18);
                game.fx.HitStop(0.04f);
                r.core.Slam();
                r.Impulse(new Vector2(r.Facing * 9f, -14f));
                r.Body.gravityScale=KineticRunner.Gravity;
                r.Rail=null;
                released=r;
                rider = null;
                return;
            }

            if (role==RailRole.Express) game.RideExpress();
            if (role==RailRole.Relay) game.TakeRoomRail();
            var v = r.Body.linearVelocity;
            // Never lock an impact recoil into a sustained backwards rail ride.
            float dir = Mathf.Abs(r.MoveInput) > .1f ? Mathf.Sign(r.MoveInput) :
                Mathf.Abs(v.x) > 1f ? Mathf.Sign(v.x) : r.Facing;
            r.Body.gravityScale = 0f;
            float targetY = transform.position.y + 0.92f;
            float pullY = (targetY - r.Body.position.y) * 14f;
            r.Body.linearVelocity = new Vector2(Mathf.MoveTowards(v.x, dir * 21f, Time.fixedDeltaTime * 55f), Mathf.Clamp(pullY, -6f, 6f));

            sparkTimer -= Time.fixedDeltaTime;
            if (sparkTimer <= 0f)
            {
                game.fx.RailSparks(new Vector2(r.Body.position.x,transform.position.y+.08f),r.Body.linearVelocity);
                sparkTimer = 0.045f;
            }
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent(out KineticRunner r)) return;
            if (r==released) released=null;
            if (r==rider)
            {
                if (r.Rail==this)
                {
                    r.Rail=null;
                    if (!r.InFlight) r.Body.gravityScale=KineticRunner.Gravity;
                }
                rider = null;
            }
        }
    }
}
