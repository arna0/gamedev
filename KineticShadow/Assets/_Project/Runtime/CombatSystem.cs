using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

namespace KineticShadow.Escape
{
    public interface IWeapon
    {
        string Name { get; }
        float Recovery { get; }
        float RecoilMomentumNs { get; }
        bool Heavy { get; }
        void Fire(CombatSystem owner, Vector2 direction);
    }

    /// <summary>
    /// Physics-driven modular combat with EXACT SI Conservation-of-Momentum weapon recoil:
    /// Delta-V = -RecoilMomentumNs / runner.MassKg (so 720 kg Density Anchor reduces recoil by 10x!),
    /// directional melee combos, and Dual Ballistic Trajectory Preview during Sandevistan!
    /// </summary>
    public sealed class CombatSystem : MonoBehaviour
    {
        sealed class Weapon : IWeapon
        {
            public string Name { get; }
            public float Recovery { get; }
            public float RecoilMomentumNs { get; }
            public bool Heavy { get; }
            readonly System.Action<CombatSystem, Vector2> action;

            public Weapon(string label, float recovery, float recoilNs, bool heavy, System.Action<CombatSystem, Vector2> use)
            {
                Name = label; Recovery = recovery; RecoilMomentumNs = recoilNs; Heavy = heavy; action = use;
            }

            public void Fire(CombatSystem owner, Vector2 direction)
            {
                action(owner, direction);
                // Exact SI Conservation of Momentum: p_player = -p_bullet => deltaV = -RecoilMomentumNs / massKg
                float deltaV = RecoilMomentumNs / Mathf.Max(10f, owner.runner.MassKg);
                owner.runner.Impulse(-direction * deltaV);
                if (owner.runner.game.audioFx) owner.runner.game.audioFx.PlayShot(Heavy);
                owner.runner.game.fx.Impact(owner.Origin, deltaV * 1.15f, -direction);
            }
        }

        public readonly IWeapon[] kit = {
            new Weapon("Pneumatic Burst-Pistol", 0.30f, 160f, false, (c, d) => c.StartCoroutine(c.Burst(d))),
            new Weapon("Arc-Shotgun", 0.65f, 840f, true, (c, d) => {
                for (int i = -2; i <= 2; i++)
                    c.Shoot(Quaternion.Euler(0, 0, i * 5.5f) * (Vector3)d, Shot.Arc);
                c.runner.game.fx.Shockwave(c.Origin + d * 0.6f, Art.NeonPurple, 2.5f);
            }),
            new Weapon("Rail-Slug Carbine", 0.78f, 460f, true, (c, d) => {
                c.Shoot(d, Shot.Rail);
                c.runner.game.fx.Shockwave(c.Origin + d * 0.5f, Art.NeonLavender, 2.1f);
            }),
            new Weapon("Monowire Whip", 0.48f, 90f, false, (c, d) => c.Whip(d)),
            new Weapon("Kinetic Disruptor Charge", 1.05f, 135f, false, (c, d) => c.Shoot(d, Shot.Charge))
        };

        KineticRunner runner;
        LineRenderer wire, bulletArc, recoilArc;
        float next, meleeReady, wireUntil, parryUntil;
        public bool Parrying => Time.unscaledTime < parryUntil;

        public void Init(KineticRunner owner)
        {
            runner = owner;
            wire = owner.game.fx.Line(transform, 0.04f, Art.NeonLavender);
            wire.positionCount = 10;

            bulletArc = owner.game.fx.Line(transform, 0.045f, new Color(1f, 0.18f, 0.36f, 0.88f));
            bulletArc.positionCount = 18;
            bulletArc.sortingOrder = 14;

            recoilArc = owner.game.fx.Line(transform, 0.052f, new Color(0.76f, 0.28f, 1f, 0.94f));
            recoilArc.positionCount = 22;
            recoilArc.sortingOrder = 14;
        }

