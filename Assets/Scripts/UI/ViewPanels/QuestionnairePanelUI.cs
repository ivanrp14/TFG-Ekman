using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using TfgVrEkman;
using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.Serialization;

public class QuestionnairePanelUI : MonoBehaviour
{
    [Serializable]
    private sealed class ButtonForm
    {
        [SerializeField] private Transform parent;
        [SerializeField] private bool includeInactiveChildren = true;
        [SerializeField] private Color selectedColor = new Color(0.85f, 0.94f, 1f, 1f);
        [SerializeField] private bool disableSelectedButton;

        private readonly List<OptionBinding> options = new List<OptionBinding>();

        public IReadOnlyList<OptionBinding> Options
        {
            get { return options; }
        }

        public void Bind(Action<OptionBinding> onClicked)
        {
            Unbind();

            if (parent == null || onClicked == null)
            {
                return;
            }

            var buttons = parent.GetComponentsInChildren<Button>(includeInactiveChildren);
            for (var i = 0; i < buttons.Length; i++)
            {
                var option = new OptionBinding(buttons[i], i);
                option.ClickAction = () => onClicked(option);
                option.Button.onClick.AddListener(option.ClickAction);
                options.Add(option);
            }

            ApplySelection(null);
        }

        public void Unbind()
        {
            for (var i = 0; i < options.Count; i++)
            {
                var option = options[i];
                if (option.Button != null && option.ClickAction != null)
                {
                    option.Button.onClick.RemoveListener(option.ClickAction);
                }

                RestoreDefaultState(option);
            }

            options.Clear();
        }

        public void ApplySelection(OptionBinding selectedOption)
        {
            for (var i = 0; i < options.Count; i++)
            {
                var option = options[i];
                var isSelected = option == selectedOption;

                if (option.SelectedMarker != null)
                {
                    option.SelectedMarker.SetActive(isSelected);
                }
                else if (option.TargetGraphic != null)
                {
                    option.TargetGraphic.color = isSelected ? selectedColor : option.BaseColor;
                }

                if (option.Button != null)
                {
                    option.Button.interactable = disableSelectedButton
                        ? option.WasInteractable && !isSelected
                        : option.WasInteractable;
                }
            }
        }

        public OptionBinding FindByNumericValue(int value)
        {
            for (var i = 0; i < options.Count; i++)
            {
                if (options[i].ResolvedNumericValue == value)
                {
                    return options[i];
                }
            }

            return null;
        }

        public OptionBinding FindByTextValue(string value)
        {
            for (var i = 0; i < options.Count; i++)
            {
                if (string.Equals(options[i].ResolvedTextValue, value, StringComparison.Ordinal))
                {
                    return options[i];
                }
            }

            return null;
        }

        private static void RestoreDefaultState(OptionBinding option)
        {
            if (option.SelectedMarker != null)
            {
                option.SelectedMarker.SetActive(false);
            }

            if (option.TargetGraphic != null)
            {
                option.TargetGraphic.color = option.BaseColor;
            }

            if (option.Button != null)
            {
                option.Button.interactable = option.WasInteractable;
            }
        }
    }

    private sealed class OptionBinding
    {
        private static readonly string[] SelectedMarkerTokens =
        {
            "selected",
            "selection",
            "highlight",
            "check"
        };

        public OptionBinding(Button button, int index)
        {
            Button = button;
            Index = index;
            TargetGraphic = button != null
                ? (button.targetGraphic != null ? button.targetGraphic : button.GetComponent<Graphic>())
                : null;
            BaseColor = TargetGraphic != null ? TargetGraphic.color : Color.white;
            WasInteractable = button != null && button.interactable;
            SelectedMarker = FindSelectedMarker(button != null ? button.transform : null);
            DisplayValue = ExtractDisplayValue(button);

            if (SelectedMarker != null)
            {
                SelectedMarker.SetActive(false);
            }
        }

