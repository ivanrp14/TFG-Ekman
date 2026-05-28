using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class ClipboardSmoothFollower : MonoBehaviour
    {
        [SerializeField] private Transform followTarget;
        [SerializeField] private Vector3 localPositionOffset = new Vector3(0f, 0f, 0.14f);
        [SerializeField] private Vector3 localEulerOffset = new Vector3(50f, 0f, 0f);
        [SerializeField, Min(0f)] private float positionDelaySeconds = 0.08f;
        [SerializeField, Min(0f)] private float rotationDelaySeconds = 0.08f;
        [SerializeField] private bool detachFromParentOnAwake = true;
        [SerializeField] private bool snapOnEnable = true;

        private Vector3 _positionVelocity;
        private bool _hasSnapped;

        private void Awake()
        {
            ResolveFollowTarget();

            if (detachFromParentOnAwake && transform.parent != null)
            {
                transform.SetParent(null, true);
            }
        }

        private void OnEnable()
        {
            _positionVelocity = Vector3.zero;

            if (snapOnEnable)
            {
                SnapToTarget();
            }
        }

        private void LateUpdate()
        {
            ResolveFollowTarget();

            if (followTarget == null)
            {
                return;
            }

            var targetPosition = followTarget.TransformPoint(localPositionOffset);
            var targetRotation = followTarget.rotation * Quaternion.Euler(localEulerOffset);
            var deltaTime = Time.unscaledDeltaTime;

            if (!_hasSnapped || positionDelaySeconds <= 0f)
            {
                transform.position = targetPosition;
            }
            else
            {
                transform.position = Vector3.SmoothDamp(
                    transform.position,
                    targetPosition,
                    ref _positionVelocity,
                    positionDelaySeconds,
                    Mathf.Infinity,
                    deltaTime);
            }

            if (!_hasSnapped || rotationDelaySeconds <= 0f)
            {
                transform.rotation = targetRotation;
            }
            else
            {
                var t = 1f - Mathf.Exp(-deltaTime / rotationDelaySeconds);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, t);
            }

            _hasSnapped = true;
        }

        [ContextMenu("Snap To Target")]
        public void SnapToTarget()
        {
            ResolveFollowTarget();

            if (followTarget == null)
            {
                return;
            }

            transform.position = followTarget.TransformPoint(localPositionOffset);
            transform.rotation = followTarget.rotation * Quaternion.Euler(localEulerOffset);
            _positionVelocity = Vector3.zero;
            _hasSnapped = true;
        }

        [ContextMenu("Capture Current Offset")]
        public void CaptureCurrentOffset()
        {
            ResolveFollowTarget();

            if (followTarget == null)
            {
                return;
            }

            localPositionOffset = followTarget.InverseTransformPoint(transform.position);
            localEulerOffset = (Quaternion.Inverse(followTarget.rotation) * transform.rotation).eulerAngles;
        }

        private void ResolveFollowTarget()
        {
            if (followTarget == null && transform.parent != null)
            {
                followTarget = transform.parent;
            }
        }
    }
}
