using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using TfgEkman.UI;
using TfgVrEkman;
using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

#if UNITY_EDITOR
using UnityEditor;
#endif

public class QuestionnairePanelUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject root;
    [SerializeField] private QuestionnairePanel questionnairePanel;

    [SerializeField] private TMP_InputField freeNotesInput;

    [Header("Dynamic Questions")]
    [SerializeField] private Transform dynamicQuestionContainer;
    [SerializeField] private TimedButtonResponseGroup dynamicResponseGroup;
    [SerializeField] private TMP_Text dynamicQuestionText;
    [SerializeField] private TMP_Text dynamicProgressText;
    [SerializeField] private ProgressBarUI dynamicProgressBar;
    [SerializeField] private GameObject dynamicInputRoot;
    [SerializeField] private GameObject dynamicNumberPairRoot;
    [SerializeField] private TMP_InputField dynamicTextInput;
    [SerializeField] private TMP_InputField dynamicNumberInputA;
    [SerializeField] private TMP_InputField dynamicNumberInputB;
    [SerializeField] private TMP_Text dynamicNumberLabelA;
    [SerializeField] private TMP_Text dynamicNumberLabelB;
    [SerializeField] private Button dynamicInputButton;
    [SerializeField] private int dynamicButtonCapacity = 8;
    [SerializeField] private int defaultScaleMin = QuestionnairePanel.MinScaleValue;
    [SerializeField] private int defaultScaleMax = QuestionnairePanel.MaxScaleValue;

    [SerializeField] private UnityEvent onConfirm;
    [SerializeField] private UnityEvent onCancel;
    [SerializeField] private UnityEvent onQuestionChanged;

    private QuestionnaireQuestionStep[] _dynamicSteps = Array.Empty<QuestionnaireQuestionStep>();
    private int _currentDynamicQuestionIndex;
    private TimedButtonResponseGroup _boundDynamicResponseGroup;
    private Button[] _dynamicButtons = Array.Empty<Button>();
    private TMP_Text[] _dynamicButtonLabels = Array.Empty<TMP_Text>();
    private float _inputStepStartedAt;
    private bool _usingDefaultDynamicSteps = true;
    private bool _dynamicQuestionnaireActive;
    private bool _lastSubmissionSkipped;
    private string _runtimeSessionId = string.Empty;
    private string _runtimeScenarioId = string.Empty;
    private string _runtimeParticipantCode = string.Empty;
    private bool _optionalButtonSkipActive;
    private RectTransform _scaleAnchorLabelsRoot;
    private TMP_Text _scaleMinAnchorLabel;
    private TMP_Text _scaleMaxAnchorLabel;
    private readonly Dictionary<string, object> _answerValuesByField = new Dictionary<string, object>();

    private const string RoundedButtonSpritePath = "Assets/VRTemplateAssets/Sprites/UI/Round Radius 10.png";

    private static readonly Color ButtonAccent = new Color32(16, 42, 86, 255);
    private static readonly Color ButtonBorder = new Color32(16, 42, 86, 210);
    private static readonly Color ButtonNormal = Color.white;
    private static readonly Color ButtonSelected = new Color32(16, 42, 86, 255);

    private struct OptionLayoutSpec
    {
        public OptionLayoutSpec(int columns, Vector2 cellSize, Vector2 spacing, bool numericScale)
        {
            Columns = columns;
            CellSize = cellSize;
            Spacing = spacing;
            NumericScale = numericScale;
        }

        public int Columns { get; }
        public Vector2 CellSize { get; }
        public Vector2 Spacing { get; }
        public bool NumericScale { get; }
    }

    public bool HasConfirmed
    {
        get { return questionnairePanel != null && questionnairePanel.HasConfirmed; }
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
        RefreshInputState();
        EnsureDefaultDynamicSteps();
        ResolveDynamicReferences();
        BindDynamicResponseGroup(ResolveActiveDynamicResponseGroup());
    }

    private void OnEnable()
    {
        AppLocalization.LanguageChanged -= HandleLanguageChanged;
        AppLocalization.LanguageChanged += HandleLanguageChanged;
        PushCurrentInputValues();
        RefreshInputState();
    }

    private void OnDisable()
    {
        AppLocalization.LanguageChanged -= HandleLanguageChanged;
    }

    private void OnDestroy()
    {
        AppLocalization.LanguageChanged -= HandleLanguageChanged;
        BindDynamicResponseGroup(null);
        UnbindInputEvents();
    }

    private void Update()
    {
        if (!_dynamicQuestionnaireActive || !isActiveAndEnabled || !ResolveVisibilityRoot().activeInHierarchy)
        {
            return;
        }

        if (IsSkipQuestionnaireShortcutPressed())
        {
            SkipCurrentQuestionnaire();
        }
    }

    public void Show()
    {
        questionnairePanel?.ResetConfirmation();
        questionnairePanel?.ResetAnswers();
        _answerValuesByField.Clear();
        _lastSubmissionSkipped = false;
        _dynamicQuestionnaireActive = true;
        SetVisible(true);
        StartDynamicQuestionnaire();
    }

    public void Hide()
    {
        ResolveActiveDynamicResponseGroup()?.ClearResponse();
        SetDynamicInputVisible(false);
        SetScaleAnchorLabelsVisible(false);
        questionnairePanel?.ResetConfirmation();
        _optionalButtonSkipActive = false;
        _dynamicQuestionnaireActive = false;
        SetVisible(false);
    }

    public void Confirm()
    {
        CompleteDynamicQuestionnaire();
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

    public bool ConsumeSkipSignal()
    {
        var skipped = _lastSubmissionSkipped;
        _lastSubmissionSkipped = false;
        return skipped;
    }

    public QuestionnaireRequest BuildRequest()
    {
        PushCurrentInputValues();
        return questionnairePanel != null ? questionnairePanel.BuildRequest() : new QuestionnaireRequest();
    }

    public void SetDefinition(QuestionnaireDefinitionResponse definition)
    {
        questionnairePanel?.SetQuestionnaireMetadata(definition);
        _usingDefaultDynamicSteps = definition == null ||
                                    (definition.ResolvedQuestions.Length == 0 &&
                                     definition.ResolvedFields.Length == 0);
        _dynamicSteps = QuestionnaireStepBuilder.BuildSteps(definition, defaultScaleMin, defaultScaleMax);
        PrepareDynamicQuestionnaireSurface();
    }

    public void SetFreeNotes(string value)
    {
        questionnairePanel?.SetFreeNotes(value);
    }

    public void SetRuntimeContext(string sessionId, string scenarioId, string participantCode = null)
    {
        _runtimeSessionId = sessionId ?? string.Empty;
        _runtimeScenarioId = scenarioId ?? string.Empty;
        _runtimeParticipantCode = participantCode ?? _runtimeParticipantCode;
    }

    private void EnsureDefaultDynamicSteps()
    {
        if (!_usingDefaultDynamicSteps && _dynamicSteps != null && _dynamicSteps.Length > 0)
        {
            return;
        }

        _usingDefaultDynamicSteps = true;
        _dynamicSteps = QuestionnaireStepBuilder.BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
    }

    private void HandleLanguageChanged()
    {
        if (_usingDefaultDynamicSteps)
        {
            _dynamicSteps = QuestionnaireStepBuilder.BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
        }

        if (!_dynamicQuestionnaireActive || !isActiveAndEnabled || !ResolveVisibilityRoot().activeInHierarchy)
        {
            return;
        }

        PrepareDynamicQuestionnaireSurface();
        PresentDynamicQuestion();
    }

    private void StartDynamicQuestionnaire()
    {
        EnsureDefaultDynamicSteps();
        PrepareDynamicQuestionnaireSurface();

        _currentDynamicQuestionIndex = 0;
        PresentDynamicQuestion();
    }

    private void PrepareDynamicQuestionnaireSurface()
    {
        ResolveDynamicReferences();
        EnsureDynamicQuestionSurface();
        HidePlaceholderQuestionnaireText();
        SetLegacySubmitButtonsVisible(false);
        EnsureDynamicInputSurface();
        ApplyDynamicTextStyles();
        EnsureDynamicOptionCapacity(ResolveActiveDynamicResponseGroup(), ResolveRequiredButtonCapacity());
        CacheDynamicOptionButtons();
    }

    private void ResolveDynamicReferences()
    {
        if (dynamicResponseGroup == null)
        {
            var searchRoot = dynamicQuestionContainer != null ? dynamicQuestionContainer : transform;
            dynamicResponseGroup = searchRoot.GetComponentInChildren<TimedButtonResponseGroup>(true);
        }

        ResolveDynamicTexts();
        ResolveDynamicProgressBar();
    }

    private void ResolveDynamicTexts()
    {
        if (dynamicQuestionText != null && dynamicProgressText != null)
        {
            return;
        }

        var searchRoot = dynamicQuestionContainer != null
            ? dynamicQuestionContainer
            : (root != null ? root.transform : transform);
        var optionRoot = dynamicResponseGroup != null ? dynamicResponseGroup.transform : null;
        var texts = searchRoot.GetComponentsInChildren<TMP_Text>(true);

        for (var i = 0; i < texts.Length; i++)
        {
            var current = texts[i];
            if (current == null || IsUnder(current.transform, optionRoot))
            {
                continue;
            }

            var normalizedName = QuestionnaireStepBuilder.NormalizeLookup(current.gameObject.name);
            if (dynamicQuestionText == null &&
                (normalizedName.Contains("title") || normalizedName.Contains("question") || normalizedName.Contains("prompt")))
            {
                dynamicQuestionText = current;
                continue;
            }

            if (dynamicProgressText == null && normalizedName.Contains("progress"))
            {
                dynamicProgressText = current;
            }
        }

        for (var i = 0; i < texts.Length; i++)
        {
            var current = texts[i];
            if (current == null || IsUnder(current.transform, optionRoot))
            {
                continue;
            }

            if (dynamicQuestionText == null)
            {
                dynamicQuestionText = current;
                continue;
            }

            if (dynamicProgressText == null && current != dynamicQuestionText)
            {
                dynamicProgressText = current;
                return;
            }
        }
    }

    private void EnsureDynamicQuestionSurface()
    {
        if (dynamicResponseGroup == null)
        {
            CreateRuntimeDynamicQuestionnaire();
        }

        BindDynamicResponseGroup(ResolveActiveDynamicResponseGroup());
    }

    private void HidePlaceholderQuestionnaireText()
    {
        var searchRoot = dynamicQuestionContainer != null
            ? dynamicQuestionContainer
            : (root != null ? root.transform : transform);
        var optionRoot = dynamicResponseGroup != null ? dynamicResponseGroup.transform : null;
        var texts = searchRoot.GetComponentsInChildren<TMP_Text>(true);

        for (var i = 0; i < texts.Length; i++)
        {
            var current = texts[i];
            if (current == null ||
                current == dynamicQuestionText ||
                current == dynamicProgressText ||
                IsUnder(current.transform, optionRoot))
            {
                continue;
            }

            var normalizedName = QuestionnaireStepBuilder.NormalizeLookup(current.gameObject.name);
            if (normalizedName.Contains("subtitle") ||
                normalizedName.Contains("hint") ||
                normalizedName.Contains("description"))
            {
                current.gameObject.SetActive(false);
            }
        }
    }

    private void ApplyDynamicTextStyles()
    {
        if (dynamicQuestionText != null)
        {
            dynamicQuestionText.fontStyle |= FontStyles.Bold;
            dynamicQuestionText.fontSize = Mathf.Clamp(dynamicQuestionText.fontSize, 36f, 44f);
            dynamicQuestionText.enableAutoSizing = true;
            dynamicQuestionText.fontSizeMin = 30f;
            dynamicQuestionText.fontSizeMax = 44f;
            dynamicQuestionText.enableWordWrapping = true;
            dynamicQuestionText.margin = new Vector4(12f, 6f, 12f, 6f);
        }

        if (dynamicProgressText != null)
        {
            dynamicProgressText.fontStyle |= FontStyles.Bold;
            dynamicProgressText.fontSize = Mathf.Clamp(dynamicProgressText.fontSize, 16f, 20f);
            dynamicProgressText.enableAutoSizing = true;
            dynamicProgressText.fontSizeMin = 14f;
            dynamicProgressText.fontSizeMax = 20f;
            dynamicProgressText.enableWordWrapping = false;
            dynamicProgressText.margin = new Vector4(8f, 2f, 8f, 2f);
        }
    }

    private void CreateRuntimeDynamicQuestionnaire()
    {
        var parent = ResolveDynamicParent();
        var dynamicRoot = new GameObject("DynamicQuestionnaire", typeof(RectTransform), typeof(VerticalLayoutGroup));
        dynamicRoot.transform.SetParent(parent, false);
        ConfigureStretch(dynamicRoot.GetComponent<RectTransform>());

        var layout = dynamicRoot.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(36, 36, 36, 36);
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        dynamicQuestionText = CreateText(dynamicRoot.transform, "QuestionTitle", 40, TextAlignmentOptions.Center, FontStyles.Bold);
        dynamicProgressText = CreateText(dynamicRoot.transform, "ProgressText", 20, TextAlignmentOptions.Center, FontStyles.Normal);

        var buttonsRoot = new GameObject("Options", typeof(RectTransform), typeof(GridLayoutGroup), typeof(LayoutElement));
        buttonsRoot.transform.SetParent(dynamicRoot.transform, false);
        var buttonCount = ResolveRequiredButtonCapacity();
        ConfigureDynamicOptionLayout(buttonsRoot.transform, buttonCount);

        for (var i = 0; i < buttonCount; i++)
        {
            CreateOptionButton(buttonsRoot.transform, i + 1);
        }

        dynamicResponseGroup = buttonsRoot.AddComponent<TimedButtonResponseGroup>();
        ResolveDynamicTexts();
        ResolveDynamicProgressBar();
    }

    private void EnsureDynamicInputSurface()
    {
        if (dynamicInputRoot != null &&
            dynamicNumberPairRoot != null &&
            dynamicTextInput != null &&
            dynamicNumberInputA != null &&
            dynamicNumberInputB != null &&
            dynamicInputButton != null)
        {
            return;
        }

        var parent = ResolveDynamicParent();
        dynamicInputRoot = new GameObject("DynamicInputs", typeof(RectTransform), typeof(VerticalLayoutGroup));
        dynamicInputRoot.transform.SetParent(parent, false);

        var rect = dynamicInputRoot.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(900f, 260f);
        rect.anchoredPosition = new Vector2(0f, -230f);

        var layout = dynamicInputRoot.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(20, 20, 10, 10);
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        dynamicTextInput = CreateInputField(dynamicInputRoot.transform, "TextInput", TMP_InputField.ContentType.Standard);

        dynamicNumberPairRoot = new GameObject("NumberPair", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        dynamicNumberPairRoot.transform.SetParent(dynamicInputRoot.transform, false);
        var pairLayout = dynamicNumberPairRoot.GetComponent<HorizontalLayoutGroup>();
        pairLayout.spacing = 18f;
        pairLayout.childAlignment = TextAnchor.MiddleCenter;
        pairLayout.childControlWidth = true;
        pairLayout.childForceExpandWidth = true;
        pairLayout.childControlHeight = true;
        pairLayout.childForceExpandHeight = false;
        var pairLayoutElement = dynamicNumberPairRoot.GetComponent<LayoutElement>();
        pairLayoutElement.preferredHeight = 106f;
        pairLayoutElement.minHeight = 106f;

        var firstColumn = CreateNumberColumn(dynamicNumberPairRoot.transform, "NumberA", out dynamicNumberLabelA, out dynamicNumberInputA);
        var secondColumn = CreateNumberColumn(dynamicNumberPairRoot.transform, "NumberB", out dynamicNumberLabelB, out dynamicNumberInputB);
        firstColumn.name = "NumberA";
        secondColumn.name = "NumberB";

        dynamicInputButton = CreateInputButton(dynamicInputRoot.transform);
        dynamicInputButton.onClick.RemoveListener(HandleInputButtonClicked);
        dynamicInputButton.onClick.AddListener(HandleInputButtonClicked);

        dynamicTextInput.onValueChanged.AddListener(_ => RefreshInputButtonState());
        dynamicNumberInputA.onValueChanged.AddListener(_ => RefreshInputButtonState());
        dynamicNumberInputB.onValueChanged.AddListener(_ => RefreshInputButtonState());

        SetDynamicInputVisible(false);
    }

    private GameObject CreateNumberColumn(Transform parent, string name, out TMP_Text label, out TMP_InputField input)
    {
        var column = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        column.transform.SetParent(parent, false);

        var layout = column.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;

        var layoutElement = column.GetComponent<LayoutElement>();
        layoutElement.preferredHeight = 106f;
        layoutElement.minHeight = 106f;

        label = CreateText(column.transform, "Label", 18, TextAlignmentOptions.Center, FontStyles.Bold);
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = 20f;
        label.GetComponent<LayoutElement>().preferredHeight = 28f;
        label.GetComponent<LayoutElement>().minHeight = 28f;

        input = CreateInputField(column.transform, "Input", TMP_InputField.ContentType.DecimalNumber);
        return column;
    }

    private TMP_InputField CreateInputField(Transform parent, string name, TMP_InputField.ContentType contentType)
    {
        var inputObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField), typeof(LayoutElement));
        inputObject.transform.SetParent(parent, false);

        var image = inputObject.GetComponent<Image>();
        image.color = Color.white;

        var outline = inputObject.AddComponent<Outline>();
        outline.effectColor = ButtonBorder;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var layout = inputObject.GetComponent<LayoutElement>();
        layout.preferredHeight = 64f;
        layout.minHeight = 64f;

        var text = CreateText(inputObject.transform, "Text", 24, TextAlignmentOptions.Left, FontStyles.Normal);
        text.color = new Color32(14, 27, 51, 255);
        text.enableWordWrapping = false;
        text.overflowMode = TextOverflowModes.Overflow;
        ConfigureStretch(text.GetComponent<RectTransform>(), 18f, 8f, 18f, 8f);

        var placeholder = CreateText(inputObject.transform, "Placeholder", 22, TextAlignmentOptions.Left, FontStyles.Italic);
        placeholder.color = new Color32(98, 111, 132, 180);
        placeholder.enableWordWrapping = false;
        ConfigureStretch(placeholder.GetComponent<RectTransform>(), 18f, 8f, 18f, 8f);

        var input = inputObject.GetComponent<TMP_InputField>();
        input.targetGraphic = image;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.contentType = contentType;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.textViewport = inputObject.GetComponent<RectTransform>();

        return input;
    }

    private Button CreateInputButton(Transform parent)
    {
        var buttonObject = new GameObject("InputNextButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        var image = buttonObject.GetComponent<Image>();
        image.color = ButtonAccent;

        var layout = buttonObject.GetComponent<LayoutElement>();
        layout.preferredHeight = 58f;
        layout.minHeight = 58f;
        layout.preferredWidth = 260f;

        var button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        button.targetGraphic = image;

        var label = CreateText(buttonObject.transform, "Label", 22, TextAlignmentOptions.Center, FontStyles.Bold);
        label.color = Color.white;
        ConfigureStretch(label.GetComponent<RectTransform>(), 18f, 6f, 18f, 6f);

        return button;
    }

    private Transform ResolveDynamicParent()
    {
        if (dynamicQuestionContainer != null)
        {
            return dynamicQuestionContainer;
        }

        return root != null ? root.transform : transform;
    }

    private TimedButtonResponseGroup ResolveActiveDynamicResponseGroup()
    {
        return dynamicResponseGroup;
    }

    private void BindDynamicResponseGroup(TimedButtonResponseGroup group)
    {
        if (_boundDynamicResponseGroup == group)
        {
            return;
        }

        if (_boundDynamicResponseGroup != null)
        {
            _boundDynamicResponseGroup.ResponseSubmitted -= HandleDynamicResponseSubmitted;
        }

        _boundDynamicResponseGroup = group;

        if (_boundDynamicResponseGroup != null)
        {
            _boundDynamicResponseGroup.ResponseSubmitted -= HandleDynamicResponseSubmitted;
            _boundDynamicResponseGroup.ResponseSubmitted += HandleDynamicResponseSubmitted;
        }
    }

    private void PresentDynamicQuestion()
    {
        SetLegacySubmitButtonsVisible(false);

        var activeGroup = ResolveActiveDynamicResponseGroup();
        BindDynamicResponseGroup(activeGroup);
        ResolveDynamicProgressBar();

        while (_dynamicSteps != null && _currentDynamicQuestionIndex < _dynamicSteps.Length)
        {
            var candidate = _dynamicSteps[_currentDynamicQuestionIndex];
            if (!ShouldPresentStep(candidate))
            {
                _currentDynamicQuestionIndex++;
                continue;
            }

            if (IsHiddenStep(candidate))
            {
                RecordHiddenAnswer(candidate);
                _currentDynamicQuestionIndex++;
                continue;
            }

            break;
        }

        if (_dynamicSteps == null || _dynamicSteps.Length == 0 || _currentDynamicQuestionIndex >= _dynamicSteps.Length)
        {
            CompleteDynamicQuestionnaire();
            return;
        }

        var step = _dynamicSteps[_currentDynamicQuestionIndex];
        var title = BuildQuestionTitle(step);
        var currentQuestion = CountVisibleUserStepsUntil(_currentDynamicQuestionIndex);
        var totalQuestions = CountVisibleUserSteps();

        if (dynamicQuestionText != null)
        {
            dynamicQuestionText.text = title;
        }

        if (dynamicProgressText != null)
        {
            dynamicProgressText.text = FormatQuestionProgress(currentQuestion, totalQuestions);
        }

        if (dynamicProgressBar != null)
        {
            dynamicProgressBar.SetProgress(totalQuestions > 0 ? currentQuestion / (float)totalQuestions : 0f);
        }

        ApplyDynamicTextStyles();

        if (UsesTextInput(step) || UsesTextAreaInput(step) || UsesNumberInput(step) || UsesNumberPairInput(step))
        {
            SetScaleAnchorLabelsVisible(false);
            PresentDynamicInputQuestion(step);
            return;
        }

        SetOptionalButtonSkipVisible(false);
        if (activeGroup != null)
        {
            activeGroup.gameObject.SetActive(true);
        }

        var optionCount = GetOptionCount(step);
        EnsureDynamicOptionCapacity(activeGroup, Mathf.Max(optionCount, ResolveRequiredButtonCapacity()));
        CacheDynamicOptionButtons();
        ResetSelectableOptionButtons();
        activeGroup?.SetOptions(step != null ? step.values : null, step != null ? step.numericValues : null, optionCount);
        ApplyOptionLabels(step, optionCount);
        if (activeGroup != null)
        {
            ConfigureDynamicOptionLayout(activeGroup.transform, optionCount, step);
            ApplyVrOptionButtonStyles(activeGroup.transform, optionCount, step);
            UpdateScaleAnchorLabels(activeGroup.transform, step, optionCount);
        }
        else
        {
            SetScaleAnchorLabelsVisible(false);
        }

        BindDynamicResponseGroup(activeGroup);
        activeGroup?.BeginResponseWindow();
        onQuestionChanged?.Invoke();
    }

    private void PresentDynamicInputQuestion(QuestionnaireQuestionStep step)
    {
        EnsureDynamicInputSurface();

        var activeGroup = ResolveActiveDynamicResponseGroup();
        if (activeGroup != null)
        {
            activeGroup.ClearResponse();
            activeGroup.gameObject.SetActive(false);
        }

        SetDynamicInputVisible(true);
        ConfigureDynamicInputPlacement(false);
        _optionalButtonSkipActive = false;
        _inputStepStartedAt = Time.realtimeSinceStartup;

        var usesPrimaryInput = UsesTextInput(step) || UsesTextAreaInput(step) || UsesNumberInput(step);
        if (dynamicTextInput != null)
        {
            dynamicTextInput.gameObject.SetActive(usesPrimaryInput);
            dynamicTextInput.SetTextWithoutNotify(ResolveDefaultInputValue(step));
            dynamicTextInput.contentType = UsesNumberInput(step)
                ? TMP_InputField.ContentType.DecimalNumber
                : TMP_InputField.ContentType.Standard;
            dynamicTextInput.lineType = UsesTextAreaInput(step)
                ? TMP_InputField.LineType.MultiLineNewline
                : TMP_InputField.LineType.SingleLine;
            ConfigureInputHeight(dynamicTextInput, UsesTextAreaInput(step) ? 132f : 64f);
            SetPlaceholder(
                dynamicTextInput,
                UsesNumberInput(step)
                    ? AppLocalization.T("question.number_placeholder")
                    : AppLocalization.T("question.text_placeholder"));
        }

        var useNumberPair = UsesNumberPairInput(step);
        if (dynamicNumberPairRoot != null)
        {
            dynamicNumberPairRoot.SetActive(useNumberPair);
        }

        SetNumberInputVisible(dynamicNumberInputA, useNumberPair);
        SetNumberInputVisible(dynamicNumberInputB, useNumberPair);
        SetLabelVisible(dynamicNumberLabelA, useNumberPair);
        SetLabelVisible(dynamicNumberLabelB, useNumberPair);

        if (useNumberPair)
        {
            dynamicNumberInputA.SetTextWithoutNotify(string.Empty);
            dynamicNumberInputB.SetTextWithoutNotify(string.Empty);
            SetPlaceholder(dynamicNumberInputA, AppLocalization.T("question.number_placeholder"));
            SetPlaceholder(dynamicNumberInputB, AppLocalization.T("question.number_placeholder"));

            if (dynamicNumberLabelA != null)
            {
                dynamicNumberLabelA.text = ResolveOptionLabel(step, 0);
            }

            if (dynamicNumberLabelB != null)
            {
                dynamicNumberLabelB.text = ResolveOptionLabel(step, 1);
            }
        }

        var buttonLabel = dynamicInputButton != null ? dynamicInputButton.GetComponentInChildren<TMP_Text>(true) : null;
        if (buttonLabel != null)
        {
            buttonLabel.text = AppLocalization.T("question.continue");
        }

        RefreshInputButtonState();
        onQuestionChanged?.Invoke();
    }

    private void HandleInputButtonClicked()
    {
        if (_optionalButtonSkipActive)
        {
            _optionalButtonSkipActive = false;
            _currentDynamicQuestionIndex++;
            PresentDynamicQuestion();
            return;
        }

        if (_dynamicSteps == null || _currentDynamicQuestionIndex >= _dynamicSteps.Length)
        {
            return;
        }

        var step = _dynamicSteps[_currentDynamicQuestionIndex];
        if (!TryRecordInputAnswer(step))
        {
            RefreshInputButtonState();
            return;
        }

        _currentDynamicQuestionIndex++;
        PresentDynamicQuestion();
    }

    private bool TryRecordInputAnswer(QuestionnaireQuestionStep step)
    {
        if (questionnairePanel == null || step == null)
        {
            return false;
        }

        object value;
        if (UsesTextInput(step) || UsesTextAreaInput(step))
        {
            var text = dynamicTextInput != null ? dynamicTextInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                return !step.required;
            }

            value = text;
        }
        else if (UsesNumberInput(step))
        {
            var text = dynamicTextInput != null ? dynamicTextInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(text))
            {
                return !step.required;
            }

            if (!TryParseInputNumber(dynamicTextInput, out var number))
            {
                return false;
            }

            if (!IsNumberInRange(step, number))
            {
                return false;
            }

            value = number;
        }
        else if (UsesNumberPairInput(step))
        {
            var firstText = dynamicNumberInputA != null ? dynamicNumberInputA.text.Trim() : string.Empty;
            var secondText = dynamicNumberInputB != null ? dynamicNumberInputB.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(firstText) && string.IsNullOrWhiteSpace(secondText))
            {
                return !step.required;
            }

            if (!TryParseInputNumber(dynamicNumberInputA, out var first) ||
                !TryParseInputNumber(dynamicNumberInputB, out var second))
            {
                return false;
            }

            value = new Dictionary<string, object>
            {
                { ResolvePairValueKey(step, 0), first },
                { ResolvePairValueKey(step, 1), second }
            };
        }
        else
        {
            return false;
        }

        var responseTimeMs = Mathf.Max(0, Mathf.RoundToInt((Time.realtimeSinceStartup - _inputStepStartedAt) * 1000f));
        questionnairePanel.RecordAnswer(new QuestionnaireAnswer
        {
            question_id = step.questionId,
            key = step.field,
            field = step.field,
            type = step.type,
            value = value,
            label = step.prompt,
            response_time_ms = responseTimeMs,
            reaction_time_ms = responseTimeMs,
            order = step.order > 0 ? step.order : _currentDynamicQuestionIndex + 1
        });

        SetAnswerValue(step, value);
        return true;
    }

    private void RefreshInputButtonState()
    {
        if (dynamicInputButton == null || _dynamicSteps == null || _currentDynamicQuestionIndex >= _dynamicSteps.Length)
        {
            return;
        }

        var step = _dynamicSteps[_currentDynamicQuestionIndex];
        var valid = true;
        if (UsesTextInput(step) || UsesTextAreaInput(step))
        {
            valid = !step.required || (dynamicTextInput != null && !string.IsNullOrWhiteSpace(dynamicTextInput.text));
        }
        else if (UsesNumberInput(step))
        {
            var hasText = dynamicTextInput != null && !string.IsNullOrWhiteSpace(dynamicTextInput.text);
            valid = !step.required && !hasText;
            if (hasText && TryParseInputNumber(dynamicTextInput, out var parsedNumber))
            {
                valid = IsNumberInRange(step, parsedNumber);
            }
        }
        else if (UsesNumberPairInput(step))
        {
            var hasFirstText = dynamicNumberInputA != null && !string.IsNullOrWhiteSpace(dynamicNumberInputA.text);
            var hasSecondText = dynamicNumberInputB != null && !string.IsNullOrWhiteSpace(dynamicNumberInputB.text);
            valid = !step.required && !hasFirstText && !hasSecondText;
            if (hasFirstText || hasSecondText)
            {
                valid = TryParseInputNumber(dynamicNumberInputA, out _) &&
                        TryParseInputNumber(dynamicNumberInputB, out _);
            }
        }

        dynamicInputButton.interactable = valid;
    }

    private void SetDynamicInputVisible(bool visible)
    {
        if (dynamicInputRoot != null)
        {
            dynamicInputRoot.SetActive(visible);
        }
    }

    private void SetOptionalButtonSkipVisible(bool visible)
    {
        _optionalButtonSkipActive = visible;
        EnsureDynamicInputSurface();
        SetDynamicInputVisible(visible);

        if (visible)
        {
            ConfigureDynamicInputPlacement(true);
        }

        if (dynamicTextInput != null)
        {
            dynamicTextInput.gameObject.SetActive(false);
        }

        if (dynamicNumberPairRoot != null)
        {
            dynamicNumberPairRoot.SetActive(false);
        }

        SetNumberInputVisible(dynamicNumberInputA, false);
        SetNumberInputVisible(dynamicNumberInputB, false);
        SetLabelVisible(dynamicNumberLabelA, false);
        SetLabelVisible(dynamicNumberLabelB, false);

        if (dynamicInputButton != null)
        {
            dynamicInputButton.interactable = true;
            var buttonLabel = dynamicInputButton.GetComponentInChildren<TMP_Text>(true);
            if (buttonLabel != null)
            {
                buttonLabel.text = AppLocalization.T("question.continue");
            }
        }
    }

    private void ConfigureDynamicInputPlacement(bool compactBelowOptions)
    {
        if (dynamicInputRoot == null)
        {
            return;
        }

        var rect = dynamicInputRoot.GetComponent<RectTransform>();
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);

        var layout = dynamicInputRoot.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.padding = compactBelowOptions
                ? new RectOffset(0, 0, 0, 0)
                : new RectOffset(20, 20, 10, 10);
            layout.spacing = compactBelowOptions ? 0f : 12f;
            layout.childForceExpandWidth = !compactBelowOptions;
        }

        var buttonLayout = dynamicInputButton != null ? dynamicInputButton.GetComponent<LayoutElement>() : null;
        if (buttonLayout != null)
        {
            buttonLayout.preferredWidth = 260f;
            buttonLayout.minWidth = compactBelowOptions ? 260f : 0f;
            buttonLayout.flexibleWidth = compactBelowOptions ? 0f : 1f;
        }

        if (!compactBelowOptions)
        {
            rect.sizeDelta = new Vector2(900f, 260f);
            rect.anchoredPosition = new Vector2(0f, -230f);
            return;
        }

        rect.sizeDelta = new Vector2(320f, 70f);
        rect.anchoredPosition = new Vector2(0f, ResolveSkipButtonAnchoredY());
    }

    private float ResolveSkipButtonAnchoredY()
    {
        var activeGroup = ResolveActiveDynamicResponseGroup();
        var optionsRect = activeGroup != null ? activeGroup.GetComponent<RectTransform>() : null;
        if (optionsRect == null)
        {
            return -430f;
        }

        var optionHeight = Mathf.Max(90f, optionsRect.rect.height);
        var y = optionsRect.anchoredPosition.y - optionHeight - 30f;
        return Mathf.Clamp(y, -560f, -320f);
    }

    private static void SetNumberInputVisible(TMP_InputField input, bool visible)
    {
        if (input != null)
        {
            input.gameObject.SetActive(visible);
        }
    }

    private static void SetLabelVisible(TMP_Text label, bool visible)
    {
        if (label != null)
        {
            label.gameObject.SetActive(visible);
        }
    }

    private static void SetPlaceholder(TMP_InputField input, string value)
    {
        if (input == null || input.placeholder == null)
        {
            return;
        }

        if (input.placeholder is TMP_Text placeholder)
        {
            placeholder.text = value ?? string.Empty;
        }
    }

    private static void ConfigureInputHeight(TMP_InputField input, float height)
    {
        if (input == null)
        {
            return;
        }

        var layout = input.GetComponent<LayoutElement>();
        if (layout != null)
        {
            layout.preferredHeight = height;
            layout.minHeight = height;
        }
    }

    private static bool UsesTextInput(QuestionnaireQuestionStep step)
    {
        return step != null && string.Equals(step.type, "text", StringComparison.OrdinalIgnoreCase);
    }

    private static bool UsesTextAreaInput(QuestionnaireQuestionStep step)
    {
        return step != null && string.Equals(step.type, "textarea", StringComparison.OrdinalIgnoreCase);
    }

    private static bool UsesNumberInput(QuestionnaireQuestionStep step)
    {
        return step != null && string.Equals(step.type, "number", StringComparison.OrdinalIgnoreCase);
    }

    private static bool UsesNumberPairInput(QuestionnaireQuestionStep step)
    {
        return step != null && string.Equals(step.type, "number_pair", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolvePairValueKey(QuestionnaireQuestionStep step, int index)
    {
        if (step != null && step.values != null && index < step.values.Length && !string.IsNullOrWhiteSpace(step.values[index]))
        {
            return step.values[index];
        }

        return index == 0 ? "number_1" : "number_2";
    }

    private static bool TryParseInputNumber(TMP_InputField input, out double value)
    {
        value = 0d;
        if (input == null || string.IsNullOrWhiteSpace(input.text))
        {
            return false;
        }

        var text = input.text.Trim();
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
               double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }

    private bool ShouldPresentStep(QuestionnaireQuestionStep step)
    {
        if (step == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(step.visibleIfField))
        {
            return true;
        }

        if (!_answerValuesByField.TryGetValue(step.visibleIfField, out var value))
        {
            return false;
        }

        return MatchesVisibleIfValue(value, step.visibleIfEquals);
    }

    private static bool MatchesVisibleIfValue(object value, bool expected)
    {
        if (value is bool boolValue)
        {
            return boolValue == expected;
        }

        if (value is string stringValue)
        {
            if (bool.TryParse(stringValue, out var parsedBool))
            {
                return parsedBool == expected;
            }

            return string.Equals(stringValue, expected ? "1" : "0", StringComparison.OrdinalIgnoreCase);
        }

        if (value is int intValue)
        {
            return (intValue != 0) == expected;
        }

        if (value is double doubleValue)
        {
            return (Math.Abs(doubleValue) > double.Epsilon) == expected;
        }

        if (value is float floatValue)
        {
            return (Mathf.Abs(floatValue) > Mathf.Epsilon) == expected;
        }

        return false;
    }

    private static bool IsHiddenStep(QuestionnaireQuestionStep step)
    {
        return step != null && string.Equals(step.type, "hidden", StringComparison.OrdinalIgnoreCase);
    }

    private void RecordHiddenAnswer(QuestionnaireQuestionStep step)
    {
        if (questionnairePanel == null || step == null)
        {
            return;
        }

        var value = ResolveHiddenValue(step.field);
        questionnairePanel.RecordAnswer(new QuestionnaireAnswer
        {
            question_id = step.questionId,
            key = step.field,
            field = step.field,
            type = step.type,
            value = value,
            label = step.prompt,
            response_time_ms = 0,
            reaction_time_ms = 0,
            order = step.order > 0 ? step.order : _currentDynamicQuestionIndex + 1
        });
        SetAnswerValue(step, value);
    }

    private void RecordMissingHiddenAnswers()
    {
        if (_dynamicSteps == null)
        {
            return;
        }

        for (var i = 0; i < _dynamicSteps.Length; i++)
        {
            var step = _dynamicSteps[i];
            if (!IsHiddenStep(step) || string.IsNullOrWhiteSpace(step.field) || _answerValuesByField.ContainsKey(step.field))
            {
                continue;
            }

            RecordHiddenAnswer(step);
        }
    }

    private string ResolveHiddenValue(string field)
    {
        if (string.Equals(field, "session_id", StringComparison.OrdinalIgnoreCase))
        {
            return _runtimeSessionId;
        }

        if (string.Equals(field, "scenario_id", StringComparison.OrdinalIgnoreCase))
        {
            return _runtimeScenarioId;
        }

        if (string.Equals(field, "participant_code", StringComparison.OrdinalIgnoreCase))
        {
            return _runtimeParticipantCode;
        }

        return string.Empty;
    }

    private string ResolveDefaultInputValue(QuestionnaireQuestionStep step)
    {
        if (step != null &&
            string.Equals(step.field, "participant_code", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(_runtimeParticipantCode))
        {
            return _runtimeParticipantCode;
        }

        return string.Empty;
    }

    private void SetAnswerValue(QuestionnaireQuestionStep step, object value)
    {
        if (step == null || string.IsNullOrWhiteSpace(step.field))
        {
            return;
        }

        _answerValuesByField[step.field] = value;
    }

    private static bool IsNumberInRange(QuestionnaireQuestionStep step, double value)
    {
        if (step == null)
        {
            return true;
        }

        if (step.hasMin && value < step.min)
        {
            return false;
        }

        if (step.hasMax && value > step.max)
        {
            return false;
        }

        return true;
    }

    private string BuildQuestionTitle(QuestionnaireQuestionStep step)
    {
        if (step == null)
        {
            return string.Empty;
        }

        return step.prompt ?? string.Empty;
    }

    private void UpdateScaleAnchorLabels(Transform buttonsRoot, QuestionnaireQuestionStep step, int optionCount)
    {
        var shouldShow =
            buttonsRoot != null &&
            step != null &&
            IsNumericScaleLayout(step, optionCount) &&
            (!string.IsNullOrWhiteSpace(step.minLabel) || !string.IsNullOrWhiteSpace(step.maxLabel));

        if (!shouldShow)
        {
            SetScaleAnchorLabelsVisible(false);
            return;
        }

        EnsureScaleAnchorLabels(buttonsRoot);
        if (_scaleAnchorLabelsRoot == null)
        {
            return;
        }

        _scaleAnchorLabelsRoot.gameObject.SetActive(true);
        if (_scaleMinAnchorLabel != null)
        {
            _scaleMinAnchorLabel.text = step.minLabel ?? string.Empty;
        }

        if (_scaleMaxAnchorLabel != null)
        {
            _scaleMaxAnchorLabel.text = step.maxLabel ?? string.Empty;
        }

        var optionsRect = buttonsRoot as RectTransform;
        var optionsWidth = optionsRect != null
            ? Mathf.Max(1f, Mathf.Max(optionsRect.rect.width, optionsRect.sizeDelta.x))
            : 820f;

        _scaleAnchorLabelsRoot.sizeDelta = new Vector2(optionsWidth, 34f);

        var layoutElement = _scaleAnchorLabelsRoot.GetComponent<LayoutElement>();
        if (layoutElement != null)
        {
            layoutElement.minWidth = optionsWidth;
            layoutElement.preferredWidth = optionsWidth;
            layoutElement.minHeight = 28f;
            layoutElement.preferredHeight = 34f;
            layoutElement.flexibleWidth = 0f;
            layoutElement.flexibleHeight = 0f;
        }

        var parentLayout = _scaleAnchorLabelsRoot.parent != null
            ? _scaleAnchorLabelsRoot.parent.GetComponent<LayoutGroup>()
            : null;

        if (parentLayout != null)
        {
            var targetIndex = buttonsRoot.GetSiblingIndex();
            if (_scaleAnchorLabelsRoot.GetSiblingIndex() < targetIndex)
            {
                targetIndex--;
            }

            _scaleAnchorLabelsRoot.SetSiblingIndex(Mathf.Max(0, targetIndex));
            return;
        }

        if (optionsRect != null)
        {
            _scaleAnchorLabelsRoot.anchorMin = optionsRect.anchorMin;
            _scaleAnchorLabelsRoot.anchorMax = optionsRect.anchorMax;
            _scaleAnchorLabelsRoot.pivot = new Vector2(0.5f, 0.5f);
            _scaleAnchorLabelsRoot.anchoredPosition = new Vector2(
                0f,
                optionsRect.anchoredPosition.y + optionsRect.rect.height * 0.5f + 34f);
        }
    }

    private void EnsureScaleAnchorLabels(Transform buttonsRoot)
    {
        if (buttonsRoot == null)
        {
            return;
        }

        var parent = buttonsRoot.parent != null ? buttonsRoot.parent : transform;
        if (_scaleAnchorLabelsRoot != null && _scaleAnchorLabelsRoot.parent != parent)
        {
            _scaleAnchorLabelsRoot.SetParent(parent, false);
        }

        if (_scaleAnchorLabelsRoot == null)
        {
            var labelsObject = new GameObject("ScaleAnchorLabels", typeof(RectTransform), typeof(LayoutElement));
            labelsObject.transform.SetParent(parent, false);
            _scaleAnchorLabelsRoot = labelsObject.GetComponent<RectTransform>();
            _scaleMinAnchorLabel = CreateScaleAnchorLabel(_scaleAnchorLabelsRoot, "MinLabel", TextAlignmentOptions.Left);
            _scaleMaxAnchorLabel = CreateScaleAnchorLabel(_scaleAnchorLabelsRoot, "MaxLabel", TextAlignmentOptions.Right);
        }

        ConfigureScaleAnchorLabel(_scaleMinAnchorLabel, 0f, 0.5f, TextAlignmentOptions.Left);
        ConfigureScaleAnchorLabel(_scaleMaxAnchorLabel, 0.5f, 1f, TextAlignmentOptions.Right);
    }

    private static TMP_Text CreateScaleAnchorLabel(Transform parent, string name, TextAlignmentOptions alignment)
    {
        var labelObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);

        var label = labelObject.GetComponent<TextMeshProUGUI>();
        label.fontSize = 22f;
        label.fontStyle = FontStyles.Bold;
        label.color = new Color32(95, 107, 122, 255);
        label.alignment = alignment;
        label.enableAutoSizing = true;
        label.fontSizeMin = 16f;
        label.fontSizeMax = 24f;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.margin = new Vector4(0f, 0f, 0f, 0f);
        label.raycastTarget = false;
        return label;
    }

    private static void ConfigureScaleAnchorLabel(TMP_Text label, float anchorMinX, float anchorMaxX, TextAlignmentOptions alignment)
    {
        if (label == null)
        {
            return;
        }

        label.alignment = alignment;
        var rectTransform = label.GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            return;
        }

        rectTransform.anchorMin = new Vector2(anchorMinX, 0f);
        rectTransform.anchorMax = new Vector2(anchorMaxX, 1f);
        rectTransform.pivot = new Vector2(anchorMinX <= 0f ? 0f : 1f, 0.5f);
        rectTransform.offsetMin = anchorMinX <= 0f ? Vector2.zero : new Vector2(8f, 0f);
        rectTransform.offsetMax = anchorMaxX >= 1f ? Vector2.zero : new Vector2(-8f, 0f);
    }

    private void SetScaleAnchorLabelsVisible(bool visible)
    {
        if (_scaleAnchorLabelsRoot != null)
        {
            _scaleAnchorLabelsRoot.gameObject.SetActive(visible);
        }
    }

    private int CountVisibleUserSteps()
    {
        var count = 0;
        if (_dynamicSteps == null)
        {
            return count;
        }

        for (var i = 0; i < _dynamicSteps.Length; i++)
        {
            if (ShouldCountAsUserStep(_dynamicSteps[i]))
            {
                count++;
            }
        }

        return count;
    }

    private int CountVisibleUserStepsUntil(int index)
    {
        var count = 0;
        if (_dynamicSteps == null)
        {
            return count;
        }

        for (var i = 0; i <= index && i < _dynamicSteps.Length; i++)
        {
            if (ShouldCountAsUserStep(_dynamicSteps[i]))
            {
                count++;
            }
        }

        return Mathf.Max(1, count);
    }

    private bool ShouldCountAsUserStep(QuestionnaireQuestionStep step)
    {
        return step != null && !IsHiddenStep(step) && ShouldPresentStep(step);
    }

    private void ResolveDynamicProgressBar()
    {
        if (dynamicProgressBar != null)
        {
            return;
        }

        var searchRoot = dynamicQuestionContainer != null
            ? dynamicQuestionContainer
            : (root != null ? root.transform : transform);

        dynamicProgressBar = searchRoot.GetComponentInChildren<ProgressBarUI>(true);
        if (dynamicProgressBar == null && searchRoot != transform)
        {
            dynamicProgressBar = GetComponentInChildren<ProgressBarUI>(true);
        }
    }

    private static string FormatQuestionProgress(int currentQuestion, int totalQuestions)
    {
        if (totalQuestions <= 0)
        {
            return AppLocalization.T("question.progress.default");
        }

        return AppLocalization.F("question.progress", Mathf.Clamp(currentQuestion, 1, totalQuestions), totalQuestions);
    }

    private void ResetSelectableOptionButtons()
    {
        var activeGroup = ResolveActiveDynamicResponseGroup();
        var options = activeGroup != null
            ? activeGroup.GetComponentsInChildren<SelectableOptionButton>(true)
            : GetComponentsInChildren<SelectableOptionButton>(true);

        for (var i = 0; i < options.Length; i++)
        {
            if (options[i] != null)
            {
                options[i].SetSelected(false);
            }
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private int ResolveRequiredButtonCapacity()
    {
        var maxStepOptions = QuestionnaireStepBuilder.GetMaxOptionCount(_dynamicSteps);
        var scaleOptions = Mathf.Max(0, defaultScaleMax - defaultScaleMin + 1);
        return Mathf.Clamp(Mathf.Max(dynamicButtonCapacity, maxStepOptions, scaleOptions), 1, 12);
    }

    private void EnsureDynamicOptionCapacity(TimedButtonResponseGroup group, int requiredCount)
    {
        if (group == null)
        {
            return;
        }

        requiredCount = Mathf.Clamp(requiredCount, 1, 12);
        var buttonsRoot = group.transform;
        var canAutoCreateButtons = CanManageOptionLayout(buttonsRoot);
        var existingButtons = buttonsRoot.GetComponentsInChildren<Button>(true);

        if (canAutoCreateButtons)
        {
            for (var i = existingButtons.Length; i < requiredCount; i++)
            {
                CreateOptionButton(buttonsRoot, i + 1);
            }
        }

        ConfigureDynamicOptionLayout(buttonsRoot, requiredCount);
        group.RefreshBindings();
    }

    private void HandleDynamicResponseSubmitted(TimedButtonResponse response)
    {
        if (response == null || questionnairePanel == null || _dynamicSteps == null || _currentDynamicQuestionIndex >= _dynamicSteps.Length)
        {
            return;
        }

        var step = _dynamicSteps[_currentDynamicQuestionIndex];
        QuestionnaireResponseRecorder.Apply(questionnairePanel, step, response, _currentDynamicQuestionIndex + 1);
        SetAnswerValue(step, QuestionnaireResponseRecorder.ResolveResponseValue(step, response));
        _currentDynamicQuestionIndex++;
        PresentDynamicQuestion();
    }

    private void CompleteDynamicQuestionnaire()
    {
        PushCurrentInputValues();
        ResolveActiveDynamicResponseGroup()?.ClearResponse();
        SetDynamicInputVisible(false);
        SetScaleAnchorLabelsVisible(false);
        _optionalButtonSkipActive = false;
        _dynamicQuestionnaireActive = false;
        questionnairePanel?.Confirm();
        onConfirm?.Invoke();
    }

    private void SkipCurrentQuestionnaire()
    {
        RecordMissingHiddenAnswers();
        _lastSubmissionSkipped = true;
        CompleteDynamicQuestionnaire();
        Debug.Log("[QuestionnairePanelUI] Questionnaire skipped with hidden shortcut Ctrl+Shift+S.");
    }

    private static bool IsSkipQuestionnaireShortcutPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            var controlPressed = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            var shiftPressed = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            return keyboard.f8Key.wasPressedThisFrame ||
                   (controlPressed && shiftPressed && keyboard.sKey.wasPressedThisFrame);
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        var legacyControlPressed = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
        var legacyShiftPressed = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        return UnityEngine.Input.GetKeyDown(KeyCode.F8) ||
               (legacyControlPressed && legacyShiftPressed && UnityEngine.Input.GetKeyDown(KeyCode.S));
#else
        return false;
#endif
    }

    private static TMP_Text CreateText(Transform parent, string name, int fontSize, TextAlignmentOptions alignment, FontStyles fontStyle)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
        textObject.transform.SetParent(parent, false);

        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = string.Empty;
        text.fontSize = fontSize;
        text.fontStyle = fontStyle | FontStyles.Bold;
        text.alignment = alignment;
        text.color = new Color32(14, 27, 51, 255);
        text.enableWordWrapping = true;
        text.margin = new Vector4(10f, 4f, 10f, 4f);

        var layout = textObject.GetComponent<LayoutElement>();
        layout.minHeight = fontSize + 12f;
        layout.preferredHeight = fontSize * 2f;

        return text;
    }

    private static Button CreateOptionButton(Transform parent, int index)
    {
        var buttonObject = new GameObject("Option " + index, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        buttonObject.transform.SetParent(parent, false);

        var accent = new Color32(16, 42, 86, 255);
        var image = buttonObject.GetComponent<Image>();
        image.color = Color.white;
        ConfigureOptionImage(image);

        var button = buttonObject.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = image;

        var outline = buttonObject.AddComponent<Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(1f, -1f);

        var layout = buttonObject.GetComponent<LayoutElement>();
        layout.minWidth = 76f;
        layout.preferredWidth = 76f;
        layout.minHeight = 76f;
        layout.preferredHeight = 76f;

        var label = CreateText(buttonObject.transform, "Label", 24, TextAlignmentOptions.Center, FontStyles.Bold);
        label.color = accent;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 32f;
        ConfigureStretch(label.GetComponent<RectTransform>(), 20f, 10f, 20f, 10f);

        var selectableOption = buttonObject.AddComponent<SelectableOptionButton>();
        selectableOption.SetPalette(Color.white, accent, accent, accent, accent, accent, Color.white, Color.white);
        selectableOption.Initialize(string.Empty, index, false, label, null);

        var shadow = buttonObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.1f);
        shadow.effectDistance = new Vector2(0f, -2f);

        var animator = buttonObject.AddComponent<LeanUIButtonAnimator>();
        animator.ConfigureMotion(1.035f, 0.94f, 0f, 0f, 0.05f);

        return button;
    }

    private static void ConfigureOptionImage(Image image)
    {
        if (image == null)
        {
            return;
        }

#if UNITY_EDITOR
        if (image.sprite == null)
        {
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedButtonSpritePath);
        }
#endif

        if (image.sprite != null)
        {
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 1f;
        }
    }

    private static void ConfigureDynamicOptionLayout(Transform buttonsRoot, int capacity, QuestionnaireQuestionStep step = null)
    {
        if (buttonsRoot == null)
        {
            return;
        }

        if (!CanManageOptionLayout(buttonsRoot))
        {
            ApplyVrOptionButtonStyles(buttonsRoot, capacity, step);
            return;
        }

        capacity = Mathf.Clamp(capacity, 1, 12);
        var grid = buttonsRoot.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = buttonsRoot.gameObject.AddComponent<GridLayoutGroup>();
        }

        var spec = ResolveOptionLayoutSpec(step, capacity);
        var columns = spec.Columns;
        var rows = Mathf.CeilToInt(capacity / (float)columns);
        var cellSize = spec.CellSize;
        var spacing = spec.Spacing;
        var width = columns * cellSize.x + Mathf.Max(0, columns - 1) * spacing.x;
        var height = rows * cellSize.y + Mathf.Max(0, rows - 1) * spacing.y;

        grid.cellSize = cellSize;
        grid.spacing = spacing;
        grid.childAlignment = TextAnchor.MiddleCenter;
        grid.startAxis = GridLayoutGroup.Axis.Horizontal;
        grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        var rectTransform = buttonsRoot as RectTransform;
        if (rectTransform != null)
        {
            rectTransform.pivot = new Vector2(0.5f, rectTransform.pivot.y);
            rectTransform.anchoredPosition = new Vector2(0f, rectTransform.anchoredPosition.y);
            rectTransform.sizeDelta = new Vector2(width, height);
        }

        var layout = buttonsRoot.GetComponent<LayoutElement>();
        if (layout == null)
        {
            layout = buttonsRoot.gameObject.AddComponent<LayoutElement>();
        }

        layout.minHeight = height;
        layout.preferredHeight = height;
        layout.minWidth = width;
        layout.preferredWidth = width;

        ApplyVrOptionButtonStyles(buttonsRoot, capacity, step);
    }

    private static void ApplyVrOptionButtonStyles(Transform buttonsRoot, int activeCount, QuestionnaireQuestionStep step = null)
    {
        if (buttonsRoot == null)
        {
            return;
        }

        activeCount = Mathf.Clamp(activeCount, 0, 12);
        var spec = ResolveOptionLayoutSpec(step, activeCount);
        var cellSize = spec.CellSize;
        var buttons = buttonsRoot.GetComponentsInChildren<Button>(true);

        for (var i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            if (button == null)
            {
                continue;
            }

            button.transition = Selectable.Transition.None;

            var rectTransform = button.GetComponent<RectTransform>();
            if (rectTransform != null && CanManageOptionLayout(button.transform.parent))
            {
                rectTransform.sizeDelta = cellSize;
            }

            var image = button.targetGraphic as Image;
            if (image == null)
            {
                image = button.GetComponent<Image>();
            }

            if (image != null)
            {
                button.targetGraphic = image;
                image.color = ButtonNormal;
                image.raycastTarget = true;
                ConfigureOptionImage(image);
            }

            var outline = button.GetComponent<Outline>();
            if (outline == null)
            {
                outline = button.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = ButtonBorder;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;

            var shadow = button.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = button.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.1f);
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;

            var label = button.GetComponentInChildren<TMP_Text>(true);
            ApplyReadableOptionLabel(label, step, activeCount);

            var selectableOption = button.GetComponent<SelectableOptionButton>();
            if (selectableOption != null)
            {
                selectableOption.SetPalette(
                    ButtonNormal,
                    ButtonBorder,
                    ButtonAccent,
                    ButtonSelected,
                    ButtonSelected,
                    ButtonSelected,
                    Color.white,
                    Color.white);
            }

            var animator = button.GetComponent<LeanUIButtonAnimator>();
            if (animator == null)
            {
                animator = button.gameObject.AddComponent<LeanUIButtonAnimator>();
            }

            animator.ConfigureMotion(1.035f, 0.94f, 0f, 0f, 0.05f);
        }
    }

    private static OptionLayoutSpec ResolveOptionLayoutSpec(QuestionnaireQuestionStep step, int activeCount)
    {
        activeCount = Mathf.Clamp(activeCount, 1, 12);

        if (IsNumericScaleLayout(step, activeCount))
        {
            return new OptionLayoutSpec(activeCount, new Vector2(104f, 84f), new Vector2(16f, 0f), true);
        }

        if (activeCount <= 2)
        {
            return new OptionLayoutSpec(activeCount, new Vector2(264f, 78f), new Vector2(16f, 0f), false);
        }

        if (activeCount <= 4)
        {
            return new OptionLayoutSpec(activeCount, new Vector2(184f, 78f), new Vector2(16f, 0f), false);
        }

        if (activeCount <= 5)
        {
            return new OptionLayoutSpec(activeCount, new Vector2(164f, 82f), new Vector2(14f, 0f), false);
        }

        if (activeCount <= 6)
        {
            return new OptionLayoutSpec(3, new Vector2(178f, 76f), new Vector2(14f, 14f), false);
        }

        return new OptionLayoutSpec(4, new Vector2(136f, 72f), new Vector2(12f, 12f), false);
    }

    private static bool CanManageOptionLayout(Transform buttonsRoot)
    {
        return buttonsRoot != null && string.Equals(buttonsRoot.name, "Options", StringComparison.Ordinal);
    }

    private static bool IsNumericScaleLayout(QuestionnaireQuestionStep step, int optionCount)
    {
        if (step == null || optionCount <= 0 || optionCount > 7)
        {
            return false;
        }

        for (var i = 0; i < optionCount; i++)
        {
            var label = ResolveOptionLabel(step, i);
            if (string.IsNullOrWhiteSpace(label) || !int.TryParse(label.Trim(), out _))
            {
                return false;
            }
        }

        return true;
    }

    private static int GetOptionCount(QuestionnaireQuestionStep step)
    {
        if (step == null)
        {
            return 0;
        }

        var count = 0;
        count = Mathf.Max(count, step.labels != null ? step.labels.Length : 0);
        count = Mathf.Max(count, step.values != null ? step.values.Length : 0);
        count = Mathf.Max(count, step.numericValues != null ? step.numericValues.Length : 0);
        return count;
    }

    private void CacheDynamicOptionButtons()
    {
        var activeGroup = ResolveActiveDynamicResponseGroup();
        if (activeGroup == null)
        {
            _dynamicButtons = Array.Empty<Button>();
            _dynamicButtonLabels = Array.Empty<TMP_Text>();
            return;
        }

        _dynamicButtons = activeGroup.GetComponentsInChildren<Button>(true);
        _dynamicButtonLabels = new TMP_Text[_dynamicButtons.Length];
        for (var i = 0; i < _dynamicButtons.Length; i++)
        {
            _dynamicButtonLabels[i] = _dynamicButtons[i] != null
                ? _dynamicButtons[i].GetComponentInChildren<TMP_Text>(true)
                : null;
        }
    }

    private void ApplyOptionLabels(QuestionnaireQuestionStep step, int optionCount)
    {
        if (_dynamicButtons == null || _dynamicButtons.Length == 0)
        {
            CacheDynamicOptionButtons();
        }

        for (var i = 0; i < _dynamicButtonLabels.Length; i++)
        {
            if (_dynamicButtonLabels[i] != null)
            {
                _dynamicButtonLabels[i].text = i < optionCount ? ResolveOptionLabel(step, i) : string.Empty;
                ApplyReadableOptionLabel(_dynamicButtonLabels[i], step, optionCount);
            }
        }
    }

    private static void ApplyReadableOptionLabel(TMP_Text label, QuestionnaireQuestionStep step, int optionCount)
    {
        if (label == null)
        {
            return;
        }

        var numericScale = IsNumericScaleLayout(step, optionCount);
        label.fontStyle |= FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = numericScale ? 38f : 24f;
        label.enableAutoSizing = true;
        label.fontSizeMin = numericScale ? 28f : 16f;
        label.fontSizeMax = numericScale ? 44f : 28f;
        label.enableWordWrapping = !numericScale;
        label.overflowMode = numericScale ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
        label.margin = numericScale ? new Vector4(8f, 4f, 8f, 4f) : new Vector4(12f, 6f, 12f, 6f);
        ConfigureStretch(label.GetComponent<RectTransform>(), 12f, 6f, 12f, 6f);
    }

    private void SetLegacySubmitButtonsVisible(bool visible)
    {
        var optionRoot = dynamicResponseGroup != null ? dynamicResponseGroup.transform : null;
        var buttons = GetComponentsInChildren<Button>(true);
        for (var i = 0; i < buttons.Length; i++)
        {
            var button = buttons[i];
            if (button == null || IsUnder(button.transform, optionRoot))
            {
                continue;
            }

            var normalizedName = QuestionnaireStepBuilder.NormalizeLookup(button.gameObject.name);
            if (normalizedName.Contains("continue") || normalizedName.Contains("submit"))
            {
                button.gameObject.SetActive(visible);
            }
        }
    }

    private static string ResolveOptionLabel(QuestionnaireQuestionStep step, int index)
    {
        if (step == null)
        {
            return string.Empty;
        }

        if (step.labels != null && index < step.labels.Length && !string.IsNullOrEmpty(step.labels[index]))
        {
            return step.labels[index];
        }

        if (step.values != null && index < step.values.Length)
        {
            return step.values[index] ?? string.Empty;
        }

        return string.Empty;
    }

    private static bool IsUnder(Transform child, Transform possibleParent)
    {
        return child != null && possibleParent != null && child.IsChildOf(possibleParent);
    }

    private static void ConfigureStretch(RectTransform rectTransform, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        if (rectTransform == null)
        {
            return;
        }

        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = new Vector2(left, bottom);
        rectTransform.offsetMax = new Vector2(-right, -top);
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

    private void SetVisible(bool visible)
    {
        ResolveVisibilityRoot().SetActive(visible);
    }

    private GameObject ResolveVisibilityRoot()
    {
        if (root != null && (root == gameObject || root.transform.IsChildOf(transform)))
        {
            return root;
        }

        return gameObject;
    }
}
