using Lean.Transition;
using Lean.Transition.Method;
using TMPro;
using TfgEkman.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class LeanUIButtonAnimator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISubmitHandler
{
    [SerializeField] private float hoverScale = 1.03f;
    [SerializeField] private float pressedScale = 0.96f;
    [SerializeField] private float hoverDepth = -10f;
    [SerializeField] private float pressedDepth = 26f;
    [SerializeField] private float duration = 0.1f;
    [SerializeField] private bool styleOptionButton = true;

    private Selectable _selectable;
    private Image _background;
    private TMP_Text _label;
    private Outline _outline;
    private SelectableOptionButton _optionButton;
    private Vector3 _baseScale;
    private bool _hasBaseScale;
    private bool _isHovering;
    private LeanState _scaleTransition;
    private static readonly Color Accent = new Color32(16, 42, 86, 255);
    private static readonly Color White = Color.white;

    private void Awake()
    {
        ResolveReferences();
        CacheBasePose();
        ApplyVisualState(false);
    }

    private void OnEnable()
    {
        ResolveReferences();
        CacheBasePose();
        LeanTransition.OnFinished += HandleTransitionFinished;
        RestoreBaseScale();
        ApplyVisualState(false);
    }

    private void OnDisable()
    {
        LeanTransition.OnFinished -= HandleTransitionFinished;
        StopScaleTransition();
        RestoreBaseScale();
        _isHovering = false;
        ApplyVisualState(false);
    }

    public void ConfigureMotion(float newHoverScale, float newPressedScale, float newHoverDepth, float newPressedDepth, float newDuration)
    {
        hoverScale = newHoverScale;
        pressedScale = newPressedScale;
        hoverDepth = newHoverDepth;
        pressedDepth = newPressedDepth;
        duration = newDuration;
    }

    public void ResetToNormal()
    {
        ResolveReferences();
        CacheBasePose();
        StopScaleTransition();
        RestoreBaseScale();

        _isHovering = false;

        if (_optionButton != null)
        {
            _optionButton.SetSelected(false);
        }

        ApplyVisualState(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanAnimate())
        {
            return;
        }

        _isHovering = true;
        CacheBaseScale();
        ApplyVisualState(true);
        AnimateDepth(hoverDepth, LeanEase.Decelerate);
        AnimateTo(hoverScale, LeanEase.Decelerate);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovering = false;
        ApplyVisualState(false);
        AnimateDepth(0f, LeanEase.Decelerate);
        AnimateTo(1f, LeanEase.Decelerate);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanAnimate())
        {
            return;
        }

        if (!_isHovering)
        {
            CacheBaseScale();
        }

        ApplyVisualState(true);
        AnimateDepth(pressedDepth, LeanEase.Decelerate);
        AnimateTo(pressedScale, LeanEase.Decelerate);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!CanAnimate())
        {
            ApplyVisualState(false);
            AnimateDepth(0f, LeanEase.Decelerate);
            AnimateTo(1f, LeanEase.Decelerate);
            return;
        }

        ApplyVisualState(_isHovering);
        AnimateDepth(_isHovering ? hoverDepth : 0f, LeanEase.BackOut);
        AnimateTo(_isHovering ? hoverScale : 1f, LeanEase.BackOut);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (CanAnimate())
        {
            CacheBaseScale();
            ApplyVisualState(true);
            AnimateDepth(pressedDepth, LeanEase.Decelerate);
            AnimateTo(pressedScale, LeanEase.Decelerate);
            gameObject.EventTransition(() =>
            {
                ApplyVisualState(false);
                AnimateDepth(0f, LeanEase.BackOut);
                AnimateTo(1f, LeanEase.BackOut);
            }, duration);
        }
    }

    private bool CanAnimate()
    {
        if (_selectable == null)
        {
            _selectable = GetComponent<Selectable>();
        }

        return _selectable == null || _selectable.IsInteractable();
    }

    private void AnimateTo(float scale, LeanEase ease)
    {
        CacheBaseScale();
        StopScaleTransition();

        var targetScale = _baseScale * scale;
        if (duration <= 0f)
        {
            transform.localScale = targetScale;
            return;
        }

        _scaleTransition = LeanTransformLocalScale.Register(transform, targetScale, duration, ease);
    }

    private void AnimateDepth(float depth, LeanEase ease)
    {
        // In VR the buttons are hand-placed; hover/press feedback must not move them.
    }

    private void ApplyVisualState(bool highlighted)
    {
        ResolveReferences();

        if (!ShouldUseOptionPalette())
        {
            return;
        }

        var selected = _optionButton != null && _optionButton.IsSelected;
        var useHighlighted = highlighted || selected;

        if (_background != null)
        {
            _background.color = useHighlighted ? Accent : White;
        }

        if (_label != null)
        {
            _label.color = useHighlighted ? White : Accent;
        }

        if (_outline != null)
        {
            _outline.effectColor = Accent;
        }
    }

    private bool ShouldUseOptionPalette()
    {
        if (!styleOptionButton)
        {
            return false;
        }

        var lowerName = gameObject.name.ToLowerInvariant();
        return _optionButton != null ||
               lowerName.StartsWith("rating_") ||
               lowerName.StartsWith("emotion_") ||
               lowerName.StartsWith("option ");
    }

    private void ResolveReferences()
    {
        if (_selectable == null)
        {
            _selectable = GetComponent<Selectable>();
        }

        if (_background == null)
        {
            _background = GetComponent<Image>();
        }

        if (_label == null)
        {
            _label = GetComponentInChildren<TMP_Text>(true);
        }

        if (_outline == null)
        {
            _outline = GetComponent<Outline>();
        }

        if (_optionButton == null)
        {
            _optionButton = GetComponent<SelectableOptionButton>();
        }
    }

    private void CacheBasePose()
    {
        CacheBaseScale();
    }

    private void CacheBaseScale()
    {
        if (!_hasBaseScale)
        {
            _baseScale = transform.localScale;
            _hasBaseScale = true;
        }
    }

    private void RestoreBaseScale()
    {
        if (_hasBaseScale)
        {
            transform.localScale = _baseScale;
        }
    }

    private void StopScaleTransition()
    {
        if (_scaleTransition != null)
        {
            if (_scaleTransition.GetTarget() == transform)
            {
                _scaleTransition.Stop();
            }

            _scaleTransition = null;
        }
    }

    private void HandleTransitionFinished(LeanState state)
    {
        if (state == _scaleTransition)
        {
            _scaleTransition = null;
        }
    }

}
