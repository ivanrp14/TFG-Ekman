using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using TfgEkman.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TfgVrEkman.UI
{
    public sealed class TimedButtonResponse
    {
        public string Value;
        public int NumericValue;
        public int ReactionTimeMs;
        public GameObject Source;
    }

    public sealed class TimedButtonResponseGroup : MonoBehaviour
    {
        [Serializable]
        private sealed class OptionBinding
        {
            public Button button;
            public string value;
            public int numericValue;

            [NonSerialized] public UnityAction ClickAction;
            [NonSerialized] public Graphic TargetGraphic;
            [NonSerialized] public Color BaseColor;
            [NonSerialized] public bool WasInteractable;
            [NonSerialized] public SelectableOptionButton SelectableOption;
        }

        [Header("Buttons")]
        [SerializeField] private Transform buttonsRoot;
        [SerializeField] private bool includeInactiveChildren = true;
        [SerializeField] private bool autoBindChildButtons = true;
        [SerializeField] private OptionBinding[] options = Array.Empty<OptionBinding>();

        [Header("State")]
        [SerializeField] private bool disableAfterResponse = true;
        [SerializeField] private Color selectedColor = new Color(0.85f, 0.94f, 1f, 1f);

        private readonly List<OptionBinding> _runtimeOptions = new List<OptionBinding>();
        private float _startedAt;
        private bool _isWaiting;
        private int _lastActiveOptionCount = -1;

        public event Action<TimedButtonResponse> ResponseSubmitted;

        public bool HasResponse { get; private set; }
        public string LastValue { get; private set; } = string.Empty;
        public int LastNumericValue { get; private set; }
        public int LastReactionTimeMs { get; private set; }
        public GameObject LastSource { get; private set; }

        private void Awake()
        {
            Bind();
        }

        private void OnDestroy()
        {
            Unbind();
        }

        public void BeginResponseWindow()
        {
            EnsureBound();

            HasResponse = false;
            LastValue = string.Empty;
            LastNumericValue = 0;
            LastReactionTimeMs = 0;
            LastSource = null;
            _startedAt = Time.realtimeSinceStartup;
            _isWaiting = true;

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                RestoreOptionState(_runtimeOptions[i]);
            }

            ClearEventSelectionIfOwned();
        }

        public void ClearResponse()
        {
            HasResponse = false;
            LastValue = string.Empty;
            LastNumericValue = 0;
            LastReactionTimeMs = 0;
            LastSource = null;
            _isWaiting = false;
            _lastActiveOptionCount = -1;

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                RestoreOptionState(_runtimeOptions[i]);
            }

            ClearEventSelectionIfOwned();
        }

        public void RefreshBindings()
        {
            Bind();
            _lastActiveOptionCount = -1;
        }

        public void SetNumericScale(int minValue, int maxValue)
        {
            EnsureBound();

            var activeCount = Mathf.Max(0, maxValue - minValue + 1);
            SetActiveOptionCount(activeCount);

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                var value = Mathf.Clamp(minValue + i, minValue, maxValue);
                option.numericValue = value;
                option.value = value.ToString(CultureInfo.InvariantCulture);
            }
        }

        public void SetOptionValues(string[] values)
        {
            SetOptions(values, null, values != null ? values.Length : 0);
        }

        public void SetOptions(string[] values, int[] numericValues, int activeCount)
        {
            EnsureBound();

            SetActiveOptionCount(activeCount);

            if ((values == null || values.Length == 0) && (numericValues == null || numericValues.Length == 0))
            {
                return;
            }

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                var value = values != null && i < values.Length ? values[i] : string.Empty;
                option.value = value;

                if (numericValues != null && i < numericValues.Length && numericValues[i] != 0)
                {
                    option.numericValue = numericValues[i];
                }
                else
                {
                    option.numericValue = TryExtractFirstInteger(value, out var numericValue) ? numericValue : i + 1;
                }
            }
        }

        public void SetActiveOptionCount(int activeCount)
        {
            EnsureBound();
            ClearEventSelectionIfOwned();

            var normalizedCount = Mathf.Clamp(activeCount, 0, _runtimeOptions.Count);
            if (_lastActiveOptionCount == normalizedCount)
            {
                return;
            }

            _lastActiveOptionCount = normalizedCount;
            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (option != null && option.button != null)
                {
                    option.button.gameObject.SetActive(i < normalizedCount);
                }
            }
        }

        public void SubmitCurrentSelected()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            SubmitFromObject(selected);
        }

        public void SubmitFromObject(GameObject source)
        {
            EnsureBound();

            var option = FindOption(source);
            if (option != null)
            {
                Submit(option);
            }
        }

        public void SubmitValue(string value)
        {
            EnsureBound();

            var normalized = NormalizeLookup(value);
            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (NormalizeLookup(ResolveValue(option)) == normalized)
                {
                    Submit(option);
                    return;
                }
            }
        }

        private void Bind()
        {
            Unbind();
            BuildRuntimeOptions();

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (option == null || option.button == null)
                {
                    continue;
                }

                option.TargetGraphic = option.button.targetGraphic != null
                    ? option.button.targetGraphic
                    : option.button.GetComponent<Graphic>();
                option.SelectableOption = option.button.GetComponent<SelectableOptionButton>();
                option.BaseColor = option.TargetGraphic != null ? option.TargetGraphic.color : Color.white;
                option.WasInteractable = option.button.interactable;

                var captured = option;
                option.ClickAction = () => Submit(captured);
                option.button.onClick.AddListener(option.ClickAction);
            }
        }

        private void Unbind()
        {
            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (option != null && option.button != null && option.ClickAction != null)
                {
                    option.button.onClick.RemoveListener(option.ClickAction);
                }

                RestoreOptionState(option);
            }

            _runtimeOptions.Clear();
        }

        private void EnsureBound()
        {
            if (_runtimeOptions.Count == 0)
            {
                Bind();
            }
        }

        private void BuildRuntimeOptions()
        {
            if (options != null && options.Length > 0)
            {
                _runtimeOptions.AddRange(options);
                return;
            }

            if (!autoBindChildButtons)
            {
                return;
            }

            var root = buttonsRoot != null ? buttonsRoot : transform;
            var childButtons = root.GetComponentsInChildren<Button>(includeInactiveChildren);
            for (var i = 0; i < childButtons.Length; i++)
            {
                _runtimeOptions.Add(new OptionBinding
                {
                    button = childButtons[i],
                    numericValue = i + 1
                });
            }
        }

        private void Submit(OptionBinding option)
        {
            if (option == null || option.button == null || !_isWaiting || HasResponse)
            {
                return;
            }

            HasResponse = true;
            _isWaiting = false;
            LastValue = ResolveValue(option);
            LastNumericValue = ResolveNumericValue(option);
            LastReactionTimeMs = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _startedAt) * 1000f));
            LastSource = option.button.gameObject;

            ApplySelectedState(option);
            ClearEventSelectionIfOwned();

            ResponseSubmitted?.Invoke(new TimedButtonResponse
            {
                Value = LastValue,
                NumericValue = LastNumericValue,
                ReactionTimeMs = LastReactionTimeMs,
                Source = LastSource
            });
        }

        private OptionBinding FindOption(GameObject source)
        {
            if (source == null)
            {
                return null;
            }

            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (option == null || option.button == null)
                {
                    continue;
                }

                if (source == option.button.gameObject || source.transform.IsChildOf(option.button.transform))
                {
                    return option;
                }
            }

            return null;
        }

        private void ApplySelectedState(OptionBinding selected)
        {
            for (var i = 0; i < _runtimeOptions.Count; i++)
            {
                var option = _runtimeOptions[i];
                if (option == null)
                {
                    continue;
                }

                var isSelected = option == selected;
                if (option.SelectableOption == null && option.button != null)
                {
                    option.SelectableOption = option.button.GetComponent<SelectableOptionButton>();
                }

                if (option.SelectableOption != null)
                {
                    option.SelectableOption.SetSelected(isSelected);
                }
                else if (option.TargetGraphic != null)
                {
                    option.TargetGraphic.color = isSelected ? selectedColor : option.BaseColor;
                }

                if (disableAfterResponse && option.button != null)
                {
                    option.button.interactable = false;
                }
            }
        }

        private static void RestoreOptionState(OptionBinding option)
        {
            if (option == null)
            {
                return;
            }

            if (option.SelectableOption == null && option.button != null)
            {
                option.SelectableOption = option.button.GetComponent<SelectableOptionButton>();
            }

            if (option.SelectableOption != null)
            {
                option.SelectableOption.SetSelected(false);
            }
            else if (option.TargetGraphic != null)
            {
                option.TargetGraphic.color = option.BaseColor;
            }

            if (option.button != null)
            {
                option.button.interactable = option.WasInteractable;

                var animator = option.button.GetComponent<LeanUIButtonAnimator>();
                if (animator != null)
                {
                    animator.ResetToNormal();
                }
            }
        }

        private void ClearEventSelectionIfOwned()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
            {
                return;
            }

            var root = buttonsRoot != null ? buttonsRoot : transform;
            var selected = eventSystem.currentSelectedGameObject.transform;
            if (selected == root || selected.IsChildOf(root))
            {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        private static string ResolveValue(OptionBinding option)
        {
            if (option == null)
            {
                return string.Empty;
            }

            if (!string.IsNullOrWhiteSpace(option.value))
            {
                return option.value.Trim();
            }

            var displayValue = ExtractDisplayValue(option.button);
            return string.IsNullOrWhiteSpace(displayValue)
                ? option.numericValue.ToString(CultureInfo.InvariantCulture)
                : displayValue.Trim();
        }

        private static int ResolveNumericValue(OptionBinding option)
        {
            if (option == null)
            {
                return 0;
            }

            if (option.numericValue != 0)
            {
                return option.numericValue;
            }

            return TryExtractFirstInteger(ResolveValue(option), out var value) ? value : 0;
        }

        private static string ExtractDisplayValue(Button button)
        {
            if (button == null)
            {
                return string.Empty;
            }

            var tmpText = button.GetComponentInChildren<TMP_Text>(true);
            if (tmpText != null && !string.IsNullOrWhiteSpace(tmpText.text))
            {
                return tmpText.text;
            }

            var uiText = button.GetComponentInChildren<Text>(true);
            if (uiText != null && !string.IsNullOrWhiteSpace(uiText.text))
            {
                return uiText.text;
            }

            return button.gameObject.name;
        }

        private static bool TryExtractFirstInteger(string value, out int result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < value.Length; i++)
            {
                var current = value[i];
                if (char.IsDigit(current))
                {
                    builder.Append(current);
                    continue;
                }

                if (builder.Length > 0)
                {
                    break;
                }
            }

            return builder.Length > 0 &&
                   int.TryParse(builder.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        private static string NormalizeLookup(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var decomposed = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);

            for (var i = 0; i < decomposed.Length; i++)
            {
                var current = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(current) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                if (char.IsLetterOrDigit(current))
                {
                    builder.Append(current);
                }
            }

            return builder.ToString();
        }
    }
}