        public Button Button { get; }
        public int Index { get; }
        public Graphic TargetGraphic { get; }
        public Color BaseColor { get; }
        public bool WasInteractable { get; }
        public GameObject SelectedMarker { get; }
        public string DisplayValue { get; }
        public int ResolvedNumericValue { get; set; }
        public string ResolvedTextValue { get; set; } = string.Empty;
        public UnityAction ClickAction { get; set; }

        private static GameObject FindSelectedMarker(Transform buttonTransform)
        {
            if (buttonTransform == null)
            {
                return null;
            }

            var transforms = buttonTransform.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                var current = transforms[i];
                if (current == null || current == buttonTransform)
                {
                    continue;
                }

                var normalizedName = NormalizeLookup(current.name);
                for (var j = 0; j < SelectedMarkerTokens.Length; j++)
                {
                    if (normalizedName.Contains(SelectedMarkerTokens[j]))
                    {
                        return current.gameObject;
                    }
                }
            }

            return null;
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
    }

    [Header("Panel")]
    [SerializeField] private GameObject root;
    [SerializeField] private QuestionnairePanel questionnairePanel;

    [Header("Button Forms")]
    [FormerlySerializedAs("activacioForm")]
    [SerializeField] private ButtonForm arousalForm = new ButtonForm();
    [FormerlySerializedAs("valenciaForm")]
    [SerializeField] private ButtonForm valenceForm = new ButtonForm();
    [FormerlySerializedAs("emocioDominantForm")]
    [SerializeField] private ButtonForm dominantEmotionForm = new ButtonForm();
    [FormerlySerializedAs("cansamentForm")]
    [SerializeField] private ButtonForm fatigueForm = new ButtonForm();
    [SerializeField] private TMP_InputField freeNotesInput;

    [SerializeField] private UnityEvent onConfirm;
    [SerializeField] private UnityEvent onCancel;

    public bool HasConfirmed
    {
        get { return questionnairePanel != null && questionnairePanel.HasConfirmed; }
    }

    public int Arousal
    {
        get { return questionnairePanel != null ? questionnairePanel.Arousal : QuestionnairePanel.DefaultScaleValue; }
    }

    public int Valence
    {
        get { return questionnairePanel != null ? questionnairePanel.Valence : QuestionnairePanel.DefaultScaleValue; }
    }

    public string DominantEmotion
    {
        get { return questionnairePanel != null ? questionnairePanel.DominantEmotion : QuestionnairePanel.DefaultEmotionValue; }
    }

    public int Fatigue
    {
        get { return questionnairePanel != null ? questionnairePanel.Fatigue : QuestionnairePanel.DefaultScaleValue; }
    }

    public string FreeNotes
    {
        get { return questionnairePanel != null ? questionnairePanel.FreeNotes : string.Empty; }
    }

    private void Awake()
    {
        if (questionnairePanel == null)
        {
            questionnairePanel = GetComponent<QuestionnairePanel>();
        }

        ResolveFreeNotesInput();
        BindInputEvents();
        PushCurrentInputValues();
        BindButtonForms();
        RefreshSelectionState();
        RefreshInputState();
    }

    private void OnEnable()
    {
        PushCurrentInputValues();
        RefreshSelectionState();
        RefreshInputState();
    }

    private void OnDestroy()
    {
        UnbindInputEvents();
        UnbindButtonForms();
    }

    public void Show()
    {
        questionnairePanel?.ResetConfirmation();
        SetVisible(true);
        RefreshInputState();
        RefreshSelectionState();
    }

    public void Hide()
    {
        questionnairePanel?.ResetConfirmation();
        SetVisible(false);
    }

    public void Confirm()
    {
        PushCurrentInputValues();
        questionnairePanel?.Confirm();
        onConfirm?.Invoke();
    }

    public void Submit()
    {
        Confirm();
    }

    public void Cancel()
    {
        onCancel?.Invoke();
    }

