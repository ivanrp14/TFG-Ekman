using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace TfgEkman.UI
{
    public sealed class ProgressBarUI : MonoBehaviour
    {
        [SerializeField] private Image fillImage;
        [SerializeField, Range(0f, 1f)] private float currentProgress;
        [SerializeField] private float animationDuration = 0.4f;
        [SerializeField, Min(0f)] private float slicePixelsPerUnitMultiplier = 7f;

        private float _displayedProgress;
        private Coroutine _animationCoroutine;

        private void Awake()
        {
            ResolveFill();
            ApplySliceSettings();
            _displayedProgress = currentProgress;
            ApplyProgress(_displayedProgress);
        }

        private void OnEnable()
        {
            ResolveFill();
            ApplySliceSettings();
            _displayedProgress = currentProgress;
            ApplyProgress(_displayedProgress);
        }

        public void SetFill(Image fill)
        {
            fillImage = fill;
            ApplySliceSettings();
            ApplyProgress(_displayedProgress);
        }

        public void SetProgress(float normalizedValue)
        {
            currentProgress = Mathf.Clamp01(normalizedValue);
            ResolveFill();

            if (_animationCoroutine != null)
            {
                StopCoroutine(_animationCoroutine);
            }

            _animationCoroutine = StartCoroutine(AnimateProgress(_displayedProgress, currentProgress));
        }

        private IEnumerator AnimateProgress(float from, float to)
        {
            if (animationDuration <= 0f)
            {
                _displayedProgress = to;
                ApplyProgress(_displayedProgress);
                yield break;
            }

            var elapsed = 0f;
            while (elapsed < animationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / animationDuration);
                // Ease out cubic: starts fast, decelerates at the end
                var eased = 1f - (1f - t) * (1f - t) * (1f - t);
                _displayedProgress = Mathf.LerpUnclamped(from, to, eased);
                ApplyProgress(_displayedProgress);
                yield return null;
            }

            _displayedProgress = to;
            ApplyProgress(_displayedProgress);
            _animationCoroutine = null;
        }

        private void ResolveFill()
        {
            if (fillImage != null)
            {
                return;
            }

            Image[] images = GetComponentsInChildren<Image>(true);
            for (int index = 0; index < images.Length; index++)
            {
                if (images[index] != null && images[index].gameObject != gameObject)
                {
                    fillImage = images[index];
                    return;
                }
            }
        }

        private void ApplyProgress(float progress)
        {
            if (fillImage == null)
            {
                return;
            }

            ApplySliceSettings();

            RectTransform fillRect = fillImage.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(progress, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            fillRect.pivot = new Vector2(0f, 0.5f);
        }

        private void ApplySliceSettings()
        {
            ApplySliceSettings(GetComponent<Image>());
            ApplySliceSettings(fillImage);
        }

        private void ApplySliceSettings(Image image)
        {
            if (image == null || image.sprite == null)
            {
                return;
            }

            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = slicePixelsPerUnitMultiplier;
        }
    }
}
