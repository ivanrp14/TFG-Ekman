using System;
using TMPro;
using TfgEkman.UI;
using TfgVrEkman;
using TfgVrEkman.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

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
        PushCurrentInputValues();
        RefreshInputState();
    }

    private void OnDestroy()
    {
        BindDynamicResponseGroup(null);
        UnbindInputEvents();
    }

    public void Show()
    {
        questionnairePanel?.ResetConfirmation();
        questionnairePanel?.ResetAnswers();
        SetVisible(true);
        StartDynamicQuestionnaire();
    }

    public void Hide()
    {
        ResolveActiveDynamicResponseGroup()?.ClearResponse();
        questionnairePanel?.ResetConfirmation();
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

    public QuestionnaireRequest BuildRequest()
    {
        PushCurrentInputValues();
        return questionnairePanel != null ? questionnairePanel.BuildRequest() : new QuestionnaireRequest();
    }

    public void SetDefinition(QuestionnaireDefinitionResponse definition)
    {
        questionnairePanel?.SetQuestionnaireMetadata(definition);
        _dynamicSteps = QuestionnaireStepBuilder.BuildSteps(definition, defaultScaleMin, defaultScaleMax);
        PrepareDynamicQuestionnaireSurface();
    }

    public void SetFreeNotes(string value)
    {
        questionnairePanel?.SetFreeNotes(value);
    }

    private void EnsureDefaultDynamicSteps()
    {
        if (_dynamicSteps != null && _dynamicSteps.Length > 0)
        {
            return;
        }

        _dynamicSteps = QuestionnaireStepBuilder.BuildDefaultSteps(defaultScaleMin, defaultScaleMax);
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
        var activeGroup = ResolveActiveDynamicResponseGroup();
        BindDynamicResponseGroup(activeGroup);
        ResolveDynamicProgressBar();

        if (_dynamicSteps == null || _dynamicSteps.Length == 0 || _currentDynamicQuestionIndex >= _dynamicSteps.Length)
        {
            CompleteDynamicQuestionnaire();
            return;
        }

        var step = _dynamicSteps[_currentDynamicQuestionIndex];
        var title = step != null ? step.prompt : string.Empty;
        var currentQuestion = _currentDynamicQuestionIndex + 1;
        var totalQuestions = _dynamicSteps.Length;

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
        }

        BindDynamicResponseGroup(activeGroup);
        activeGroup?.BeginResponseWindow();
        onQuestionChanged?.Invoke();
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
            return "PREGUNTA";
        }

        return "PREGUNTA " + Mathf.Clamp(currentQuestion, 1, totalQuestions) + " DE " + totalQuestions;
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

        QuestionnaireResponseRecorder.Apply(questionnairePanel, _dynamicSteps[_currentDynamicQuestionIndex], response, _currentDynamicQuestionIndex + 1);
        _currentDynamicQuestionIndex++;
        PresentDynamicQuestion();
    }

    private void CompleteDynamicQuestionnaire()
    {
        PushCurrentInputValues();
        ResolveActiveDynamicResponseGroup()?.ClearResponse();
        questionnairePanel?.Confirm();
        onConfirm?.Invoke();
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
        shadow.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.18f);
        shadow.effectDistance = new Vector2(0f, -4f);

        var animator = buttonObject.AddComponent<LeanUIButtonAnimator>();
        animator.ConfigureMotion(1.035f, 0.94f, 0f, 0f, 0.05f);

        return button;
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
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;

        var rectTransform = buttonsRoot as RectTransform;
        if (rectTransform != null)
        {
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
                image.pixelsPerUnitMultiplier = 1f;
            }

            var outline = button.GetComponent<Outline>();
            if (outline == null)
            {
                outline = button.gameObject.AddComponent<Outline>();
            }

            outline.effectColor = ButtonBorder;
            outline.effectDistance = spec.NumericScale ? new Vector2(2.5f, -2.5f) : new Vector2(2f, -2f);
            outline.useGraphicAlpha = true;

            var shadow = button.GetComponent<Shadow>();
            if (shadow == null)
            {
                shadow = button.gameObject.AddComponent<Shadow>();
            }

            shadow.effectColor = new Color(0.02f, 0.04f, 0.08f, 0.18f);
            shadow.effectDistance = spec.NumericScale ? new Vector2(0f, -5f) : new Vector2(0f, -4f);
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
            return new OptionLayoutSpec(2, new Vector2(264f, 78f), new Vector2(16f, 14f), false);
        }

        if (activeCount <= 5)
        {
            return new OptionLayoutSpec(3, new Vector2(178f, 82f), new Vector2(14f, 14f), false);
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
        if (step == null || optionCount <= 0 || optionCount > 5)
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
