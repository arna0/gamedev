using System;
using UnityEngine;
using CurvePlatformer.Core;

namespace CurvePlatformer.InputUI
{
    /// <summary>
    /// Canvas (uGUI) runtime AnimationCurve editor that appears only while a CurvePlatform
    /// is selected. Normalizes the platform's curve to 3 keyframes (Start, Middle, End)
    /// and mutates keyframe index 1 directly from the Inspector-linked sliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CurveEditorUI : MonoBehaviour
    {
        private const float MinMiddleTime = 0.1f;
        private const float MaxMiddleTime = 0.9f;
        private const float MinMiddleValue = -0.5f;
        private const float MaxMiddleValue = 1.5f;

        [Header("Canvas UI References")]
        [Tooltip("Root background panel shown only when a CurvePlatform is selected.")]
        [SerializeField] private GameObject uiPanel;

        [Tooltip("Controls the time (X) of the middle keyframe (index 1), range 0.1 to 0.9.")]
        [SerializeField] private UnityEngine.UI.Slider timeSlider;

        [Tooltip("Controls the value/height (Y) of the middle keyframe (index 1), range -0.5 to 1.5.")]
        [SerializeField] private UnityEngine.UI.Slider valueSlider;

        [Header("Selection Binding")]
        [Tooltip("Optional explicit GameManager reference. Falls back to GameManager.Instance when auto-binding.")]
        [SerializeField] private GameManager gameManager;

        [Tooltip("Automatically subscribe to GameManager.OnPlatformSelected.")]
        [SerializeField] private bool autoBindToGameManager = true;

        private CurvePlatform selectedPlatform;
        private bool isBoundToGameManager;
        private bool isSyncingSliders;

        /// <summary>Fired whenever the player mutates the selected platform's AnimationCurve via the sliders.</summary>
        public event Action<CurvePlatform> OnCurveMutated;

        /// <summary>Currently bound CurvePlatform being edited, or null if hidden.</summary>
        public CurvePlatform SelectedPlatform => selectedPlatform;

        private void Awake()
        {
            ConfigureSliderRanges();
            RegisterSliderListeners();
            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            TryBindToGameManager();
        }

        private void Start()
        {
            TryBindToGameManager();

            if (isBoundToGameManager && gameManager != null)
            {
                SetSelectedPlatform(gameManager.SelectedPlatform);
            }
        }

        private void OnDisable()
        {
            UnbindFromGameManager();
        }

        private void OnDestroy()
        {
            UnbindFromGameManager();
            UnregisterSliderListeners();
        }

        /// <summary>
        /// Binds a selected CurvePlatform to this editor UI (or hides the panel when null).
        /// Ensures the platform's movementCurve has 3 keyframes: Start (0,0), Middle, End (1,1).
        /// </summary>
        public void SetSelectedPlatform(CurvePlatform platform)
        {
            selectedPlatform = platform;

            if (selectedPlatform == null)
            {
                SetPanelVisible(false);
                return;
            }

            Keyframe[] keyframes = EnsureThreeKeyframes(selectedPlatform.movementCurve);
            selectedPlatform.movementCurve = new AnimationCurve(keyframes);

            SyncSlidersFromMiddleKeyframe(keyframes[1]);
            SetPanelVisible(true);
        }

        private void ConfigureSliderRanges()
        {
            if (timeSlider != null)
            {
                timeSlider.minValue = MinMiddleTime;
                timeSlider.maxValue = MaxMiddleTime;
                timeSlider.wholeNumbers = false;
            }

            if (valueSlider != null)
            {
                valueSlider.minValue = MinMiddleValue;
                valueSlider.maxValue = MaxMiddleValue;
                valueSlider.wholeNumbers = false;
            }
        }

        private void RegisterSliderListeners()
        {
            if (timeSlider != null)
            {
                timeSlider.onValueChanged.AddListener(HandleSliderValueChanged);
            }

            if (valueSlider != null)
            {
                valueSlider.onValueChanged.AddListener(HandleSliderValueChanged);
            }
        }

        private void UnregisterSliderListeners()
        {
            if (timeSlider != null)
            {
                timeSlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
            }

            if (valueSlider != null)
            {
                valueSlider.onValueChanged.RemoveListener(HandleSliderValueChanged);
            }
        }

        private void HandleSliderValueChanged(float _)
        {
            if (isSyncingSliders || selectedPlatform == null)
            {
                return;
            }

            Keyframe[] keyframes = EnsureThreeKeyframes(selectedPlatform.movementCurve);

            if (timeSlider != null)
            {
                keyframes[1].time = Mathf.Clamp(timeSlider.value, MinMiddleTime, MaxMiddleTime);
            }

            if (valueSlider != null)
            {
                keyframes[1].value = Mathf.Clamp(valueSlider.value, MinMiddleValue, MaxMiddleValue);
            }

            selectedPlatform.movementCurve = new AnimationCurve(keyframes);
            OnCurveMutated?.Invoke(selectedPlatform);
        }

        private void SyncSlidersFromMiddleKeyframe(Keyframe middleKey)
        {
            isSyncingSliders = true;

            if (timeSlider != null)
            {
                timeSlider.SetValueWithoutNotify(Mathf.Clamp(middleKey.time, MinMiddleTime, MaxMiddleTime));
            }

            if (valueSlider != null)
            {
                valueSlider.SetValueWithoutNotify(Mathf.Clamp(middleKey.value, MinMiddleValue, MaxMiddleValue));
            }

            isSyncingSliders = false;
        }

        private Keyframe[] EnsureThreeKeyframes(AnimationCurve curve)
        {
            if (curve != null && curve.length == 3)
            {
                Keyframe[] existing = curve.keys;
                existing[0].time = 0f;
                existing[0].value = 0f;
                existing[1].time = Mathf.Clamp(existing[1].time, MinMiddleTime, MaxMiddleTime);
                existing[1].value = Mathf.Clamp(existing[1].value, MinMiddleValue, MaxMiddleValue);
                existing[2].time = 1f;
                existing[2].value = 1f;
                return existing;
            }

            float defaultMiddleTime = 0.5f;
            float defaultMiddleValue = 0.5f;

            if (curve != null && curve.length > 0)
            {
                defaultMiddleValue = Mathf.Clamp(curve.Evaluate(defaultMiddleTime), MinMiddleValue, MaxMiddleValue);
            }

            return new[]
            {
                new Keyframe(0f, 0f),
                new Keyframe(defaultMiddleTime, defaultMiddleValue),
                new Keyframe(1f, 1f)
            };
        }

        private void SetPanelVisible(bool visible)
        {
            if (uiPanel != null)
            {
                uiPanel.SetActive(visible);
            }
        }

        private void TryBindToGameManager()
        {
            if (!autoBindToGameManager || isBoundToGameManager)
            {
                return;
            }

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
            }

            if (gameManager != null)
            {
                gameManager.OnPlatformSelected += SetSelectedPlatform;
                isBoundToGameManager = true;
            }
        }

        private void UnbindFromGameManager()
        {
            if (isBoundToGameManager && gameManager != null)
            {
                gameManager.OnPlatformSelected -= SetSelectedPlatform;
            }

            isBoundToGameManager = false;
        }
    }
}