        void Update()
        {
            if (!runner.game.Active)
            {
                if (bulletArc) bulletArc.enabled = false;
                if (recoilArc) recoilArc.enabled = false;
                return;
            }
            if (Time.unscaledTime >= wireUntil) wire.enabled = false;

            UpdateSandevistanTrajectories();

            var k = Keyboard.current;
            var mouse = Mouse.current;
            if (k != null && k.qKey.wasPressedThisFrame)
            {
                runner.game.weapon = (runner.game.weapon + 1) % kit.Length;
                if (runner.game.audioFx) runner.game.audioFx.PlayUI();
            }
            if (k != null && k.fKey.wasPressedThisFrame || mouse != null && mouse.rightButton.wasPressedThisFrame) Melee();
            if (mouse != null && mouse.leftButton.isPressed && !runner.game.IsPointerOverCurveUI) Fire(runner.game.aim);
        }

        void UpdateSandevistanTrajectories()
        {
            bool show = runner.game.clock && runner.game.clock.Slow;
            bulletArc.enabled = show;
            recoilArc.enabled = show;
            if (!show) return;

            var w = kit[runner.game.weapon];
            Vector2 dir = runner.game.aim.sqrMagnitude > 0.001f ? runner.game.aim.normalized : Vector2.right * runner.Facing;
            Vector2 start = Origin + dir * 0.45f;
            bool isCharge = runner.game.weapon == 4;
            float projSpeed = runner.game.weapon == 2 ? 55f : isCharge ? 14f : 32f;
            Vector2 projVel = dir * projSpeed;
            Vector2 projG = isCharge ? Physics2D.gravity * 1.7f : Vector2.zero;

            for (int i = 0; i < 18; i++)
            {
                float t = i * (isCharge ? 0.06f : 0.018f);
                Vector2 pt = start + projVel * t + 0.5f * projG * t * t;
                bulletArc.SetPosition(i, pt);
            }

            // Exact Conservation-of-Momentum predicted player launch arc (Delta-V = -p_bullet / MassKg)!
            Vector2 pStart = runner.Body.position;
            float deltaV = w.RecoilMomentumNs / Mathf.Max(10f, runner.MassKg);
            Vector2 postVel = runner.Body.linearVelocity - dir * deltaV;
            Vector2 playerG = Physics2D.gravity * runner.Body.gravityScale;
            for (int i = 0; i < 22; i++)
            {
                float t = i * 0.045f;
                Vector2 pt = pStart + postVel * t + 0.5f * playerG * t * t;
                recoilArc.SetPosition(i, pt);
            }
        }

        public bool Fire(Vector2 direction)
        {
            if (Time.unscaledTime < next || !runner.game.Active) return false;
            var weapon = kit[runner.game.weapon];
            weapon.Fire(this, direction.normalized);
            next = Time.unscaledTime + weapon.Recovery * (runner.game.clock.Slow ? 0.65f : 1f);
            runner.rig.Attack(direction, 0);
            return true;
        }

        IEnumerator Burst(Vector2 dir)
        {
            for (int i = 0; i < 3; i++)
            {
                Shoot(dir, Shot.Burst);
                yield return new WaitForSecondsRealtime(0.055f);
            }
        }

        public Vector2 Origin => runner.Body.position + Vector2.up * (runner.Low ? -0.46f : 0.36f);

        void Shoot(Vector2 dir, Shot kind)
        {
            Color flashCol = kind == Shot.Rail ? Art.NeonPurple : Art.Signal;
            runner.game.fx.Flash(Origin + dir * 0.5f, flashCol);
            runner.game.fx.Sparks(Origin + dir * 0.45f, flashCol, 5);
            KineticBolt.Spawn(runner.game, Origin + dir * 0.42f, dir, kind, null);
        }

        public static float Momentum(float mass, Vector2 velocity) => 10f + mass * velocity.magnitude;

