using UnityEngine;

namespace CurvePlatformer.Visuals
{
    /// <summary>
    /// Visuals-layer controller attached to the Player. Dynamically scales TrailRenderer
    /// color (dim blue -> glowing neon red/orange) and width based on Rigidbody2D speed.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TrailRenderer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TrailController : MonoBehaviour
    {
        [Header("Velocity Mapping")]
        [Tooltip("Speed at or below which the trail uses the minimum width and dim blue color.")]
        [Min(0f)]
        [SerializeField] private float minVelocity = 1.5f;

        [Tooltip("Speed at or above which the trail reaches maximum width and full neon red/orange glow.")]
        [Min(0.1f)]
        [SerializeField] private float maxVelocity = 14f;

        [Header("Trail Width")]
        [Min(0.01f)]
        [SerializeField] private float minWidth = 0.08f;

        [Min(0.01f)]
        [SerializeField] private float maxWidth = 0.42f;

        [Tooltip("Width ratio at the tail end of the trail relative to the head width.")]
        [Range(0f, 1f)]
        [SerializeField] private float tailWidthRatio = 0.05f;

        [Header("Cyberpunk Neon Colors (URP HDR-Ready)")]
        [ColorUsage(true, true)]
        [SerializeField] private Color lowVelocityColor = new Color(0.12f, 0.32f, 0.72f, 0.55f); // Dim Blue

        [ColorUsage(true, true)]
        [SerializeField] private Color midVelocityColor = new Color(1.4f, 0.42f, 0.06f, 0.85f);  // Neon Orange (HDR)

        [ColorUsage(true, true)]
        [SerializeField] private Color highVelocityColor = new Color(2.2f, 0.14f, 0.08f, 1.0f);  // Glowing Neon Red (HDR)

        [Header("Smoothing")]
        [Tooltip("Interpolation speed for color and width changes (unscaled so slow-mo stays responsive).")]
        [Min(0.1f)]
        [SerializeField] private float smoothSpeed = 12f;

        private TrailRenderer trailRenderer;
        private Rigidbody2D rb;

        private Gradient runtimeGradient;
        private GradientColorKey[] colorKeys;
        private GradientAlphaKey[] alphaKeys;

        private float currentNormalizedSpeed;

        /// <summary>Current smoothed normalized speed in [0, 1].</summary>
        public float NormalizedSpeed => currentNormalizedSpeed;

        private void Awake()
        {
            trailRenderer = GetComponent<TrailRenderer>();
            rb = GetComponent<Rigidbody2D>();

            runtimeGradient = new Gradient();
            colorKeys = new GradientColorKey[2];
            alphaKeys = new GradientAlphaKey[2];

            ApplyTrailVisuals(0f);
        }

        private void Update()
        {
            float speed = GetPlayerSpeed();
            float range = Mathf.Max(0.01f, maxVelocity - minVelocity);
            float targetNormalized = Mathf.Clamp01((speed - minVelocity) / range);

            float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
            currentNormalizedSpeed = Mathf.Lerp(currentNormalizedSpeed, targetNormalized, t);

            ApplyTrailVisuals(currentNormalizedSpeed);
        }

        private float GetPlayerSpeed()
        {
            if (rb == null)
            {
                return 0f;
            }

#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity.magnitude;
#else
            return rb.velocity.magnitude;
#endif
        }

        private void ApplyTrailVisuals(float normalizedSpeed)
        {
            if (trailRenderer == null)
            {
                return;
            }

            // Dynamic width scaling
            float headWidth = Mathf.Lerp(minWidth, maxWidth, normalizedSpeed);
            trailRenderer.startWidth = headWidth;
            trailRenderer.endWidth = headWidth * tailWidthRatio;

            // Dynamic color transition: Dim Blue (0.0) -> Neon Orange (0.55) -> Glowing Neon Red (1.0)
            Color headColor = normalizedSpeed < 0.55f
                ? Color.Lerp(lowVelocityColor, midVelocityColor, normalizedSpeed / 0.55f)
                : Color.Lerp(midVelocityColor, highVelocityColor, (normalizedSpeed - 0.55f) / 0.45f);

            Color tailColor = new Color(headColor.r, headColor.g, headColor.b, 0f);

            colorKeys[0].color = headColor;
            colorKeys[0].time = 0f;
            colorKeys[1].color = tailColor;
            colorKeys[1].time = 1f;

            alphaKeys[0].alpha = headColor.a;
            alphaKeys[0].time = 0f;
            alphaKeys[1].alpha = 0f;
            alphaKeys[1].time = 1f;

            runtimeGradient.SetKeys(colorKeys, alphaKeys);
            trailRenderer.colorGradient = runtimeGradient;
        }
    }
}
