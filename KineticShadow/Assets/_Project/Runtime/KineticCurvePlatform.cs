using UnityEngine;

namespace KineticShadow.Escape
{
    /// <summary>
    /// Hackathon Core Physics Platform:
    /// Evaluates a mutable 3-keyframe AnimationCurve in FixedUpdate and moves a Kinematic Rigidbody2D
    /// exclusively via Rigidbody2D.MovePosition (never transform.position) so real physical momentum
    /// transfers to the player, crates, and enemies upon collision.
    /// Players can select and bend the middle keyframe live during Sandevistan / Tactical Pause!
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
        public bool Selected { get; private set; }

        SpriteRenderer rimRenderer, coreRenderer;
        LineRenderer railLine;
        float elapsed;
        int pingPongDir = 1;
        Vector2 prevPos;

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
            // Pure solid #000000 Limbo silhouette core + glowing neon-purple kinetic rim
            plat.coreRenderer = Art.Shape(go.transform, art.box, 0f, 0f, size.x, size.y, Art.Ink, 3);
            plat.rimRenderer = Art.Shape(go.transform, art.box, 0f, size.y * 0.5f - 0.03f, size.x, 0.075f, Art.NeonPurple, 4);
            Art.Shape(go.transform, art.box, 0f, -size.y * 0.5f + 0.03f, size.x * 0.88f, 0.035f, new Color(0.76f, 0.26f, 1f, 0.55f), 4);
            Art.Shape(go.transform, art.glow, 0f, 0f, size.x * 1.45f, size.y * 3.8f, new Color(0.76f, 0.26f, 1f, 0.22f), 2);

            // Wireframe guide rail showing platform travel path
            plat.railLine = owner.fx.Line(parent, 0.03f, new Color(0.76f, 0.26f, 1f, 0.36f));
            plat.railLine.enabled = true;
            plat.railLine.sortingOrder = 0;
            plat.railLine.SetPosition(0, from);
            plat.railLine.SetPosition(1, to);

            plat.prevPos = from;
            return plat;
        }

        public void SetSelected(bool active)
        {
            Selected = active;
            if (rimRenderer)
            {
                rimRenderer.color = active ? Art.NeonLavender * 1.5f : Art.NeonPurple;
            }
            if (railLine)
            {
                Color c = active ? Art.NeonLavender : new Color(0.76f, 0.26f, 1f, 0.36f);
                railLine.startColor = railLine.endColor = c;
                railLine.startWidth = railLine.endWidth = active ? 0.055f : 0.03f;
            }
        }

        public void SetMiddleKeyframe(float newMidTime, float newMidValue)
        {
            midTime = Mathf.Clamp(newMidTime, 0.1f, 0.9f);
            midValue = Mathf.Clamp(newMidValue, -0.4f, 1.5f);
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
            movementCurve.SmoothTangents(0, 0f);
            movementCurve.SmoothTangents(1, 0f);
            movementCurve.SmoothTangents(2, 0f);
        }

        void FixedUpdate()
        {
            if (!game || !game.Active || !Body) return;

            elapsed += Time.fixedDeltaTime * pingPongDir;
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
            CurrentVelocity = (targetPos - prevPos) / fdt;
            prevPos = targetPos;

            Body.MovePosition(targetPos);

            // Pulse rim brightness proportionally to kinetic speed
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
            if (speed < 3.5f) return;

            if (hit.collider.TryGetComponent(out KineticRunner runner))
            {
                // Transfer real kinetic launch boost proportional to platform velocity!
                Vector2 boost = CurrentVelocity * 0.62f;
                if (boost.y > 2.5f) boost.y = Mathf.Clamp(boost.y, 4f, 15.5f);
                runner.Impulse(boost);
                if (speed > 6.5f)
                {
                    game.fx.Shockwave(hit.GetContact(0).point, Art.NeonPurple, 2.8f);
                    game.fx.Impact(hit.GetContact(0).point, speed * 0.85f);
                }
            }
            else if (hit.rigidbody && hit.rigidbody.bodyType == RigidbodyType2D.Dynamic)
            {
                hit.rigidbody.AddForce(CurrentVelocity * hit.rigidbody.mass * 0.75f, ForceMode2D.Impulse);
            }
        }
    }
}
