using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Hackathon Core Physics Platform:
    /// Evaluates a mutable 3-keyframe AnimationCurve in FixedUpdate and moves a Kinematic Rigidbody2D
    /// exclusively via Rigidbody2D.MovePosition so real physical momentum transfers upon collision.
    /// Computes sampled SI peak velocity (v_max m/s) and peak acceleration (a_max m/s^2),
    /// and slows cleanly with Dual-Time Sandevistan (WorldTimeScale)!
    /// </summary>
    public sealed class KineticCurvePlatform : MonoBehaviour
    {
        public EscapeGame game;
        public string label = "KINETIC LIFT";
        public Vector2 startPos;
        public Vector2 endPos;
        public float duration = 2.6f;
        public AnimationCurve movementCurve;
        public float midTime = 0.5f;
        public float midValue = 0.5f;

        public Rigidbody2D Body { get; private set; }
        public Vector2 CurrentVelocity { get; private set; }
        public float PeakVelocityMs { get; private set; }
        public float PeakAccelMs2 { get; private set; }
        public bool Selected { get; private set; }

        SpriteRenderer rimRenderer, coreRenderer;
        LineRenderer railLine;
        float elapsed;
        int pingPongDir = 1;
        public bool IsLauncher { get; private set; }
        public float CommittedRange { get; private set; }
        public float CommittedGravity { get; private set; }
        public void Commit()
        {
            CommittedRange=Range;
            CommittedGravity=-Physics2D.gravity.y*KineticRunner.Gravity;
        }

        public bool Released { get; private set; }
        public float Gap { get; private set; }
        public float Landing => startPos.x + Gap;
        public float Target => Landing + 2.5f;
        public bool Assisted { get; private set; }
        // Long landings trade the immediate impulse for a reserve dash.
        public float ReserveTarget => Landing + 5.5f;
        public bool ReserveBand => Mathf.Abs(Range-Gap-5.5f) <= .95f;
        public bool Bullseye => Mathf.Abs(Range - Gap - 2.5f) <= 1f;
        public void Skip() { Released = true; }
        public Vector2 LaunchVelocity => (endPos - startPos).normalized * Mathf.Min(30.5f, PeakVelocityMs);
        public float Range => LaunchVelocity.x * Mathf.Max(0f,
            2f * LaunchVelocity.y / (-Physics2D.gravity.y * KineticRunner.Gravity) - 0.02f);
        public bool ClearsGap => Range >= Gap + 0.5f;
        LineRenderer preview;

        public void ConfigureLauncher(float gap)
        {
            Gap = gap;
            IsLauncher = true;
            // The pad drives a non-solid launch field. The roof supports the player.
            GetComponent<BoxCollider2D>().enabled = false;
            preview = game.fx.Line(transform.parent, 0.065f, Art.NeonLavender);
            preview.sortingOrder = 16;
            preview.positionCount = 41;
            preview.enabled = false;
            RebuildCurve();
        }

        public void TuneForDistrict()
        {
            // Peak derivative of smoothstep is 1.5. Aim two metres past the far edge.
            float speed = Mathf.Sqrt((Gap + 2.5f)
                * -Physics2D.gravity.y * KineticRunner.Gravity / 0.96f);
            SetMiddleKeyframe(1.5f * (endPos - startPos).magnitude / (duration * speed), 1f);
            Assisted = true;
        }

        public void Release(KineticRunner runner)
        {
            if (CommittedRange<=0) Commit();
            Released = true;
            preview.enabled = false;
            runner.Launch(LaunchVelocity);
            game.fx.Shockwave(runner.Body.position, Art.NeonLavender, 4.2f);
        }

        public void DrawPath()
        {
            if (!preview) return;
            preview.positionCount = 41;
            preview.enabled = Selected && !Released;
            preview.startColor = preview.endColor = ReserveBand ? Color.cyan : Bullseye ? Art.SafeGreen : ClearsGap ? Art.NeonLavender : Art.Signal;
            var v = LaunchVelocity;
            var origin = new Vector2(startPos.x, 0.92f);
            for (int i = 0; i < preview.positionCount; ++i)
            {
                float t = i * 0.05f;
                Vector2 point = origin + v * t + 0.5f * Physics2D.gravity * KineticRunner.Gravity * t * (t + 0.02f);
                preview.SetPosition(i, point);
                if (point.y < 0.92f) { preview.positionCount = i + 1; break; }
            }
        }

        public static KineticCurvePlatform Spawn(
            EscapeGame owner, Transform parent, string title,
            Vector2 from, Vector2 to, Vector2 size, float cycleDuration,
            float initialMidTime = 0.5f, float initialMidValue = 0.85f)
        {
            var go = Art.Node(parent, title, from.x, from.y).gameObject;
            go.layer = Layers.Ground;

            var plat = go.AddComponent<KineticCurvePlatform>();
            plat.game = owner;
            plat.label = title;
            plat.startPos = from;
            plat.endPos = to;
            plat.duration = Mathf.Max(0.4f, cycleDuration);
            plat.midTime = Mathf.Clamp(initialMidTime, 0.1f, 0.9f);
            plat.midValue = Mathf.Clamp(initialMidValue, -0.4f, 1.5f);
            plat.RebuildCurve();

            var rb = plat.Body = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.useFullKinematicContacts = true;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;

            var art = owner.fx.art;
            plat.coreRenderer = Art.Shape(go.transform, art.box, 0f, 0f, size.x, size.y, Art.Ink, 3);
            plat.rimRenderer = Art.Shape(go.transform, art.box, 0f, size.y * 0.5f - 0.03f, size.x, 0.075f, Art.NeonPurple, 4);
            Art.Shape(go.transform, art.box, 0f, -size.y * 0.5f + 0.03f, size.x * 0.88f, 0.035f, new Color(0.76f, 0.26f, 1f, 0.55f), 4);
            Art.Shape(go.transform, art.glow, 0f, 0f, size.x * 1.45f, size.y * 3.8f, new Color(0.76f, 0.26f, 1f, 0.22f), 2);

            plat.railLine = owner.fx.Line(parent, 0.03f, new Color(0.76f, 0.26f, 1f, 0.36f));
            plat.railLine.enabled = true;
            plat.railLine.sortingOrder = 0;
            plat.railLine.SetPosition(0, from);
            plat.railLine.SetPosition(1, to);

            return plat;
        }

        public void SetSelected(bool active)
        {
            Selected = active;
            DrawPath();
            if (rimRenderer)
                rimRenderer.color = active ? Art.NeonLavender * 1.5f : Art.NeonPurple;
            if (railLine)
            {
                Color c = active ? Art.NeonLavender : new Color(0.76f, 0.26f, 1f, 0.36f);
                railLine.startColor = railLine.endColor = c;
                railLine.startWidth = railLine.endWidth = active ? 0.055f : 0.03f;
            }
        }

        public void SetMiddleKeyframe(float newMidTime, float newMidValue)
        {
            Assisted = false;
            midTime = Mathf.Clamp(newMidTime, 0.1f, IsLauncher ? 0.65f : 0.9f);
            midValue = Mathf.Clamp(newMidValue, IsLauncher ? 0.65f : -0.4f, IsLauncher ? 1f : 1.5f);
            RebuildCurve();
        }

        void RebuildCurve()
        {
            Keyframe[] keys =
            {
                new Keyframe(0f, 0f),
                new Keyframe(midTime, midValue),
                new Keyframe(1f, 1f)
            };
            movementCurve = new AnimationCurve(keys);
            if (!IsLauncher) movementCurve.SmoothTangents(1, 0f);

            // Sampled SI kinematics derivatives: v_max (m/s) and a_max (m/s^2)
            float spanMeters = Vector2.Distance(startPos, endPos);
            const int samples = 160;
            float dt = duration / samples;
            float maxV = 0f, maxA = 0f;
            float prevS = movementCurve.Evaluate(0f) * spanMeters;
            float prevV = 0f;
            for (int i = 1; i <= samples; i++)
            {
                float s = movementCurve.Evaluate(i / (float)samples) * spanMeters;
                float v = (s - prevS) / dt;
                float a = (v - prevV) / dt;
                if (!IsLauncher || i / (float)samples <= midTime)
                    maxV = Mathf.Max(maxV, IsLauncher ? v : Mathf.Abs(v));
                if (i > 1) maxA = Mathf.Max(maxA, Mathf.Abs(a));
                prevS = s;
                prevV = v;
            }
            PeakVelocityMs = maxV;
            PeakAccelMs2 = maxA;
            DrawPath();
        }

        void FixedUpdate()
        {
            if (!game || (!game.Active && !game.InIntro) || !Body) return;

            if (IsLauncher && (!Released || elapsed >= duration)) return;
            float ws = game.clock ? game.clock.WorldTimeScale : 1f;
            elapsed += Time.fixedDeltaTime * pingPongDir * ws;
            if (elapsed >= duration)
            {
                elapsed = duration;
                pingPongDir = -1;
            }
            else if (elapsed <= 0f)
            {
                elapsed = 0f;
                pingPongDir = 1;
            }

            float normalizedT = Mathf.Clamp01(elapsed / duration);
            float evaluated = movementCurve.Evaluate(normalizedT);
            Vector2 targetPos = Vector2.LerpUnclamped(startPos, endPos, evaluated);

            float fdt = Mathf.Max(0.0001f, Time.fixedDeltaTime);
            // A live edit can displace the target by metres. Slew to it without a one-frame impulse spike.
            targetPos = Vector2.MoveTowards(Body.position, targetPos, 28f * fdt * ws);
            CurrentVelocity = (targetPos - Body.position) / fdt;

            Body.MovePosition(targetPos);

            if (rimRenderer && !Selected)
            {
                float heat = Mathf.Clamp01(CurrentVelocity.magnitude / 14f);
                rimRenderer.color = Color.Lerp(Art.NeonPurple, Art.Signal * 1.4f, heat);
            }
        }

        void OnCollisionEnter2D(Collision2D hit)
        {
            if (!game || !game.Active) return;
            float speed = CurrentVelocity.magnitude;
            if (speed < 3.2f) return;

            if (hit.collider.TryGetComponent(out KineticRunner runner))
            {
                Vector2 boost = CurrentVelocity * 0.65f;
                if (boost.y > 2.2f) boost.y = Mathf.Clamp(boost.y, 4.5f, 16f);
                runner.Impulse(boost);
                if (speed > 5.5f)
                {
                    game.fx.Shockwave(hit.GetContact(0).point, Art.NeonPurple, 2.8f);
                    game.fx.Impact(hit.GetContact(0).point, speed * 0.85f);
                    game.fx.Popup(hit.GetContact(0).point + Vector2.up * 0.7f, $"+{boost.magnitude:0.0} m/s LAUNCH", Art.NeonLavender);
                    if (game.audioFx) game.audioFx.PlayDash();
                }
            }
            else if (hit.rigidbody && hit.rigidbody.bodyType == RigidbodyType2D.Dynamic)
            {
                hit.rigidbody.AddForce(CurrentVelocity * hit.rigidbody.mass * 0.78f, ForceMode2D.Impulse);
            }
        }
    }
}