        public void Melee()
        {
            if (Time.unscaledTime < meleeReady || !runner.game.Active) return;
            meleeReady = Time.unscaledTime + 0.30f;
            parryUntil = Time.unscaledTime + 0.22f;
            int style = runner.Low ? 2 : runner.Grounded ? 1 : 3;
            Vector2 fDir = Vector2.right * runner.Facing;
            runner.rig.Attack(fDir, style);
            if (runner.game.audioFx) runner.game.audioFx.PlayMelee();
            float impulse = Momentum(runner.Body.mass, runner.Body.linearVelocity);

            foreach (var a in runner.game.director.units)
            {
                if (!a || a.Dead) continue;
                Vector2 delta = a.Body.position - runner.Body.position;
                float forward = delta.x * runner.Facing;
                if (forward < -0.35f || forward > 2.65f || Mathf.Abs(delta.y) > 1.75f) continue;
                if (runner.core.Siphoning) runner.core.Siphon(a, impulse);
                else
                {
                    float resistance = a.Heavy ? 0.25f : 1f;
                    a.Strike(impulse * 3.2f * resistance, new Vector2(runner.Facing * impulse, style == 3 ? -5f : 5.5f) * resistance, style == 2);
                    runner.game.fx.Sparks(a.Body.position, Art.NeonPurple, 12);
                    runner.game.fx.HitStop(0.035f);
                    if (a.Heavy || impulse > 18f) runner.Impulse(-fDir * Mathf.Min(4.5f, impulse * 0.16f));
                }
            }

            var propHits = Physics2D.OverlapCircleAll(runner.Body.position + fDir * 1.15f, 1.55f, 1 << Layers.Destructible);
            foreach (var c in propHits)
            {
                if (c.TryGetComponent(out KineticProp prop))
                    prop.ApplyKineticHit(new Vector2(runner.Facing * Mathf.Max(14f, impulse * 1.3f), 5.5f));
                else if (c.TryGetComponent(out Breakable glass))
                    glass.TryShatter(runner.MassKg, new Vector2(runner.Facing * Mathf.Max(10f, impulse), 2f), true);
            }
        }

        void Whip(Vector2 dir)
        {
            wire.enabled = true;
            wireUntil = Time.unscaledTime + 0.16f;
            for (int i = 0; i < 10; i++)
            {
                float t = i / 9f;
                wire.SetPosition(i, Origin + dir * 6.5f * t + Vector2.up * Mathf.Sin(t * 6f) * 0.36f);
            }
            foreach (var a in runner.game.director.units)
            {
                if (!a || a.Dead) continue;
                Vector2 delta = a.Body.position - Origin;
                if (delta.magnitude > 6.5f || Vector2.Dot(delta.normalized, dir) < 0.52f) continue;
                a.Disarm();
                a.Strike(26f, -delta.normalized * 7f + Vector2.down * 10f);
                runner.game.fx.Sparks(a.Body.position, Art.NeonLavender, 10);
            }
            foreach (var c in Physics2D.OverlapCircleAll(Origin + dir * 3.2f, 3.2f, 1 << Layers.Destructible))
            {
                if (c.TryGetComponent(out KineticProp prop))
                    prop.ApplyKineticHit(-dir * 12f + Vector2.up * 5f);
            }
        }

        public static void Pulse(EscapeGame game, Vector2 origin, float radius, float force)
        {
            game.fx.Impact(origin, force);
            foreach (var a in game.director.units)
            {
                if (!a || a.Dead) continue;
                Vector2 delta = a.Body.position - origin;
                if (delta.magnitude < radius) a.Strike(85f, (delta.normalized + Vector2.up) * force);
            }
            foreach (var c in Physics2D.OverlapCircleAll(origin, radius, 1 << Layers.Destructible))
            {
                if (c.TryGetComponent(out Breakable glass)) glass.TryShatter(120f, Vector2.up * force * 0.6f, true);
                else if (c.TryGetComponent(out KineticProp prop))
                {
                    Vector2 d = ((Vector2)prop.transform.position - origin).normalized;
                    prop.ApplyKineticHit((d + Vector2.up * 0.6f) * force * 0.9f);
                }
            }
        }
    }
}
