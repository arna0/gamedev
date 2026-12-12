using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public interface IImplant
    {
        string Name { get; }
        string Hint { get; }
        float Cooldown { get; }
        float Cost { get; }
        float Duration { get; }
        bool Engage(ImplantCore core);
        void Release(ImplantCore core);
    }

    public sealed class ImplantCore : MonoBehaviour
    {
        public sealed class Module : IImplant
        {
            public string Name { get; }
            public string Hint { get; }
            public float Cooldown { get; }
            public float Cost { get; }
            public float Duration { get; }
            readonly System.Func<ImplantCore, bool> start;
            readonly System.Action<ImplantCore> stop;
            public Module(string title, string hint, float cost, float cooldown, float duration,
                System.Func<ImplantCore, bool> begin, System.Action<ImplantCore> end)
            {
                Name = title; Hint = hint; Cost = cost; Cooldown = cooldown; Duration = duration;
                start = begin; stop = end;
            }
            public bool Engage(ImplantCore core) => start(core);
            public void Release(ImplantCore core) => stop(core);
        }

        public readonly IImplant[] modules = {
            new Module("Sandevistan","Slow world time to 12% while moving at hyper-speed with dual ballistic trajectory preview.",20,4.5f,2.8f,
                c=>c.EngageSandevistan(),c=>c.ReleaseSandevistan()),
            new Module("Phase-Shift","Pass cleanly through glass barriers, lasers, and incoming projectiles.",22,4,1.15f,
                c=>c.Phase(true),c=>c.Phase(false)),
            new Module("Momentum Siphon","Convert enemy or projectile collision impulse into explosive forward velocity.",18,4,1.8f,
                c=>c.Siphoning=true,c=>c.Siphoning=false),
            new Module("Density Anchor","10x mass mid-air meteor slam that shatters floors and derails magnetic rails explosively.",18,3,1.2f,
                c=>c.Anchor(),c=>c.ReleaseAnchor()),
            new Module("Grav-Tether","Fire a spring-physics grapple tether to overhead trusses and swing with pendulum momentum.",18,2.8f,1.3f,
                c=>c.Hook(),c=>c.Unhook()),
            new Module("Kinetic Repulsor","Directional shockwave cone that reflects bullets and blasts crates & enemies away.",22,3.5f,.18f,
                c=>c.Repulse(),c=>c.wave.enabled=false)
        };

        readonly float[] ready = new float[6], ends = new float[6];
        public float Energy { get; private set; } = 100;
        public bool Phased { get; private set; }
        public bool Siphoning { get; private set; }
        public bool Anchored { get; private set; }
        public bool Tethered => joint && joint.enabled;

        KineticRunner runner;
        SpringJoint2D joint;
        LineRenderer cable, wave;
        SpriteRenderer aura;
        float baseMass, timer;
        int priorMask;

        public void Init(KineticRunner owner)
        {
            runner = owner;
            baseMass = runner.Body.mass;
            priorMask = runner.Hull.excludeLayers;
            cable = runner.game.fx.Line(transform, 0.036f, Art.NeonPurple);
            wave = runner.game.fx.Line(transform, 0.055f, Art.NeonLavender);
            wave.positionCount = 17;
            aura = Art.Shape(transform, runner.game.fx.art.glow, 0, 0, 4.4f, 4.4f, new Color(0.76f, 0.26f, 1f, 0.85f), -1);
            aura.enabled = false;
        }

        public float Charge(int i) => Mathf.Clamp01(1 - (ready[i] - timer) / modules[i].Cooldown);
        public bool Live(int i) => ends[i] > 0;

        public bool Trigger(int i)
        {
            if (!runner.game.Active || i < 0 || i >= modules.Length || timer < ready[i] || Live(i)) return false;
            var m = modules[i];
            if (Energy < m.Cost || !m.Engage(this)) return false;
            Energy -= m.Cost;
            ready[i] = timer + m.Cooldown;
            ends[i] = timer + m.Duration;
            if (i != 0) runner.game.fx.Flash(transform.position, Art.NeonPurple);
            return true;
        }

        public void Tick(float dt)
        {
            timer += dt;
            Energy = Mathf.Min(100, Energy + dt * 11f);
            for (int i = 0; i < modules.Length; i++)
                if (Live(i) && timer >= ends[i]) End(i);
        }

        void Update()
        {
            if (!runner.game.Active) return;
            Tick(Time.unscaledDeltaTime);
            var k = Keyboard.current;
            if (k != null)
            {
                for (int i = 0; i < 6; i++)
                    if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) Trigger(i);
                if (k.eKey.wasPressedThisFrame) Trigger(runner.game.implant);
                if (k.leftShiftKey.wasPressedThisFrame)
                {
                    if (Live(0)) End(0);
                    else Trigger(0);
                }
                if (k.gKey.wasPressedThisFrame && Tethered) End(4);
            }
            aura.enabled = Siphoning || Phased || Live(0);
            if (Tethered)
            {
                cable.SetPosition(0, transform.position);
                cable.SetPosition(1, joint.connectedAnchor);
            }
        }

        void End(int i)
        {
            if (!Live(i)) return;
            ends[i] = 0;
            modules[i].Release(this);
        }

        void OnDisable()
        {
            if (!runner) return;
            for (int i = 0; i < modules.Length; i++) End(i);
        }

        bool EngageSandevistan()
        {
            runner.game.clock.Slow = true;
            runner.game.fx.SandevistanBurst(runner.Body.position);
            return true;
        }

        void ReleaseSandevistan()
        {
            runner.game.clock.Slow = false;
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonLavender, 3.2f);
        }

        bool Phase(bool on)
        {
            Phased = on;
            runner.Hull.excludeLayers = on ? priorMask | (1 << Layers.Destructible) | (1 << Layers.Projectile) : priorMask;
            if (on) runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 3.0f);
            return true;
        }

        public void Siphon(Agent target, float impulse)
        {
            target.Body.linearVelocity = Vector2.zero;
            runner.Body.AddForce(Vector2.right * runner.Facing * Mathf.Max(14f, impulse), ForceMode2D.Impulse);
            target.Strike(999, Vector2.zero);
            runner.game.fx.Shockwave(runner.Body.position, Art.Signal, 4.2f);
            runner.game.fx.HitStop(0.045f);
            End(2);
        }

        bool Anchor()
        {
            if (runner.Grounded || Tethered) return false;
            Anchored = true;
            runner.Body.mass = baseMass * 10f;
            runner.Body.gravityScale = KineticRunner.Gravity * 5f;
            runner.Impulse(Vector2.down * (10f + Mathf.Max(0f, runner.Body.linearVelocity.y)));
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 2.5f);
            return true;
        }

        void ReleaseAnchor()
        {
            Anchored = false;
            runner.Body.mass = baseMass;
            runner.Body.gravityScale = KineticRunner.Gravity;
        }

        public void Slam()
        {
            if (!Anchored) return;
            End(3);
            runner.game.fx.Shockwave(runner.Body.position, Art.Signal, 6.0f);
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 4.0f);
            runner.game.fx.HitStop(0.05f);
            CombatSystem.Pulse(runner.game, runner.Body.position, 5.2f, 26f);
        }

        bool Hook()
        {
            if (Anchored) return false;
            Vector2 castDir = new Vector2(runner.Facing * 0.72f, 0.70f).normalized;
            var hit = Physics2D.Raycast(runner.Body.position, castDir, 15f, 1 << Layers.Anchor);
            if (!hit) hit = Physics2D.Raycast(runner.Body.position, Vector2.up, 15f, 1 << Layers.Anchor);
            if (!hit) return false;
            joint = gameObject.AddComponent<SpringJoint2D>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = hit.point;
            joint.autoConfigureDistance = false;
            joint.distance = hit.distance * 0.72f;
            joint.frequency = 2.2f;
            joint.dampingRatio = 0.50f;
            cable.enabled = true;
            runner.Impulse(new Vector2(runner.Facing * 3.5f, 3.8f));
            runner.game.fx.Sparks(hit.point, Art.NeonPurple, 10);
            return true;
        }

        void Unhook()
        {
            if (joint) { joint.enabled = false; Destroy(joint); }
            cable.enabled = false;
        }

        bool Repulse()
        {
            Vector2 origin = runner.Body.position, axis = runner.game.aim;
            var hits = Physics2D.OverlapCircleAll(origin, 6.8f, (1 << Layers.Projectile) | (1 << Layers.Squad) | (1 << Layers.Destructible));
            foreach (var hit in hits)
            {
                Vector2 delta = ((Vector2)hit.bounds.center - origin).normalized;
                if (Vector2.Dot(delta, axis) < 0.52f) continue;
                if (hit.TryGetComponent(out KineticBolt bolt)) bolt.Reflect();
                if (hit.GetComponentInParent<Agent>() is Agent npc) npc.Strike(45, delta * 26f + Vector2.up * 6f);
                if (hit.TryGetComponent(out KineticProp prop)) prop.ApplyKineticHit(delta * 22f + Vector2.up * 5f);
                if (hit.TryGetComponent(out Breakable glass)) glass.Shatter(delta * 18f);
            }
            runner.game.fx.Shockwave(origin + axis * 1.4f, Art.NeonPurple, 5.2f);
            runner.game.fx.Impact(origin, 11f, -axis);
            wave.enabled = true;
            for (int i = 0; i < 17; i++)
                wave.SetPosition(i, (Vector3)origin + Quaternion.Euler(0, 0, (i - 8) * 6.6f) * (Vector3)axis * 6.0f);
            return true;
        }
    }
}
