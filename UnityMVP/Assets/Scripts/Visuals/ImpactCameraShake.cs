using System.Collections;
using UnityEngine;
using CurvePlatformer.Core;

namespace CurvePlatformer.Visuals
{
    /// <summary>
    /// Visuals-layer kinetic feedback attached to the Main Camera.
    /// Subscribes to PlayerController.OnPlayerCollisionEnter2D and triggers a proportional
    /// coroutine camera shake whenever a CurvePlatform impacts/launches the player above threshold.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ImpactCameraShake : MonoBehaviour
    {
        [Header("Player Subscription")]
        [Tooltip("PlayerController whose OnCollisionEnter2D event triggers camera shake. Auto-located if unassigned.")]
        [SerializeField] private PlayerController playerController;

        [Header("Impact Force Scaling")]
        [Tooltip("Minimum relative collision velocity required to trigger a camera shake.")]
        [Min(0.1f)]
        [SerializeField] private float impactVelocityThreshold = 5.0f;

        [Tooltip("Relative collision velocity that maps to maximum shake amplitude and duration.")]
        [Min(0.5f)]
        [SerializeField] private float maxImpactVelocity = 20.0f;

        [Header("Shake Parameters (Scaled Proportionally)")]
        [Min(0.01f)]
        [SerializeField] private float minShakeAmplitude = 0.08f;

        [Min(0.01f)]
        [SerializeField] private float maxShakeAmplitude = 0.45f;

        [Min(0.02f)]
        [SerializeField] private float minShakeDuration = 0.08f;

        [Min(0.02f)]
        [SerializeField] private float maxShakeDuration = 0.30f;

        private Coroutine activeShakeCoroutine;
        private Vector3 baseLocalPosition;
        private bool isShaking;
        private bool isSubscribed;

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
        }

        private void OnEnable()
        {
            TrySubscribeToPlayer();
        }

        private void Start()
        {
            TrySubscribeToPlayer();
        }

        private void OnDisable()
        {
            UnsubscribeFromPlayer();
            StopAndRestoreCamera();
        }

        private void OnDestroy()
        {
            UnsubscribeFromPlayer();
        }

        /// <summary>
        /// Triggers a camera shake scaled proportionally to the supplied collision impact velocity.
        /// </summary>
        public void TriggerShakeFromImpact(float impactVelocity)
        {
            if (impactVelocity < impactVelocityThreshold)
            {
                return;
            }

            float denominator = Mathf.Max(0.01f, maxImpactVelocity - impactVelocityThreshold);
            float normalizedForce = Mathf.Clamp01((impactVelocity - impactVelocityThreshold) / denominator);

            float amplitude = Mathf.Lerp(minShakeAmplitude, maxShakeAmplitude, normalizedForce);
            float duration = Mathf.Lerp(minShakeDuration, maxShakeDuration, normalizedForce);

            StartShake(amplitude, duration);
        }

        private void HandlePlayerCollisionEnter2D(Collision2D collision)
        {
            if (collision == null || collision.collider == null)
            {
                return;
            }

            CurvePlatform hitPlatform = collision.collider.GetComponentInParent<CurvePlatform>();
            if (hitPlatform == null)
            {
                return;
            }

            float relativeSpeed = collision.relativeVelocity.magnitude;
            TriggerShakeFromImpact(relativeSpeed);
        }

        private void StartShake(float amplitude, float duration)
        {
            if (!isShaking)
            {
                baseLocalPosition = transform.localPosition;
            }
            else if (activeShakeCoroutine != null)
            {
                StopCoroutine(activeShakeCoroutine);
                transform.localPosition = baseLocalPosition;
            }

            activeShakeCoroutine = StartCoroutine(ShakeRoutine(amplitude, duration));
        }

        private IEnumerator ShakeRoutine(float amplitude, float duration)
        {
            isShaking = true;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                // Use unscaledDeltaTime so Tactical Pause slow-motion does not freeze camera recoil.
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float damper = 1f - progress;
                float currentAmplitude = amplitude * damper * damper;

                Vector2 randomOffset = Random.insideUnitCircle * currentAmplitude;
                transform.localPosition = new Vector3(
                    baseLocalPosition.x + randomOffset.x,
                    baseLocalPosition.y + randomOffset.y,
                    baseLocalPosition.z
                );

                yield return null;
            }

            transform.localPosition = baseLocalPosition;
            isShaking = false;
            activeShakeCoroutine = null;
        }

        private void StopAndRestoreCamera()
        {
            if (activeShakeCoroutine != null)
            {
                StopCoroutine(activeShakeCoroutine);
                activeShakeCoroutine = null;
            }

            if (isShaking)
            {
                transform.localPosition = baseLocalPosition;
                isShaking = false;
            }
        }

        private void TrySubscribeToPlayer()
        {
            if (isSubscribed)
            {
                return;
            }

            if (playerController == null)
            {
#if UNITY_2023_1_OR_NEWER
                playerController = FindFirstObjectByType<PlayerController>();
#else
                playerController = FindObjectOfType<PlayerController>();
#endif
            }

            if (playerController != null)
            {
                playerController.OnPlayerCollisionEnter2D += HandlePlayerCollisionEnter2D;
                isSubscribed = true;
            }
        }

        private void UnsubscribeFromPlayer()
        {
            if (isSubscribed && playerController != null)
            {
                playerController.OnPlayerCollisionEnter2D -= HandlePlayerCollisionEnter2D;
            }

            isSubscribed = false;
        }
    }
}
