using UnityEngine;

namespace KineticShadow.Escape
{
    /// A short look ahead in game time. The real contact solver still decides whether a dodge succeeds.
    public sealed class ReflexWindow
    {
        public const float Horizon = .32f;
        public const float Window = .145f;
        readonly EscapeGame game;
        readonly LineRenderer path, clearance;
        KineticBolt bolt;
        Agent foe;
        float until, cooldown, flashUntil, observed;
        bool active, projectile;
        int attempted;
        public bool Live => active;
        public bool IsBolt => projectile;
        public Vector2 Offset { get; private set; }
        public float Eta { get; private set; }
        public float Shift { get; private set; }
        public bool Ready => Live && Eta <= Window;
        public bool Early => Time.time < flashUntil;
        public int Returns { get; private set; }
        public ReflexWindow(EscapeGame owner)
        {
            game = owner;
            path = owner.fx.Line(owner.transform, .042f, Art.Signal);
            clearance = owner.fx.Line(owner.transform, .065f, Art.SafeGreen);
            path.sortingOrder = clearance.sortingOrder = 27;
        }

        public void Reset()
        {
            End();
            cooldown = flashUntil = 0;
            attempted = -1;
            if (game.Retries == 0) Returns = 0;
        }

        void End()
        {
            if (active) cooldown = Time.time + 1.35f;
            active = game.clock.Focus = path.enabled = clearance.enabled = false;
            bolt = null;
            foe = null;
        }

        public void Cancel() { if (active) End(); }

        public void Observe(KineticBolt incoming, Rigidbody2D body)
        {
            if (!game.Active || Time.time < cooldown || (active && incoming != bolt)) return;
            Inspect(body, incoming, null);
        }

        public void Observe(Agent agent)
        {
            if (!game.Active || Time.time < cooldown || (active && agent != foe)) return;
            Inspect(agent.Body, null, agent);
        }

        void Inspect(Rigidbody2D body, KineticBolt incoming, Agent agent)
        {
            var r = game.runner;
            if (r.Invulnerable || r.core.Phased || r.core.Siphoning || (agent && r.combat.Parrying) || r.InFlight) return;
            bool shot = incoming != null;
            Vector2 p = r.Body.position;
            Vector2 d = body.position - p;
            Vector2 v = body.linearVelocity - r.Body.linearVelocity;
            if (d.sqrMagnitude > 121 || Vector2.Dot(d,v)>=0) return;
            // Vertical capsule plus bolt radius. Agent reach includes the attacking arm.
            float width = shot ? r.Hull.size.x*.5f + .075f : .78f;
            float half = shot ? (r.Hull.size.y-r.Hull.size.x)*.5f : .37f;
            float relativeG = (shot ? 0f : body.gravityScale) - (r.Grounded ? 0f : r.Body.gravityScale);
            if (!shot && Mathf.Abs(body.linearVelocity.y)<.4f) relativeG -= body.gravityScale;
            float eta = 0;
            Vector2 hit = default;
            for (int i=1; i<=32; i++)
            {
                float t = i * .01f;
                Vector2 q = d + v*t + Physics2D.gravity * (.5f * relativeG * t * t);
                float y = Mathf.Max(0, Mathf.Abs(q.y-r.Hull.offset.y)-half);
                if (q.x*q.x + y*y > width*width) continue;
                hit = q;
                eta = t;
                break;
            }
            if (eta <= 0 || (!active && eta < .055f)) return;
            Vector2 contact = body.position + body.linearVelocity*eta;
            if (shot && Physics2D.Linecast(body.position,contact,Layers.Solid)) return;
            if (!shot && Physics2D.Linecast(body.position,p,1 << Layers.Ground)) return;
            if (!active)
            {
                active = game.clock.Focus = true;
                projectile = shot;
                until = Time.time + Mathf.Min(Horizon,eta) + .07f;
                bolt = incoming;
                foe = agent;
                game.audioFx.PlayAlert();
            }
            Offset = d;
            observed = Time.time;
            Eta = eta;
            // Signed displacement of the courier's centre needed to clear the predicted line.
            float below = hit.y - half - width - r.Hull.offset.y - .06f;
            float above = hit.y + half + width - r.Hull.offset.y + .06f;
            Shift = shot && r.Grounded && hit.y > .04f && !r.Low ? below : above;
            path.enabled = clearance.enabled = true;
            path.startColor = path.endColor = Ready ? Art.SafeGreen : Art.Signal;
            path.SetPosition(0,body.position);
            path.SetPosition(1,contact);
            clearance.SetPosition(0,p+Vector2.right*.55f);
            clearance.SetPosition(1,p+Vector2.right*.55f+Vector2.up*Shift);
        }

        public void Tick()
        {
            if (!active) return;
            if (Time.time-observed > .045f || Time.time >= until || game.runner.core.Phased || (projectile ? !bolt || !bolt.Hostile : !foe || foe.Dead))
                End();
        }

        public bool Capture()
        {
            if (!Live || !projectile || !bolt || !bolt.Hostile || game.Reserve) return false;
            if (!Ready || Early)
            {
                if (!Early) flashUntil=Time.time+.06f;
                return false;
            }
            bolt.Absorb();
            game.BankDash();
            game.fx.Shockwave(game.runner.Body.position,Color.cyan,2.3f);
            End();
            return true;
        }

        public bool Intercept()
        {
            if (!active) return false;
            if (!Ready || Time.time < flashUntil)
            {
                if (attempted != Time.frameCount) flashUntil = Time.time + .06f;
                attempted = Time.frameCount;
                return true;
            }
            Vector2 point = game.runner.Body.position;
            if (projectile && bolt && bolt.Hostile) bolt.Reflect();
            else if (!projectile && foe && !foe.Dead)
            {
                foe.Strike(60, new Vector2(Mathf.Sign(Offset.x)*14f, 5f), true);
            }
            else { End(); return false; }
            Returns++;
            game.runner.rig.Attack(Offset.normalized, 1);
            game.runner.AwardFlowTrick(projectile ? "REDIRECT" : "COUNTER");
            game.audioFx.PlayCounter(projectile);
            if(!game.Training) game.Cue(projectile ? "Redirected" : "Countered",.8f);
            game.fx.Shockwave(point, Art.SafeGreen, 2.5f);
            End();
            return true;
        }
    }
}
