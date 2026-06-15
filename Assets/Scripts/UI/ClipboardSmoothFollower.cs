using TMPro;
using UnityEngine;
using UnityEngine.UI;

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
        [Header("Hide button")]
        [SerializeField] private bool createHideButton = true;
        [SerializeField] private Button hideButton;
        [SerializeField] private TMP_Text hideButtonLabel;

        private Vector3 _positionVelocity;
        private bool _hasSnapped;

        private void Awake()
        {
            ResolveFollowTarget();

            if (detachFromParentOnAwake && transform.parent != null)
            {
                transform.SetParent(null, true);
            }

            EnsureHideButton();
        }

        private void OnEnable()
        {
            AppLocalization.LanguageChanged -= RefreshHideButtonLabel;
            AppLocalization.LanguageChanged += RefreshHideButtonLabel;
            RefreshHideButtonLabel();

            _positionVelocity = Vector3.zero;

            if (snapOnEnable)
            {
                SnapToTarget();
            }
        }

        private void OnDisable()
        {
            AppLocalization.LanguageChanged -= RefreshHideButtonLabel;
        }

        private void OnDestroy()
        {
            AppLocalization.LanguageChanged -= RefreshHideButtonLabel;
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

        private void EnsureHideButton()
        {
            if (!createHideButton)
            {
                return;
            }

            if (hideButton == null)
            {
                hideButton = GetComponentInChildren<Button>(true);
                if (hideButton != null &&
                    !hideButton.gameObject.name.ToLowerInvariant().Contains("hide"))
                {
                    hideButton = null;
                }
            }

            if (hideButton == null)
            {
                hideButton = CreateHideButton();
            }

            if (hideButton == null)
            {
                return;
            }

            hideButton.onClick.RemoveListener(HideClipboard);
            hideButton.onClick.AddListener(HideClipboard);

            if (hideButtonLabel == null)
            {
                hideButtonLabel = hideButton.GetComponentInChildren<TMP_Text>(true);
            }

            RefreshHideButtonLabel();
        }

        private Button CreateHideButton()
        {
            var parent = ResolveHideButtonParent();
            if (parent == null)
            {
                return null;
            }

            var buttonObject = new GameObject("ClipboardHideButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);

            var rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-24f, -24f);
            rect.sizeDelta = new Vector2(170f, 52f);

            var image = buttonObject.GetComponent<Image>();
            image.color = new Color32(16, 42, 86, 230);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(buttonObject.transform, false);

            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 4f);
            labelRect.offsetMax = new Vector2(-8f, -4f);

            hideButtonLabel = labelObject.GetComponent<TMP_Text>();
            hideButtonLabel.alignment = TextAlignmentOptions.Center;
            hideButtonLabel.enableAutoSizing = true;
            hideButtonLabel.fontSizeMin = 14f;
            hideButtonLabel.fontSizeMax = 24f;
            hideButtonLabel.color = Color.white;
            hideButtonLabel.raycastTarget = false;

            return button;
        }

        private Transform ResolveHideButtonParent()
        {
            var canvas = GetComponentInChildren<Canvas>(true);
            if (canvas != null)
            {
                return canvas.transform;
            }

            var rect = GetComponentInChildren<RectTransform>(true);
            return rect != null ? rect : transform;
        }

        private void RefreshHideButtonLabel()
        {
            if (hideButtonLabel != null)
            {
                hideButtonLabel.text = AppLocalization.T("clipboard.hide");
            }
        }

        private void HideClipboard()
        {
            gameObject.SetActive(false);
        }
    }
}