    public QuestionnaireRequest ConsumeSubmission()
    {
        PushCurrentInputValues();
        return questionnairePanel != null ? questionnairePanel.ConsumeSubmission() : new QuestionnaireRequest();
    }

    public QuestionnaireRequest BuildRequest()
    {
        PushCurrentInputValues();
        return questionnairePanel != null ? questionnairePanel.BuildRequest() : new QuestionnaireRequest();
    }

    public void SelectArousal(int value)
    {
        var normalizedValue = Mathf.Clamp(value, QuestionnairePanel.MinScaleValue, QuestionnairePanel.MaxScaleValue);
        questionnairePanel?.SetArousal(normalizedValue);
        SelectNumericOption(arousalForm, normalizedValue);
    }

    public void SelectValence(int value)
    {
        var normalizedValue = Mathf.Clamp(value, QuestionnairePanel.MinScaleValue, QuestionnairePanel.MaxScaleValue);
        questionnairePanel?.SetValence(normalizedValue);
        SelectNumericOption(valenceForm, normalizedValue);
    }

    public void SelectDominantEmotion(string value)
    {
        var normalizedValue = NormalizeEmotionValue(value);
        questionnairePanel?.SetDominantEmotion(normalizedValue);
        SelectTextOption(dominantEmotionForm, normalizedValue);
    }

    public void SelectFatigue(int value)
    {
        var normalizedValue = Mathf.Clamp(value, QuestionnairePanel.MinScaleValue, QuestionnairePanel.MaxScaleValue);
        questionnairePanel?.SetFatigue(normalizedValue);
        SelectNumericOption(fatigueForm, normalizedValue);
    }

    public void SetFreeNotes(string value)
    {
        questionnairePanel?.SetFreeNotes(value);
    }

    private void BindInputEvents()
    {
        if (freeNotesInput != null)
        {
            freeNotesInput.onValueChanged.AddListener(SetFreeNotes);
        }
    }

    private void UnbindInputEvents()
    {
        if (freeNotesInput != null)
        {
            freeNotesInput.onValueChanged.RemoveListener(SetFreeNotes);
        }
    }

    private void BindButtonForms()
    {
        BindNumericForm(arousalForm, SelectArousal);
        BindNumericForm(valenceForm, SelectValence);
        BindEmotionForm(dominantEmotionForm, SelectDominantEmotion);
        BindNumericForm(fatigueForm, SelectFatigue);
    }

    private void UnbindButtonForms()
    {
        arousalForm?.Unbind();
        valenceForm?.Unbind();
        dominantEmotionForm?.Unbind();
        fatigueForm?.Unbind();
    }

    private void RefreshSelectionState()
    {
        if (questionnairePanel == null)
        {
            return;
        }

        SelectArousal(questionnairePanel.Arousal);
        SelectValence(questionnairePanel.Valence);
        SelectDominantEmotion(questionnairePanel.DominantEmotion);
        SelectFatigue(questionnairePanel.Fatigue);
    }

    private void RefreshInputState()
    {
        if (freeNotesInput != null && questionnairePanel != null)
        {
            freeNotesInput.SetTextWithoutNotify(questionnairePanel.FreeNotes);
        }
    }

    private void PushCurrentInputValues()
    {
        if (freeNotesInput != null)
        {
            SetFreeNotes(freeNotesInput.text);
        }
    }

    private void ResolveFreeNotesInput()
    {
        if (freeNotesInput != null)
        {
            return;
        }

        var inputs = GetComponentsInChildren<TMP_InputField>(true);
        if (inputs.Length == 1)
        {
            freeNotesInput = inputs[0];
        }
    }

    private void BindNumericForm(ButtonForm form, Action<int> onSelected)
    {
        if (form == null)
        {
            return;
        }

        form.Bind(option =>
        {
            if (IsAllowedScaleValue(option.ResolvedNumericValue))
            {
                onSelected?.Invoke(option.ResolvedNumericValue);
            }
        });

        var options = form.Options;
        for (var i = 0; i < options.Count; i++)
        {
            options[i].ResolvedNumericValue = ResolveNumericValue(options[i]);
            if (!IsAllowedScaleValue(options[i].ResolvedNumericValue) && options[i].Button != null)
            {
                options[i].Button.interactable = false;
            }
        }
    }

