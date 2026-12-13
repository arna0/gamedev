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
        float until, cooldown, observed;
        Rigidbody2D threat;
        public float RunnerMomentum => Live ? game.runner.MassKg*Mathf.Max(0,Mathf.Sign(Offset.x)*game.runner.Body.linearVelocity.x) : 0;
        public float RequiredMomentum => threat ? threat.mass*60f*Mathf.Max(0,-Mathf.Sign(Offset.x)*threat.linearVelocity.x) : 0;
        public bool CanCounter => Live && threat && RunnerMomentum>RequiredMomentum;
        bool active, projectile;
        public enum Choice { None, Counter, Store }
        public Choice Pending { get; private set; }
        public bool CanDuck => Live && IsBolt && Shift<0 && game.runner.Grounded;
        public int EncounterId { get; private set; }
        public bool TryChoose(Choice choice,int encounterId)
        {
            if (!active || EncounterId!=encounterId || choice==Choice.None || Pending!=Choice.None) return false;
            if (choice==Choice.Store && (!projectile || game.Reserve)) return false;
            if (choice==Choice.Store) return Capture() || Pending==choice;
            return Intercept();
        }

        public bool CanLeap => Live && game.runner.Grounded && !game.runner.Low && Shift>0 &&
            !Physics2D.BoxCast(game.runner.Body.position,new Vector2(.53f,1.66f),0,Vector2.up,Shift,Layers.Solid) &&
            Eta>.13f && KineticRunner.JumpSpeed*(Eta-.02f)
                +.5f*Physics2D.gravity.y*game.runner.Body.gravityScale*Eta*Eta>Shift;
        float holdLowUntil;
        KineticBolt duckingUnder;
        public bool HoldingLow => duckingUnder && duckingUnder.Hostile && Time.time<holdLowUntil;
        public void Duck()
        {
            if (!CanDuck || !game.Relaxed) return;
            Pending=Choice.None;
            duckingUnder=bolt;
            holdLowUntil=Time.time+Eta+.08f;
        }
        public bool Live => active;
        public bool IsBolt => projectile;
        public Vector2 Offset { get; private set; }
        public float Eta { get; private set; }
        public float Shift { get; private set; }
        public bool Ready => Live && Eta <= Window;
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
            cooldown = holdLowUntil = 0;
            duckingUnder=null;
            if (!game.InRoom && game.Retries == 0) Returns = 0;
        }

        void End()
        {
            if (active) cooldown = Time.time + (game.Relaxed ? .38f : 1.35f);
            Pending=Choice.None;
            threat=null;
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
                EncounterId++;
                active = game.clock.Focus = true;
                projectile = shot;
                until = Time.time + Horizon + .07f;
                bolt = incoming;
                foe = agent;
                game.audioFx.PlayAlert();
            }
            threat=body;
            Offset = d;
            observed = Time.time;
            Eta = eta;
            // Signed displacement of the courier's centre needed to clear the predicted line.
            float below = hit.y - half - width - r.Hull.offset.y - .06f;
            float above = hit.y + half + width - r.Hull.offset.y + .06f;
            Shift = shot && r.Grounded && hit.y > .04f && !r.Low ? below : above;
            // Resolve at the first valid physics step, even if several steps
            // run before the next rendered frame. End clears the queued choice.
            if (Ready && Pending!=Choice.None)
            {
                if (Pending==Choice.Store) Capture();
                else Intercept();
                if (!active) return;
            }
            path.enabled = clearance.enabled = true;
            path.startColor = path.endColor = CanCounter ? Art.SafeGreen : Art.Signal;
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
            if (!Ready)
            {
                Pending=Choice.Store;
                return false;
            }
            bolt.Absorb();
            game.BankDash();
            if (!game.Training) game.Notify(GuideKind.Result,"Dash stored. Press C again during cooldown.",1.3f);
            game.fx.Shockwave(game.runner.Body.position,Color.cyan,2.3f);
            End();
            return true;
        }

        public bool Intercept()
        {
            if (!active) return false;
            if (!Ready)
            {
                if (Pending==Choice.None) Pending=Choice.Counter;
                return true;
            }
            Vector2 point = game.runner.Body.position;
            if (!threat || (projectile ? !bolt || !bolt.Hostile : !foe || foe.Dead)) { End(); return false; }
            if (!CanCounter)
            {
                // Contact transfers the opposing impulse. The threat is spent, never returned.
                float incoming=RequiredMomentum;
                float carried=RunnerMomentum;
                if (projectile) bolt.Absorb();
                game.runner.Repel(Mathf.Sign(Offset.x),incoming,carried);
                game.Notify(GuideKind.Result,$"Pushed back    {carried:0} / {incoming:0} N s    Dodge next time");
                if (game.Training) game.RecordTrainingContact();
                End();
                return true;
            }
            if (projectile && bolt && bolt.Hostile) bolt.Reflect();
            else if (!projectile && foe && !foe.Dead)
            {
                foe.Strike(60, new Vector2(Mathf.Sign(Offset.x)*14f, 5f), true);
            }
            else { End(); return false; }
            if (!game.ReflexLessonActive) Returns++;
            game.runner.rig.Attack(Offset.normalized, 1);
            game.runner.rig.ReactToCounter(true);
            if (!game.ReflexLessonActive) game.runner.AwardFlowTrick(projectile ? "REDIRECT" : "COUNTER");
            game.audioFx.PlayCounter(projectile);
            if(!game.Training) game.Notify(GuideKind.Result,projectile ? "Redirected" : "Countered",.85f);
            game.fx.Shockwave(point, Art.SafeGreen, 2.5f);
            End();
            game.clock.ResolveImpulse();
            return true;
        }
    }
}
