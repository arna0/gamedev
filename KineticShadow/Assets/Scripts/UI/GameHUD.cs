using UnityEngine;
using TMPro;
using KineticShadow.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.UI
{
    /// <summary>
    /// Minimalist in-game Canvas HUD for KINETIC SHADOW.
    /// - Positions a razor-thin crosshair RectTransform smoothly at the mouse cursor.
    /// - Renders a dynamic bottom-left velocity readout ("VEL: 14.2 m/s") directly from
    ///   the Player's Rigidbody2D velocity magnitude.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameHUD : MonoBehaviour
    {
        [Header("Player Physics Reference")]
        [Tooltip("Player Rigidbody2D sampled for the live velocity meter. Auto-located via PlayerController if unassigned.")]
        [SerializeField] private Rigidbody2D playerRigidbody;

        [Header("Minimalist Crosshair (Mouse-Following)")]
        [Tooltip("Parent Canvas containing this HUD.")]
        [SerializeField] private Canvas hudCanvas;

        [Tooltip("RectTransform of the minimalist crosshair graphic (ensure Raycast Target is OFF on crosshair images).")]
        [SerializeField] private RectTransform crosshairRect;

        [SerializeField] private bool hideSystemCursor = true;

        [Header("Bottom-Left Velocity Meter")]
        [Tooltip("Bottom-left anchored monospace TMP_Text displaying e.g. 'VEL: 14.2 m/s'.")]
        [SerializeField] private TMP_Text velocityText;

        [SerializeField] private Color lowSpeedColor = new Color(0.973f, 0.98f, 0.988f, 0.85f); // Crisp White
        [SerializeField] private Color midSpeedColor = new Color(0f, 0.941f, 1f, 1f);            // Neon Cyan
        [SerializeField] private Color highSpeedColor = new Color(1f, 0.165f, 0.235f, 1f);       // Neon Red

        [Min(1f)]
        [SerializeField] private float highSpeedThreshold = 16.0f;

        private RectTransform canvasRect;

        private void Awake()
        {
            if (hudCanvas == null)
            {
                hudCanvas = GetComponentInParent<Canvas>();
            }

            if (hudCanvas != null)
            {
                canvasRect = hudCanvas.GetComponent<RectTransform>();
            }

            ResolvePlayerRigidbody();
        }

        private void OnEnable()
        {
            if (hideSystemCursor)
            {
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            if (hideSystemCursor)
            {
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            UpdateCrosshairPosition();
            UpdateVelocityMeter();
        }

        /// <summary>Binds a spawned Player Rigidbody2D dynamically at runtime.</summary>
        public void BindPlayer(Rigidbody2D targetBody)
        {
            playerRigidbody = targetBody;
        }

        private void UpdateCrosshairPosition()
        {
            if (crosshairRect == null || canvasRect == null)
            {
                return;
            }

            Vector2 mouseScreenPos = GetMouseScreenPosition();
            Camera uiCamera = hudCanvas != null && hudCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? hudCanvas.worldCamera
                : null;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect,
                    mouseScreenPos,
                    uiCamera,
                    out Vector2 localPoint))
            {
                crosshairRect.anchoredPosition = localPoint;
            }
        }

        private void UpdateVelocityMeter()
        {
            if (velocityText == null)
            {
                return;
            }

            if (playerRigidbody == null)
            {
                ResolvePlayerRigidbody();
            }

            float speed = GetPlayerSpeed();
            velocityText.text = $"VEL: {speed:F1} m/s";

            float normalized = Mathf.Clamp01(speed / Mathf.Max(0.1f, highSpeedThreshold));
            velocityText.color = normalized < 0.5f
                ? Color.Lerp(lowSpeedColor, midSpeedColor, normalized * 2f)
                : Color.Lerp(midSpeedColor, highSpeedColor, (normalized - 0.5f) * 2f);
        }

        private float GetPlayerSpeed()
        {
            if (playerRigidbody == null)
            {
                return 0f;
            }

#if UNITY_6000_0_OR_NEWER
            return playerRigidbody.linearVelocity.magnitude;
#else
            return playerRigidbody.velocity.magnitude;
#endif
        }

        private void ResolvePlayerRigidbody()
        {
            if (playerRigidbody != null)
            {
                return;
            }

#if UNITY_2023_1_OR_NEWER
            PlayerController pc = FindFirstObjectByType<PlayerController>();
#else
            PlayerController pc = FindObjectOfType<PlayerController>();
#endif
            if (pc != null)
            {
                playerRigidbody = pc.GetComponent<Rigidbody2D>();
            }
        }

        private static Vector2 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                return mouse.position.ReadValue();
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            Vector3 pos = Input.mousePosition;
            return new Vector2(pos.x, pos.y);
#else
            return Vector2.zero;
#endif
        }
    }
}