    private void BindEmotionForm(ButtonForm form, Action<string> onSelected)
    {
        if (form == null)
        {
            return;
        }

        form.Bind(option => onSelected?.Invoke(option.ResolvedTextValue));

        var options = form.Options;
        for (var i = 0; i < options.Count; i++)
        {
            options[i].ResolvedTextValue = ResolveEmotionValue(options[i]);
        }
    }

    private void SelectNumericOption(ButtonForm form, int value)
    {
        if (form == null)
        {
            return;
        }

        form.ApplySelection(form.FindByNumericValue(value));
    }

    private void SelectTextOption(ButtonForm form, string value)
    {
        if (form == null)
        {
            return;
        }

        form.ApplySelection(form.FindByTextValue(value));
    }

    private void SetVisible(bool visible)
    {
        if (root != null)
        {
            root.SetActive(visible);
            return;
        }

        gameObject.SetActive(visible);
    }

    private static int ResolveNumericValue(OptionBinding option)
    {
        if (option == null)
        {
            return QuestionnairePanel.MinScaleValue;
        }

        if (TryExtractFirstInteger(option.DisplayValue, out var value) ||
            TryExtractFirstInteger(option.Button != null ? option.Button.gameObject.name : string.Empty, out value))
        {
            return value;
        }

        return option.Index + 1;
    }

    private static bool IsAllowedScaleValue(int value)
    {
        return value >= QuestionnairePanel.MinScaleValue && value <= QuestionnairePanel.MaxScaleValue;
    }

    private static string ResolveEmotionValue(OptionBinding option)
    {
        if (option == null)
        {
            return "neutre";
        }

        if (TryMapEmotionValue(option.DisplayValue, out var normalizedDisplay))
        {
            return normalizedDisplay;
        }

        if (TryMapEmotionValue(option.Button != null ? option.Button.gameObject.name : string.Empty, out var normalizedName))
        {
            return normalizedName;
        }

        return "neutre";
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

    private static string NormalizeEmotionValue(string value)
    {
        return TryMapEmotionValue(value, out var mappedValue) ? mappedValue : "neutre";
    }

    private static bool IsAllowedEmotionValue(string value)
    {
        return value == "neutre" ||
               value == "alegria" ||
               value == "tristesa" ||
               value == "ira" ||
               value == "fastig" ||
               value == "por";
    }

    private static bool TryMapEmotionValue(string value, out string mappedValue)
    {
        mappedValue = string.Empty;

        var normalized = NormalizeLookup(value);
        if (string.IsNullOrEmpty(normalized))
        {
            return false;
        }

        if (normalized.Contains("neutr"))
        {
            mappedValue = "neutre";
            return true;
        }

        if (normalized.Contains("alegr") || normalized.Contains("joy") || normalized.Contains("happ"))
        {
            mappedValue = "alegria";
            return true;
        }

        if (normalized.Contains("trist") || normalized.Contains("sad"))
        {
            mappedValue = "tristesa";
            return true;
        }

        if (normalized.Contains("ira") || normalized.Contains("anger") || normalized.Contains("rab") || normalized.Contains("enfad") || normalized.Contains("enoj"))
        {
            mappedValue = "ira";
            return true;
        }

        if (normalized.Contains("fastig") || normalized.Contains("fastic") || normalized.Contains("asco") || normalized.Contains("disgust"))
        {
            mappedValue = "fastig";
            return true;
        }

        if (normalized.Contains("por") || normalized.Contains("miedo") || normalized.Contains("fear"))
        {
            mappedValue = "por";
            return true;
        }

        if (IsAllowedEmotionValue(normalized))
        {
            mappedValue = normalized;
            return true;
        }

        return false;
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
