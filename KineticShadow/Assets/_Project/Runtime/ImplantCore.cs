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

    /// <summary>
    /// Tactical 1-2 Implant Loadout Core:
    /// The runner equips ONLY 1 or 2 chosen cyberware implants before the run:
    /// - Slot 1 (game.implantA): triggered with SHIFT or 1
    /// - Slot 2 (game.implantB, optional -1): triggered with E or 2
    /// Each module is tuned to dramatically reshape physics, survival, and speed-run routes!
    /// </summary>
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
            new Module("Slipstream","Slow world time to 12% while YOU move at 100%+ speed with trajectory arcs & momentum banking.",18,3.6f,3.6f,
                c=>c.EngageSlipstream(),c=>c.ReleaseSlipstream()),
            new Module("Phase-Shift","Turn intangible to pass cleanly through Riot Shields, glass walls, lasers, and hostile bullets.",18,3.2f,1.45f,
                c=>c.Phase(true),c=>c.Phase(false)),
            new Module("Momentum Siphon","Convert enemy or bullet impact into a massive forward velocity surge + instant takedown.",16,3.2f,2.4f,
                c=>c.EngageSiphon(),c=>c.Siphoning=false),
            new Module("Density Anchor","10x mass (720 kg) meteor drop that shatters barriers, flattens squads, and derails rails explosively.",16,2.4f,1.3f,
                c=>c.Anchor(),c=>c.ReleaseAnchor()),
            new Module("Grav-Tether","Fire a spring-physics grapple to overhead trusses to swing high over patrols and wide chasms.",14,2.0f,1.6f,
                c=>c.Hook(),c=>c.Unhook()),
            new Module("Kinetic Repulsor","Directional shockwave cone that reflects sniper bolts back at drones and blasts squads away.",18,2.8f,0.20f,
                c=>c.Repulse(),c=>c.wave.enabled=false)
        };

        readonly float[] ready = new float[6], ends = new float[6];
        public float Energy { get; private set; } = 100f;
        public bool Phased { get; private set; }
        public bool Siphoning { get; private set; }
        public bool Anchored { get; private set; }
        public bool Tethered => joint && joint.enabled;
        public Vector2 AnchorPoint => Tethered ? joint.connectedAnchor : Vector2.zero;

        public void AdjustCable(float delta)
        {
            if (!Tethered || Mathf.Abs(delta) < 0.0001f) return;
            joint.distance = Mathf.Clamp(joint.distance + delta, 1.8f, 12.5f);
        }

        public void ReleaseGrapple(bool slingshot)
        {
            if (!Tethered) return;
            Vector2 v = runner.Body.linearVelocity;
            Vector2 anchor = joint.connectedAnchor;
            End(4);
            if (slingshot)
            {
                Vector2 radial = (runner.Body.position - anchor).normalized;
                Vector2 tangent = new Vector2(-radial.y, radial.x);
                if (tangent.x * runner.Facing < 0f) tangent = -tangent;
                float speed = Mathf.Max(v.magnitude, 11.5f);
                Vector2 launch = tangent * Mathf.Min(16.5f, speed * 1.18f) + Vector2.up * 4.4f;
                if (launch.x * runner.Facing < 5.5f) launch.x = runner.Facing * Mathf.Max(7.2f, Mathf.Abs(v.x));
                launch.y = Mathf.Clamp(launch.y, 7.5f, 13.8f);
                runner.Body.linearVelocity = launch;
                runner.game.fx.Shockwave(runner.Body.position, Art.NeonLavender, 3.0f);
                runner.rig.SpawnSpriteGhost(Art.NeonPurple, 0.9f);
            }
        }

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
            aura = Art.Shape(transform, runner.game.fx.art.glow, 0, 0, 4.8f, 4.8f, new Color(0.76f, 0.26f, 1f, 0.85f), -1);
            aura.enabled = false;
        }

        public float[] RemainingCooldowns()
        {
            var result=new float[ready.Length];
            for(int i=0;i<ready.Length;i++) result[i]=Mathf.Max(0,ready[i]-timer);
            return result;
        }
        public void RestoreCharge(float energy,float[] remaining)
        {
            Energy=energy;
            for(int i=0;i<ready.Length;i++) ready[i]=timer+remaining[i];
        }

        public float Charge(int i) => (i < 0 || i >= modules.Length) ? 0f : Mathf.Clamp01(1f - (ready[i] - timer) / modules[i].Cooldown);
        public bool Live(int i) => (i >= 0 && i < modules.Length) && ends[i] > 0f;

        public bool TriggerOrToggle(int i)
        {
            if (i < 0 || i >= modules.Length) return false;
            // Allow toggling Slipstream (0) or Grav-Tether (4) off cleanly early!
            if (Live(i) && (i == 0 || i == 4)) { End(i); return true; }
            return Trigger(i);
        }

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
            Energy = Mathf.Min(100f, Energy + dt * 14.5f);
            for (int i = 0; i < modules.Length; i++)
                if (Live(i) && timer >= ends[i]) End(i);
        }

        void Update()
        {
            if (!runner.game.Active) return;
            Tick(Time.deltaTime);
            var k = Keyboard.current;
            if (k != null && !runner.game.Training && !runner.game.ReflexLessonActive)
            {
                // Strictly respect the player's 1-2 equipped implants!
                int slotA = runner.game.implantA;
                int slotB = runner.game.implantB;
                if (k.leftShiftKey.wasPressedThisFrame || k.digit1Key.wasPressedThisFrame)
                    TriggerOrToggle(slotA);
                if (k.eKey.wasPressedThisFrame || k.digit2Key.wasPressedThisFrame)
                {
                    if (slotB >= 0) TriggerOrToggle(slotB);
                    else if (!runner.InFlight && !runner.game.reflex.Live) TriggerOrToggle(4);
                }
                if (k.gKey.wasPressedThisFrame && Tethered && !runner.game.reflex.Live && !runner.game.ResponseThisFrame) End(4);
            }
            aura.enabled = Siphoning || Phased || Live(0);
            if (Tethered)
            {
                Vector2 hand = runner && runner.rig ? runner.rig.GrappleHandPosition : (Vector2)transform.position;
                cable.SetPosition(0, hand);
                cable.SetPosition(1, joint.connectedAnchor);
            }
        }

        void End(int i)
        {
            if (!Live(i)) return;
            ends[i] = 0f;
            modules[i].Release(this);
        }

        void OnDisable()
        {
            if (!runner) return;
            for (int i = 0; i < modules.Length; i++) End(i);
        }

        bool EngageSlipstream()
        {
            runner.game.clock.Slow = true;
            if (runner.game.audioFx) runner.game.audioFx.PlaySlipstream(true);
            runner.game.fx.SlipstreamBurst(runner.Body.position);
            return true;
        }

        void ReleaseSlipstream()
        {
            runner.game.clock.Slow = false;
            if (runner.game.audioFx) runner.game.audioFx.PlaySlipstream(false);
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonLavender, 3.6f);
        }

        bool Phase(bool on)
        {
            Phased = on;
            runner.Hull.excludeLayers = on ? priorMask | (1 << Layers.Destructible) | (1 << Layers.Projectile) : priorMask;
            if (on)
            {
                if (runner.game.audioFx) runner.game.audioFx.PlayDash();
                runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 3.2f);
                runner.game.fx.Popup(runner.Body.position + Vector2.up * 1.1f, "PHASE-SHIFT", Art.NeonLavender);
            }
            return true;
        }

        bool EngageSiphon()
        {
            Siphoning = true;
            if (runner.game.audioFx) runner.game.audioFx.PlayUI();
            runner.game.fx.Popup(runner.Body.position + Vector2.up * 1.1f, "SIPHON ARMED", Art.NeonPurple);
            return true;
        }

        public void Siphon(Agent target, float impulse)
        {
            target.Body.linearVelocity = Vector2.zero;
            runner.Body.AddForce(Vector2.right * runner.Facing * Mathf.Max(15f, impulse), ForceMode2D.Impulse);
            target.Strike(999f, Vector2.zero);
            if (runner.game.audioFx) runner.game.audioFx.PlayDash();
            runner.game.fx.Shockwave(runner.Body.position, Art.Signal, 4.6f);
            runner.AwardFlowTrick("KINETIC SIPHON", 0.9f);
            runner.game.fx.HitStop(0.045f);
            End(2);
        }

        bool Anchor()
        {
            if (runner.Grounded || Tethered) return false;
            Anchored = true;
            runner.Body.mass = baseMass * 10f; // 720 kg!
            runner.Body.gravityScale = KineticRunner.Gravity * 5f;
            runner.Impulse(Vector2.down * (10.5f + Mathf.Max(0f, runner.Body.linearVelocity.y)));
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 2.8f);
            runner.game.fx.Popup(runner.Body.position + Vector2.up * 1.1f, "MASS: 720 kg", Art.Signal);
            return true;
        }

        void ReleaseAnchor()
        {
            Anchored = false;
            runner.Body.mass = baseMass;
            runner.Body.gravityScale = KineticRunner.Gravity;
        }

        public void Slam(float fallSpeed = 0f)
        {
            if (!Anchored) return;
            float slamEk = runner.MassKg * (runner.Body.linearVelocity.x * runner.Body.linearVelocity.x + fallSpeed * fallSpeed) / 2000f;
            End(3);
            if (runner.game.audioFx) runner.game.audioFx.PlaySlam();
            runner.game.fx.Shockwave(runner.Body.position, Art.Signal, 6.8f);
            runner.game.fx.Shockwave(runner.Body.position, Art.NeonPurple, 4.4f);
            runner.game.fx.Popup(runner.Body.position + Vector2.up * 1.0f, $"720 kg SLAM // {slamEk:0.0} kJ", Art.Signal);
            runner.AwardFlowTrick("METEOR SLAM", 0.7f);
            runner.game.fx.HitStop(0.05f);
            CombatSystem.Pulse(runner.game, runner.Body.position, 5.8f, 28f);
        }

        bool Hook()
        {
            if (Anchored) return false;
            Vector2 castDir = new Vector2(runner.Facing * 0.72f, 0.70f).normalized;
            var hit = Physics2D.Raycast(runner.Body.position, castDir, 16f, 1 << Layers.Anchor);
            if (!hit) hit = Physics2D.Raycast(runner.Body.position, Vector2.up, 16f, 1 << Layers.Anchor);
            if (!hit) return false;
            joint = gameObject.AddComponent<SpringJoint2D>();
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedAnchor = hit.point;
            joint.autoConfigureDistance = false;
            joint.distance = hit.distance * 0.70f;
            joint.frequency = 2.4f;
            joint.dampingRatio = 0.48f;
            cable.enabled = true;
            runner.Impulse(new Vector2(runner.Facing * 4.2f, 4.2f));
            if (runner.game.audioFx) runner.game.audioFx.PlayGrapple();
            runner.game.fx.Sparks(hit.point, Art.NeonPurple, 12);
            runner.AwardFlowTrick("GRAV-SWING", 0.55f);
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
            var hits = Physics2D.OverlapCircleAll(origin, 7.2f, (1 << Layers.Projectile) | (1 << Layers.Squad) | (1 << Layers.Destructible));
            foreach (var hit in hits)
            {
                Vector2 delta = ((Vector2)hit.bounds.center - origin).normalized;
                if (Vector2.Dot(delta, axis) < 0.48f) continue;
                if (hit.TryGetComponent(out KineticBolt bolt)) bolt.Reflect();
                if (hit.GetComponentInParent<Agent>() is Agent npc) npc.Strike(48f, delta * 28f + Vector2.up * 6f);
                if (hit.TryGetComponent(out KineticProp prop)) prop.ApplyKineticHit(delta * 24f + Vector2.up * 5f);
                if (hit.TryGetComponent(out Breakable glass)) glass.TryShatter(110f, delta * 18f, true);
            }
            if (runner.game.audioFx) runner.game.audioFx.PlaySlam();
            runner.game.fx.Shockwave(origin + axis * 1.4f, Art.NeonPurple, 5.8f);
            runner.game.fx.Impact(origin, 11f, -axis);
            wave.enabled = true;
            for (int i = 0; i < 17; i++)
                wave.SetPosition(i, (Vector3)origin + Quaternion.Euler(0, 0, (i - 8) * 6.6f) * (Vector3)axis * 6.4f);
            return true;
        }
    }
}
