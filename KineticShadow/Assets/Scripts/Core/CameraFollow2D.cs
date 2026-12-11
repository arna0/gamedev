using UnityEngine;

namespace KineticShadow.Core
{
    /// <summary>
    /// Smooth velocity-lead 2D orthographic camera tracker for KINETIC SHADOW.
    /// Runs in LateUpdate with unscaled delta support so Tactical Pause remains fluid.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Rigidbody2D targetRigidbody;
        [SerializeField] private Vector3 offset = new Vector3(1.5f, 1.4f, -10f);
        [SerializeField] private float followSmoothness = 6.5f;
        [SerializeField] private float velocityLookAhead = 0.22f;
        [SerializeField] private float maxLookAhead = 3.5f;
        [SerializeField] private float minY = -2.0f;

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector2 vel = Vector2.zero;
            if (targetRigidbody != null)
            {
#if UNITY_6000_0_OR_NEWER
                vel = targetRigidbody.linearVelocity;
#else
                vel = targetRigidbody.velocity;
#endif
            }

            Vector2 lookAhead = Vector2.ClampMagnitude(vel * velocityLookAhead, maxLookAhead);
            Vector3 desired = new Vector3(
                target.position.x + offset.x + lookAhead.x,
                Mathf.Max(minY, target.position.y + offset.y + lookAhead.y * 0.45f),
                offset.z);

            float t = 1f - Mathf.Exp(-followSmoothness * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
        }
    }
}
