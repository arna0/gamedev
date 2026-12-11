using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace KineticShadow.FluidPhysics
{
    /// <summary>
    /// Tactical Pause time-dilation engine.
    /// Smoothly lerps Time.timeScale to 0.05f while Space or Shift is held, dynamically
    /// syncs Time.fixedDeltaTime = 0.02f * Time.timeScale for accurate slow-motion 2D physics,
    /// and notifies audio/UI/weapon systems via OnTimeScaleChanged.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TimeController : MonoBehaviour
    {
        private const float NormalTimeScale = 1.0f;
        private const float DefaultFixedDeltaTime = 0.02f;
        private const float MinSafeTimeScale = 0.01f;

        public static TimeController Instance { get; private set; }

        [Header("Tactical Pause Dilation")]
        [Tooltip("Target Time.timeScale while Tactical Pause is held (5% speed = 0.05f).")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float tacticalTimeScale = 0.05f;

        [Tooltip("Lerp speed (in unscaled time) when ramping into slow-motion.")]
        [Min(1f)]
        [SerializeField] private float slowDownLerpSpeed = 14.0f;

        [Tooltip("Lerp speed (in unscaled time) when returning to real-time 1.0x.")]
        [Min(1f)]
        [SerializeField] private float restoreLerpSpeed = 12.0f;

        [Tooltip("Snap threshold to avoid endless tiny asymptotic lerp updates.")]
        [SerializeField] private float snapEpsilon = 0.001f;

        [Header("Input")]
        [SerializeField] private bool enableBuiltInInput = true;

        private bool isTacticalPauseHeld;
        private float lastBroadcastScale = NormalTimeScale;

        /// <summary>Raised whenever Time.timeScale changes, passing the new Time.timeScale.</summary>
        public event Action<float> OnTimeScaleChanged;

        /// <summary>True while Tactical Pause input is held or time is significantly dilated.</summary>
        public bool IsTacticalPauseActive => isTacticalPauseHeld || Time.timeScale < 0.85f;

        /// <summary>Current Unity Time.timeScale.</summary>
        public float CurrentTimeScale => Time.timeScale;

        /// <summary>Normalized slow-motion intensity: 0 = real-time (1.0f), 1 = full Tactical Pause (0.05f).</summary>
        public float DilationIntensity => Mathf.InverseLerp(NormalTimeScale, tacticalTimeScale, Time.timeScale);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            ApplyTimeScaleImmediate(NormalTimeScale);
        }

        private void Update()
        {
            if (enableBuiltInInput)
            {
                isTacticalPauseHeld = PollTacticalPauseHeld();
            }

            float targetScale = isTacticalPauseHeld ? tacticalTimeScale : NormalTimeScale;
            float lerpRate = isTacticalPauseHeld ? slowDownLerpSpeed : restoreLerpSpeed;

            float nextScale = Mathf.Lerp(
                Time.timeScale,
                targetScale,
                Mathf.Clamp01(Time.unscaledDeltaTime * lerpRate)
            );

            if (Mathf.Abs(nextScale - targetScale) <= snapEpsilon)
            {
                nextScale = targetScale;
            }

            ApplyTimeScale(nextScale);
        }

        private void OnDisable()
        {
            RestoreNormalTimeImmediate();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            RestoreNormalTimeImmediate();
        }

        /// <summary>Allows an external input/UI layer to engage or release Tactical Pause.</summary>
        public void SetTacticalPauseHeld(bool held)
        {
            isTacticalPauseHeld = held;
        }

        public void RestoreNormalTimeImmediate()
        {
            isTacticalPauseHeld = false;
            ApplyTimeScaleImmediate(NormalTimeScale);
        }

        private void ApplyTimeScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, MinSafeTimeScale, NormalTimeScale);
            if (Mathf.Approximately(clamped, Time.timeScale))
            {
                return;
            }

            Time.timeScale = clamped;
            Time.fixedDeltaTime = DefaultFixedDeltaTime * Time.timeScale;

            if (Mathf.Abs(clamped - lastBroadcastScale) > 0.0005f || Mathf.Approximately(clamped, NormalTimeScale) || Mathf.Approximately(clamped, tacticalTimeScale))
            {
                lastBroadcastScale = clamped;
                OnTimeScaleChanged?.Invoke(Time.timeScale);
            }
        }

        private void ApplyTimeScaleImmediate(float scale)
        {
            float clamped = Mathf.Clamp(scale, MinSafeTimeScale, NormalTimeScale);
            Time.timeScale = clamped;
            Time.fixedDeltaTime = DefaultFixedDeltaTime * Time.timeScale;
            lastBroadcastScale = clamped;
            OnTimeScaleChanged?.Invoke(Time.timeScale);
        }

        private bool PollTacticalPauseHeld()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed))
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            if (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                return true;
            }
#endif
            return false;
        }
    }
}
