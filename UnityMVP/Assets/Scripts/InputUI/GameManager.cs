using System;
using UnityEngine;
using UnityEngine.EventSystems;
using CurvePlatformer.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CurvePlatformer.InputUI
{
    /// <summary>
    /// Handles Tactical Pause (slow-motion time dilation while holding Space)
    /// and 2D raycast selection of CurvePlatform instances during Tactical Pause.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
        private const float NormalTimeScale = 1.0f;
        private const float DefaultFixedDeltaTime = 0.02f;

        public static GameManager Instance { get; private set; }

        [Header("Time Control (Tactical Pause)")]
        [Tooltip("Time.timeScale applied while holding the Space key.")]
        [Range(0.01f, 1f)]
        [SerializeField] private float tacticalTimeScale = 0.05f;

        [Header("Raycast Selection")]
        [Tooltip("Camera used for ScreenPointToRay. Falls back to Camera.main if unassigned.")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Physics2D layer mask used when picking CurvePlatform objects.")]
        [SerializeField] private LayerMask selectionLayerMask = Physics2D.DefaultRaycastLayers;

        [Tooltip("Maximum ray distance for Physics2D.GetRayIntersection.")]
        [SerializeField] private float maxRayDistance = Mathf.Infinity;

        [Tooltip("Prevent clicks over Unity UI windows (e.g., DevTools panels) from altering world selection.")]
        [SerializeField] private bool ignoreClicksOverUI = true;

        [Header("Selection Highlight (Fallback Visual)")]
        [Tooltip("Apply Neon Green SpriteRenderer tint directly when a platform is selected.")]
        [SerializeField] private bool applyBuiltInHighlight = true;

        [SerializeField] private Color selectedHighlightColor = new Color(0.224f, 1f, 0.078f, 1f); // Neon Green (#39FF14)

        [Header("Runtime State (Read-Only)")]
        [SerializeField] private CurvePlatform selectedPlatform;
        [SerializeField] private bool isTacticalPauseActive;

        private SpriteRenderer highlightedRenderer;
        private Color originalRendererColor = Color.white;
        private bool hasStoredOriginalColor;

        /// <summary>Fired whenever Tactical Pause turns on (true) or off (false).</summary>
        public event Action<bool> OnTacticalPauseChanged;

        /// <summary>Fired whenever the selected CurvePlatform changes (null on deselect).</summary>
        public event Action<CurvePlatform> OnPlatformSelected;

        /// <summary>Currently selected CurvePlatform, or null if none is selected.</summary>
        public CurvePlatform SelectedPlatform => selectedPlatform;

        /// <summary>True while Tactical Pause slow-motion is active.</summary>
        public bool IsTacticalPauseActive => isTacticalPauseActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            RestoreNormalTime();
        }

        private void Update()
        {
            UpdateTacticalPause();

            if (isTacticalPauseActive && PollPrimaryClickDown())
            {
                TryPickPlatformAtPointer();
            }
        }

        private void OnDisable()
        {
            RestoreNormalTime();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            RestoreNormalTime();
        }

        /// <summary>
        /// Explicitly selects a CurvePlatform and updates highlight and listeners.
        /// </summary>
        public void SelectPlatform(CurvePlatform platform)
        {
            if (platform == null)
            {
                DeselectPlatform();
                return;
            }

            if (selectedPlatform == platform)
            {
                return;
            }

            RestoreHighlightedPlatformColor();

            selectedPlatform = platform;
            ApplyHighlightToPlatform(selectedPlatform);

            OnPlatformSelected?.Invoke(selectedPlatform);
        }

        /// <summary>
        /// Clears the active platform selection and restores its original visual color.
        /// </summary>
        public void DeselectPlatform()
        {
            if (selectedPlatform == null)
            {
                return;
            }

            RestoreHighlightedPlatformColor();
            selectedPlatform = null;

            OnPlatformSelected?.Invoke(null);
        }

        private void UpdateTacticalPause()
        {
            bool spaceHeld = PollTacticalPauseHeld();

            if (spaceHeld && !isTacticalPauseActive)
            {
                EnterTacticalPause();
            }
            else if (!spaceHeld && isTacticalPauseActive)
            {
                ExitTacticalPause();
            }
        }

        private void EnterTacticalPause()
        {
            isTacticalPauseActive = true;
            Time.timeScale = tacticalTimeScale;
            Time.fixedDeltaTime = DefaultFixedDeltaTime * Time.timeScale;

            OnTacticalPauseChanged?.Invoke(true);
        }

        private void ExitTacticalPause()
        {
            RestoreNormalTime();
            OnTacticalPauseChanged?.Invoke(false);
        }

        private void RestoreNormalTime()
        {
            isTacticalPauseActive = false;
            Time.timeScale = NormalTimeScale;
            Time.fixedDeltaTime = DefaultFixedDeltaTime;
        }

        private void TryPickPlatformAtPointer()
        {
            if (ignoreClicksOverUI && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 pointerScreenPos = GetPointerScreenPosition();
            Ray ray = cam.ScreenPointToRay(pointerScreenPos);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray, maxRayDistance, selectionLayerMask);

            if (hit.collider != null)
            {
                CurvePlatform hitPlatform = hit.collider.GetComponentInParent<CurvePlatform>();
                if (hitPlatform != null)
                {
                    SelectPlatform(hitPlatform);
                    return;
                }
            }

            DeselectPlatform();
        }

        private void ApplyHighlightToPlatform(CurvePlatform platform)
        {
            if (!applyBuiltInHighlight || platform == null)
            {
                return;
            }

            SpriteRenderer sr = platform.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = platform.GetComponentInChildren<SpriteRenderer>();
            }

            if (sr == null)
            {
                return;
            }

            highlightedRenderer = sr;
            originalRendererColor = sr.color;
            hasStoredOriginalColor = true;
            sr.color = selectedHighlightColor;
        }

        private void RestoreHighlightedPlatformColor()
        {
            if (hasStoredOriginalColor && highlightedRenderer != null)
            {
                highlightedRenderer.color = originalRendererColor;
            }

            highlightedRenderer = null;
            hasStoredOriginalColor = false;
        }

        private bool PollTacticalPauseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.isPressed)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKey(KeyCode.Space))
            {
                return true;
            }
#endif
            return false;
        }

        private bool PollPrimaryClickDown()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetMouseButtonDown(0))
            {
                return true;
            }
#endif
            return false;
        }

        private Vector3 GetPointerScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pos = mouse.position.ReadValue();
                return new Vector3(pos.x, pos.y, 0f);
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.mousePosition;
#else
            return Vector3.zero;
#endif
        }
    }
}
