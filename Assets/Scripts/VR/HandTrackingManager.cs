using UnityEngine;

namespace TfgVrEkman.VR
{
    public sealed class HandTrackingManager : MonoBehaviour
    {
        private string _currentTargetId;
        private float _hoverStartedAt = -1f;

        public float UpdateDwell(string targetId)
        {
            if (_currentTargetId != targetId)
            {
                _currentTargetId = targetId;
                _hoverStartedAt = Time.unscaledTime;
            }

            return _hoverStartedAt < 0f ? 0f : Time.unscaledTime - _hoverStartedAt;
        }

        public bool HasCompletedDwell(string targetId, float requiredSeconds)
        {
            return UpdateDwell(targetId) >= requiredSeconds;
        }

        public void ClearDwell(string targetId = null)
        {
            if (string.IsNullOrEmpty(targetId) || _currentTargetId == targetId)
            {
                _currentTargetId = null;
                _hoverStartedAt = -1f;
            }
        }

        public void TriggerConfirmHaptics()
        {
            Debug.Log("[HandTrackingManager] Haptic pulse requested.");
        }
    }
}
