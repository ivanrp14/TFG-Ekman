using Lean.Transition;
using UnityEngine;

public sealed class LeanUIPanelAnimator : MonoBehaviour
{
    [SerializeField] private bool playOnEnable;
    [SerializeField] private float duration = 0.24f;
    [SerializeField] private Vector2 enterOffset = new Vector2(0f, -18f);
    [SerializeField] private float startScale = 0.985f;

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;
    private Vector2 _baseAnchoredPosition;
    private Vector3 _baseScale;
    private bool _hasBasePose;

    private void Awake()
    {
        CacheBasePose();
    }

    private void OnEnable()
    {
        if (!Application.isPlaying)
        {
            CacheBasePose();
            return;
        }

        CacheBasePose();
        if (playOnEnable)
        {
            PlayIn();
        }
    }

    private void OnDisable()
    {
        RestoreBasePose();
    }

    public void PlayIn()
    {
        CacheBasePose();

        if (_rectTransform == null || _canvasGroup == null)
        {
            return;
        }

        _canvasGroup.alpha = 0f;
        _canvasGroup.blocksRaycasts = true;
        _canvasGroup.interactable = true;
        _rectTransform.anchoredPosition = _baseAnchoredPosition + enterOffset;
        transform.localScale = _baseScale * startScale;

        _canvasGroup.alphaTransition(1f, duration, LeanEase.Smooth);
        _rectTransform.anchoredPositionTransition(_baseAnchoredPosition, duration, LeanEase.Decelerate);
        transform.localScaleTransition(_baseScale, duration, LeanEase.BackOut);
    }

    private void CacheBasePose()
    {
        if (_rectTransform == null)
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        if (_canvasGroup == null)
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (_rectTransform == null)
        {
            return;
        }

        if (!_hasBasePose)
        {
            _baseAnchoredPosition = _rectTransform.anchoredPosition;
            _baseScale = transform.localScale;
            _hasBasePose = true;
        }
    }

    private void RestoreBasePose()
    {
        if (!_hasBasePose)
        {
            return;
        }

        if (_rectTransform != null)
        {
            _rectTransform.anchoredPosition = _baseAnchoredPosition;
        }

        transform.localScale = _baseScale;

        if (_canvasGroup != null)
        {
            _canvasGroup.alpha = 1f;
        }
    }
}
