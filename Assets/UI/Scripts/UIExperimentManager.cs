using System;
using System.Collections.Generic;
using TfgVrEkman;
using TfgVrEkman.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TfgEkman.UI
{
    [ExecuteAlways]
    public sealed class UIExperimentManager : MonoBehaviour
    {
        private const string UiSceneName = "UIScene";

        private static readonly Color BackgroundColor = Hex("#F4F6FA");
        private static readonly Color CardColor = Hex("#FFFFFF");
        private static readonly Color Navy = Hex("#102A56");
        private static readonly Color NavyDark = Hex("#071A36");
        private static readonly Color MainText = Hex("#0E1B33");
        private static readonly Color SecondaryText = Hex("#26354D");
        private static readonly Color Border = Hex("#DCE3EC");
        private static readonly Color ProgressBackground = Hex("#E4E8EF");
        private static readonly Color CalloutBackground = Hex("#F2F6FC");
        private static readonly Color SelectedLight = Hex("#EEF4FF");
        private static readonly Color White = Hex("#FFFFFF");

        private const float MinimumBodyFontSize = 22f;
        private const float MinimumButtonFontSize = 22f;
        private const float MinimumProgressFontSize = 16f;
        private const float MinimumQuestionFontSize = 40f;
        private const float ProgressSlicePixelsPerUnitMultiplier = 7f;

        private static readonly string[] GeneratedObjectNames =
        {
            "Background",
            "MainCard",
            "Stepper",
            "ScreenContainer",
            "Screen_Instructions",
            "Screen_SelfAssessment",
            "Screen_Emotion",
            "Screen_Final",
            "LoadingPanel"
        };

        [Header("Scene")]
        [SerializeField] private bool autoBuildOnAwake = true;
        [SerializeField] private bool preserveManualUiEdits = true;
        [SerializeField] private GameObject screenInstructions;
        [SerializeField] private GameObject screenSelfAssessment;
        [SerializeField] private GameObject screenEmotion;
        [SerializeField] private GameObject screenFinal;

        [Header("UI")]
        [SerializeField] private StepperUI stepper;
        [SerializeField] private ProgressBarUI selfAssessmentProgress;
        [SerializeField] private ProgressBarUI emotionProgress;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button confirmEmotionButton;

        [Header("Fonts")]
        [SerializeField] private TMP_FontAsset titleFont;
        [SerializeField] private TMP_FontAsset bodyFont;

        [Header("Sprites")]
        [SerializeField] private Sprite roundedSprite;
        [SerializeField] private Sprite facePlaceholderSprite;

        [Header("Answers")]
        [SerializeField] private int selectedRating;
        [SerializeField] private string selectedEmotion = string.Empty;

        private readonly List<SelectableOptionButton> ratingButtons = new List<SelectableOptionButton>();
        private readonly List<SelectableOptionButton> emotionButtons = new List<SelectableOptionButton>();
        private int currentScreenIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InstallBootstrap()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            TryBootstrap(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryBootstrap(scene);
        }

        private static void TryBootstrap(Scene scene)
        {
            if (!scene.IsValid() || scene.name != UiSceneName)
            {
                return;
            }

            UIExperimentManager existingManager = FindExistingManager();
            if (existingManager != null)
            {
                return;
            }

            GameObject managerObject = new GameObject("UIManager");
            managerObject.AddComponent<UIExperimentManager>();
        }

        private static UIExperimentManager FindExistingManager()
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<UIExperimentManager>(FindObjectsInactive.Include);
#else
            return FindObjectOfType<UIExperimentManager>(true);
#endif
        }

        private void Awake()
        {
            EnsureBuilt();
        }

        private void OnEnable()
        {
            AppLocalization.LanguageChanged -= HandleLanguageChanged;
            AppLocalization.LanguageChanged += HandleLanguageChanged;

            if (!Application.isPlaying)
            {
                EnsureBuilt();
            }
        }

        private void OnDisable()
        {
            AppLocalization.LanguageChanged -= HandleLanguageChanged;
        }

        private void Update()
        {
            if (!Application.isPlaying || SceneManager.GetActiveScene().name != UiSceneName)
            {
                return;
            }

            if (IsSkipQuestionnaireShortcutPressed())
            {
                SkipActiveQuestionnaireScreen();
            }
        }

        private void HandleLanguageChanged()
        {
            RebindExistingUi();
            ApplyLocalizedStaticTexts();
            if (IsUiScene())
            {
                ApplyGeneratedUiDefaultsIfAllowed();
            }
        }

        private void EnsureBuilt()
        {
            ResolveVisualAssets();

            var isUiScene = IsUiScene();
            if (autoBuildOnAwake && isUiScene && !IsSceneUiReady())
            {
                RebuildSceneUI();
            }

            RebindExistingUi();
            ApplyLocalizedStaticTexts();
            if (isUiScene)
            {
                ApplyGeneratedUiDefaultsIfAllowed();
                HideLoadingOverlay();
                ShowInstructions();
            }
        }

        private static bool IsUiScene()
        {
            return SceneManager.GetActiveScene().name == UiSceneName;
        }

        private void ApplyGeneratedUiDefaultsIfAllowed()
        {
            if (preserveManualUiEdits)
            {
                return;
            }

            ApplyReadableTextStyles();
            ApplyReadableButtonSizing();
            ApplyReadableLayout();
            ApplyUiMotion();
        }

        [ContextMenu("Rebuild UIScene UI")]
        public void RebuildSceneUI()
        {
            ResolveVisualAssets();
            ClearGeneratedUi();
            BuildUI();
            RebindExistingUi();
            ApplyLocalizedStaticTexts();
            ShowInstructions();

#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
        }

        public void ShowInstructions()
        {
            ShowScreen(0);
        }

        public void ShowSelfAssessment()
        {
            ShowScreen(1);
        }

        public void ShowEmotion()
        {
            ShowScreen(2);
        }

        public void ShowFinal()
        {
            ShowScreen(3);
        }

        public void SetVisualStep(int index)
        {
            currentScreenIndex = Mathf.Clamp(index, 0, 3);

            if (stepper != null)
            {
                stepper.SetStep(currentScreenIndex);
            }
        }

        public void Previous()
        {
            // Back navigation is intentionally disabled for this experiment flow.
        }

        public void SelectRating(int value)
        {
            selectedRating = value;

            for (int index = 0; index < ratingButtons.Count; index++)
            {
                ratingButtons[index].SetSelected(ratingButtons[index].NumericValue == selectedRating);
            }

            if (continueButton != null)
            {
                continueButton.interactable = selectedRating > 0;
            }

            Debug.Log($"Rating seleccionado: {selectedRating}");
        }

        public void SelectEmotion(string emotion)
        {
            selectedEmotion = emotion;

            for (int index = 0; index < emotionButtons.Count; index++)
            {
                emotionButtons[index].SetSelected(emotionButtons[index].Value == selectedEmotion);
            }

            if (confirmEmotionButton != null)
            {
                confirmEmotionButton.interactable = !string.IsNullOrWhiteSpace(selectedEmotion);
            }

            Debug.Log($"EmociÃ³n seleccionada: {selectedEmotion}");
        }

        public void ContinueFromSelfAssessment()
        {
            if (selectedRating <= 0)
            {
                return;
            }

            ShowEmotion();
        }

        private void SkipActiveQuestionnaireScreen()
        {
            if (currentScreenIndex != 1 || screenSelfAssessment == null || !screenSelfAssessment.activeInHierarchy)
            {
                return;
            }

            var questionnairePanelUi = screenSelfAssessment.GetComponent<QuestionnairePanelUI>();
            if (questionnairePanelUi != null)
            {
                questionnairePanelUi.Submit();
            }

            ShowEmotion();

            Debug.Log("[UIExperimentManager] Self-assessment skipped with hidden shortcut.");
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

        public void ConfirmEmotion()
        {
            if (string.IsNullOrWhiteSpace(selectedEmotion))
            {
                return;
            }

            Debug.Log($"EmociÃ³n confirmada: {selectedEmotion}");
            ShowFinal();
        }

        public void FinishExperiment()
        {
            Debug.Log("Experiment finalitzat");
            ResetSelections();
            ShowInstructions();
        }

        private void BuildUI()
        {
            EnsureEventSystem();

            Canvas canvas = GetOrCreateCanvas();
            transform.SetParent(canvas.transform, false);
            transform.SetAsLastSibling();
            gameObject.name = "UIManager";

            Image background = CreateImage("Background", canvas.transform, BackgroundColor, null, false);
            Stretch(background.rectTransform);

            Image mainCard = CreateImage("MainCard", canvas.transform, CardColor, roundedSprite, false);
            SetAnchored(mainCard.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1660f, 880f), Vector2.zero);
            Shadow cardShadow = mainCard.gameObject.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(7f / 255f, 26f / 255f, 54f / 255f, 0.12f);
            cardShadow.effectDistance = new Vector2(0f, -10f);

            stepper = BuildStepper(mainCard.transform);

            RectTransform screenContainer = CreateRectTransform("ScreenContainer", mainCard.transform);
            Stretch(screenContainer, 120f, 90f, 120f, 150f);

            ratingButtons.Clear();
            emotionButtons.Clear();

            screenInstructions = BuildInstructionsScreen(screenContainer).gameObject;
            screenSelfAssessment = BuildSelfAssessmentScreen(screenContainer).gameObject;
            screenEmotion = BuildEmotionScreen(screenContainer).gameObject;
            screenFinal = BuildFinalScreen(screenContainer).gameObject;

            BuildLoadingOverlay(canvas.transform);
        }

        private bool IsSceneUiReady()
        {
            return screenInstructions != null
                && screenSelfAssessment != null
                && screenEmotion != null
                && screenFinal != null
                && stepper != null
                && FindCanvasByName() != null
                && GameObject.Find("MainCard") != null;
        }

        private void ClearGeneratedUi()
        {
            GameObject[] sceneObjects = Resources.FindObjectsOfTypeAll<GameObject>();

            for (int index = 0; index < GeneratedObjectNames.Length; index++)
            {
                string generatedName = GeneratedObjectNames[index];

                for (int objectIndex = 0; objectIndex < sceneObjects.Length; objectIndex++)
                {
                    GameObject sceneObject = sceneObjects[objectIndex];
                    if (sceneObject == null || sceneObject.scene != gameObject.scene || sceneObject.name != generatedName)
                    {
                        continue;
                    }

                    DestroySmart(sceneObject);
                }
            }

            screenInstructions = null;
            screenSelfAssessment = null;
            screenEmotion = null;
            screenFinal = null;
            stepper = null;
            selfAssessmentProgress = null;
            emotionProgress = null;
            continueButton = null;
            confirmEmotionButton = null;
            ratingButtons.Clear();
            emotionButtons.Clear();
        }

        private void RebindExistingUi()
        {
            EnsureEventSystem();

            screenInstructions = ResolveSceneObject(screenInstructions, "Screen_Instructions");
            screenSelfAssessment = ResolveSceneObject(screenSelfAssessment, "Screen_SelfAssessment");
            screenEmotion = ResolveSceneObject(screenEmotion, "Screen_Emotion");
            screenFinal = ResolveSceneObject(screenFinal, "Screen_Final");
            ResetProgressPlaceholders();

            if (stepper == null)
            {
                GameObject stepperObject = FindSceneObject("Stepper");
                stepper = stepperObject != null ? stepperObject.GetComponent<StepperUI>() : null;
            }

            BriefingPanel briefingPanel = screenInstructions != null
                ? screenInstructions.GetComponent<BriefingPanel>()
                : null;
            UnityAction startAction = null;
            if (briefingPanel != null)
            {
                startAction = briefingPanel.MarkReady;
            }
            BindButton(FindButton(screenInstructions, "Button_Start"), startAction);

            QuestionnairePanelUI questionnairePanelUi = screenSelfAssessment != null
                ? screenSelfAssessment.GetComponent<QuestionnairePanelUI>()
                : null;
            SetButtonVisible(FindButton(screenSelfAssessment, "Button_Previous"), false);
            continueButton = FindButton(screenSelfAssessment, "Button_Continue") ?? continueButton;
            UnityAction continueAction = ContinueFromSelfAssessment;
            if (questionnairePanelUi != null)
            {
                continueAction = questionnairePanelUi.Submit;
            }
            BindButton(continueButton, continueAction);

            EmotionResponsePanel emotionResponsePanel = screenEmotion != null
                ? screenEmotion.GetComponent<EmotionResponsePanel>()
                : null;
            SetButtonVisible(FindButton(screenEmotion, "Button_Previous"), false);
            confirmEmotionButton = FindButton(screenEmotion, "Button_ConfirmEmotion") ?? confirmEmotionButton;
            UnityAction confirmEmotionAction = ConfirmEmotion;
            if (emotionResponsePanel != null)
            {
                confirmEmotionAction = emotionResponsePanel.Show;
            }
            BindButton(confirmEmotionButton, confirmEmotionAction);

            FinalPanel finalPanel = screenFinal != null ? screenFinal.GetComponent<FinalPanel>() : null;
            UnityAction finishAction = FinishExperiment;
            if (finalPanel != null)
            {
                finishAction = finalPanel.RequestNewSession;
            }
            BindButton(FindButton(screenFinal, "Button_Finish"), finishAction);

            ratingButtons.Clear();
            BindOptionButtons(screenSelfAssessment, "Rating_", false, ratingButtons, HandleRatingClicked);

            emotionButtons.Clear();
            BindOptionButtons(screenEmotion, "Emotion_", true, emotionButtons, HandleEmotionClicked);
        }

        private void BindOptionButtons(
            GameObject root,
            string namePrefix,
            bool selectedUsesDarkFill,
            List<SelectableOptionButton> target,
            Action<SelectableOptionButton> onClick)
        {
            if (root == null)
            {
                return;
            }

            SelectableOptionButton[] options = root.GetComponentsInChildren<SelectableOptionButton>(true);
            for (int index = 0; index < options.Length; index++)
            {
                SelectableOptionButton option = options[index];
                if (option == null || !option.gameObject.name.StartsWith(namePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                TMP_Text label = option.GetComponentInChildren<TMP_Text>(true);
                var optionValue = !string.IsNullOrWhiteSpace(option.Value)
                    ? option.Value
                    : ResolveOptionValueFromName(option.gameObject.name, namePrefix);
                if (string.Equals(namePrefix, "Emotion_", StringComparison.Ordinal))
                {
                    optionValue = ResolveCanonicalEmotionValue(optionValue);
                }

                if (label != null && string.IsNullOrWhiteSpace(label.text))
                {
                    label.text = optionValue;
                }

                option.SetPalette(White, Navy, Navy, Navy, Navy, Navy, White, White);
                option.Initialize(optionValue, option.NumericValue, selectedUsesDarkFill, label, onClick);
                target.Add(option);
            }
        }

        private static string ResolveOptionValueFromName(string objectName, string prefix)
        {
            if (string.IsNullOrWhiteSpace(objectName))
            {
                return string.Empty;
            }

            if (!string.IsNullOrEmpty(prefix) && objectName.StartsWith(prefix, StringComparison.Ordinal))
            {
                return objectName.Substring(prefix.Length);
            }

            return objectName;
        }

        private void BindButton(Button button, UnityAction action)
        {
            if (button == null || action == null)
            {
                return;
            }

            button.onClick.RemoveListener(action);
            button.onClick.AddListener(action);
        }

        private static void SetButtonVisible(Button button, bool visible)
        {
            if (button != null)
            {
                button.gameObject.SetActive(visible);
            }
        }

        private void ResetProgressPlaceholders()
        {
            selfAssessmentProgress = FindProgressBar(screenSelfAssessment, "ProgressBar") ?? selfAssessmentProgress;
            emotionProgress = FindProgressBar(screenEmotion, "ProgressBar") ?? emotionProgress;

            SetChildText(screenSelfAssessment, "ProgressLabel", AppLocalization.T("question.progress.default"));
            selfAssessmentProgress?.SetProgress(0f);

            SetChildText(screenEmotion, "ProgressLabel", AppLocalization.T("ui.progress.image"));
            emotionProgress?.SetProgress(0f);
        }

        private void ApplyLocalizedStaticTexts()
        {
            ApplyStepperLabels();

            SetChildText(screenInstructions, "Title", AppLocalization.T("ui.instructions.title"));
            SetChildText(screenInstructions, "Description", AppLocalization.T("ui.instructions.description"));
            SetChildText(screenInstructions, "CalloutTitle", AppLocalization.T("ui.instructions.callout_title"));
            SetChildText(screenInstructions, "CalloutBody", AppLocalization.T("ui.instructions.callout_body"));
            SetButtonText(FindButton(screenInstructions, "Button_Start"), AppLocalization.T("ui.button.start"));

            SetChildText(screenSelfAssessment, "ProgressLabel", AppLocalization.T("question.progress.default"));
            SetChildText(screenSelfAssessment, "Question", AppLocalization.T("ui.self.question"));
            SetChildText(screenSelfAssessment, "Subtitle", AppLocalization.T("ui.self.subtitle"));
            SetButtonText(FindButton(screenSelfAssessment, "Button_Previous"), AppLocalization.T("ui.button.previous"));
            SetButtonText(FindButton(screenSelfAssessment, "Button_Continue"), AppLocalization.T("ui.button.continue"));
            ApplyRatingLabels();

            SetChildText(screenEmotion, "ProgressLabel", AppLocalization.T("ui.progress.image"));
            SetChildText(screenEmotion, "Question", AppLocalization.T("ui.emotion.question"));
            SetChildText(screenEmotion, "Subtitle", AppLocalization.T("ui.emotion.subtitle"));
            SetChildText(screenEmotion, "PlaceholderText", AppLocalization.T("ui.face.pending"));
            SetButtonText(FindButton(screenEmotion, "Button_Previous"), AppLocalization.T("ui.button.previous"));
            SetButtonText(FindButton(screenEmotion, "Button_ConfirmEmotion"), AppLocalization.T("ui.button.confirm"));
            ApplyEmotionLabels();

            SetChildText(screenFinal, "Title", AppLocalization.T("ui.final.title"));
            SetChildText(screenFinal, "Subtitle", AppLocalization.T("ui.final.subtitle"));
            SetButtonText(FindButton(screenFinal, "Button_Finish"), AppLocalization.T("ui.button.finish"));

            var loading = FindSceneObject("LoadingMessage");
            var loadingText = loading != null ? loading.GetComponent<TMP_Text>() : null;
            if (loadingText != null)
            {
                loadingText.text = AppLocalization.T("loading.default");
            }
        }

        private void ApplyStepperLabels()
        {
            if (stepper == null)
            {
                return;
            }

            stepper.SetLabels(ResolveStepperLabels());
            stepper.SetStep(currentScreenIndex);
        }

        private static string[] ResolveStepperLabels()
        {
            return new[]
            {
                AppLocalization.T("ui.step.instructions"),
                AppLocalization.T("ui.step.self"),
                AppLocalization.T("ui.step.emotions"),
                AppLocalization.T("ui.step.final")
            };
        }

        private void ApplyRatingLabels()
        {
            for (var i = 0; i < ratingButtons.Count; i++)
            {
                var option = ratingButtons[i];
                if (option == null)
                {
                    continue;
                }

                var label = option.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    var ratingValue = i + 1;
                    label.text = $"<size=42>{ratingValue}</size>\n<size=18>{AppLocalization.T("ui.self." + ratingValue)}</size>";
                }
            }
        }

        private void ApplyEmotionLabels()
        {
            for (var i = 0; i < emotionButtons.Count; i++)
            {
                var option = emotionButtons[i];
                if (option == null)
                {
                    continue;
                }

                var label = option.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = ResolveEmotionLabel(option.Value, i);
                }
            }
        }

        private static string ResolveEmotionLabel(int index)
        {
            switch (index)
            {
                case 0: return AppLocalization.T("ui.emotion.joy");
                case 1: return AppLocalization.T("ui.emotion.sadness");
                case 2: return AppLocalization.T("ui.emotion.anger");
                case 3: return AppLocalization.T("ui.emotion.fear");
                case 4: return AppLocalization.T("ui.emotion.neutral");
                case 5: return AppLocalization.T("ui.emotion.disgust");
                case 6: return AppLocalization.T("ui.emotion.surprise");
                default: return string.Empty;
            }
        }

        private static string ResolveEmotionLabel(string value, int fallbackIndex)
        {
            switch (QuestionnaireStepBuilder.NormalizeLookup(value))
            {
                case "joy":
                case "alegria":
                    return AppLocalization.T("ui.emotion.joy");
                case "sadness":
                case "tristesa":
                    return AppLocalization.T("ui.emotion.sadness");
                case "anger":
                case "ira":
                case "enfadament":
                case "enfado":
                case "enuig":
                    return AppLocalization.T("ui.emotion.anger");
                case "fear":
                case "por":
                case "miedo":
                    return AppLocalization.T("ui.emotion.fear");
                case "neutral":
                case "neutre":
                case "neutro":
                    return AppLocalization.T("ui.emotion.neutral");
                case "disgust":
                case "fastig":
                case "asco":
                    return AppLocalization.T("ui.emotion.disgust");
                case "surprise":
                case "sorpresa":
                    return AppLocalization.T("ui.emotion.surprise");
                default:
                    return ResolveEmotionLabel(fallbackIndex);
            }
        }

        private static string ResolveCanonicalEmotionValue(string value)
        {
            switch (QuestionnaireStepBuilder.NormalizeLookup(value))
            {
                case "joy":
                case "alegria":
                    return "joy";
                case "sadness":
                case "tristesa":
                    return "sadness";
                case "anger":
                case "ira":
                case "enfadament":
                case "enfado":
                case "enuig":
                    return "anger";
                case "fear":
                case "por":
                case "miedo":
                    return "fear";
                case "neutral":
                case "neutre":
                case "neutro":
                    return "neutral";
                case "disgust":
                case "fastig":
                case "asco":
                    return "disgust";
                case "surprise":
                case "sorpresa":
                    return "surprise";
                default:
                    return value ?? string.Empty;
            }
        }

        private static void SetButtonText(Button button, string value)
        {
            if (button == null)
            {
                return;
            }

            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.text = value ?? string.Empty;
            }
        }

        private Button FindButton(GameObject root, string name)
        {
            GameObject buttonObject = FindChildObject(root, name);
            if (buttonObject == null)
            {
                buttonObject = FindSceneObject(name);
            }

            return buttonObject != null ? buttonObject.GetComponent<Button>() : null;
        }

        private static ProgressBarUI FindProgressBar(GameObject root, string name)
        {
            GameObject progressObject = FindChildObject(root, name);
            return progressObject != null ? progressObject.GetComponent<ProgressBarUI>() : null;
        }

        private static void SetChildText(GameObject root, string name, string value)
        {
            GameObject textObject = FindChildObject(root, name);
            TMP_Text text = textObject != null ? textObject.GetComponent<TMP_Text>() : null;
            if (text != null)
            {
                text.text = value;
            }
        }

        private GameObject ResolveSceneObject(GameObject current, string name)
        {
            return current != null ? current : FindSceneObject(name);
        }

        private GameObject FindSceneObject(string name)
        {
            GameObject[] sceneObjects = Resources.FindObjectsOfTypeAll<GameObject>();
            for (int index = 0; index < sceneObjects.Length; index++)
            {
                GameObject sceneObject = sceneObjects[index];
                if (sceneObject != null && sceneObject.scene == gameObject.scene && sceneObject.name == name)
                {
                    return sceneObject;
                }
            }

            return null;
        }

        private static GameObject FindChildObject(GameObject root, string name)
        {
            if (root == null)
            {
                return null;
            }

            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int index = 0; index < children.Length; index++)
            {
                if (children[index] != null && children[index].gameObject.name == name)
                {
                    return children[index].gameObject;
                }
            }

            return null;
        }

        private void HideLoadingOverlay()
        {
            GameObject loadingObject = FindSceneObject("LoadingPanel");
            LoadingPanel loadingPanel = loadingObject != null ? loadingObject.GetComponent<LoadingPanel>() : null;
            loadingPanel?.Hide();
        }

        private void ApplyReadableTextStyles()
        {
            Canvas canvas = FindCanvasByName();
            Transform searchRoot = canvas != null ? canvas.transform : transform;
            TMP_Text[] labels = searchRoot.GetComponentsInChildren<TMP_Text>(true);

            for (int index = 0; index < labels.Length; index++)
            {
                TMP_Text label = labels[index];
                if (label == null)
                {
                    continue;
                }

                ApplyReadableLabelStyle(label);

                if (ShouldUseDarkText(label))
                {
                    label.color = MainText;
                }
            }
        }

        private static void ApplyReadableLabelStyle(TMP_Text label)
        {
            label.fontStyle |= FontStyles.Bold;
            label.enableWordWrapping = true;
            label.margin = ResolveReadableMargin(label);

            var minimumFontSize = ResolveMinimumFontSize(label);
            var targetFontSize = ResolveTargetFontSize(label);
            label.fontSize = Mathf.Clamp(label.fontSize, minimumFontSize, targetFontSize);

            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Min(label.fontSize, ResolveMinimumAutoFontSize(label));
            label.fontSizeMax = Mathf.Max(label.fontSize, targetFontSize);

            if (!string.IsNullOrEmpty(label.text))
            {
                label.text = label.text
                    .Replace("<size=62>", "<size=42>")
                    .Replace("<size=48>", "<size=42>")
                    .Replace("<size=24>", "<size=18>")
                    .Replace("<size=16>", "<size=18>");
            }
        }

        private static float ResolveMinimumFontSize(TMP_Text label)
        {
            if (label == null)
            {
                return MinimumBodyFontSize;
            }

            if (IsInsideButton(label))
            {
                return MinimumButtonFontSize;
            }

            var name = label.gameObject.name.ToLowerInvariant();
            if (name.Contains("progress") || name.Contains("step"))
            {
                return MinimumProgressFontSize;
            }

            if (IsQuestionLabel(label))
            {
                return MinimumQuestionFontSize;
            }

            if (IsMainTitleLabel(label))
            {
                return 44f;
            }

            return MinimumBodyFontSize;
        }

        private static float ResolveTargetFontSize(TMP_Text label)
        {
            if (label == null)
            {
                return 24f;
            }

            if (IsInsideButton(label))
            {
                return 24f;
            }

            var name = label.gameObject.name.ToLowerInvariant();
            if (name.Contains("progress") || name.Contains("step"))
            {
                return 18f;
            }

            if (IsQuestionLabel(label))
            {
                return 44f;
            }

            if (IsMainTitleLabel(label))
            {
                return 48f;
            }

            return 24f;
        }

        private static Vector4 ResolveReadableMargin(TMP_Text label)
        {
            return IsInsideButton(label)
                ? new Vector4(20f, 10f, 20f, 10f)
                : new Vector4(10f, 6f, 10f, 6f);
        }

        private static float ResolveMinimumAutoFontSize(TMP_Text label)
        {
            if (label == null)
            {
                return 24f;
            }

            if (IsInsideButton(label))
            {
                return 18f;
            }

            var name = label.gameObject.name.ToLowerInvariant();
            if (name.Contains("progress") || name.Contains("step"))
            {
                return 14f;
            }

            if (IsQuestionLabel(label))
            {
                return 30f;
            }

            if (IsMainTitleLabel(label))
            {
                return 34f;
            }

            return 18f;
        }

        private static bool IsInsideButton(TMP_Text label)
        {
            return label != null && label.GetComponentInParent<Button>(true) != null;
        }

        private static bool IsQuestionLabel(TMP_Text label)
        {
            if (label == null)
            {
                return false;
            }

            var name = label.gameObject.name.ToLowerInvariant();
            return name == "question" || name == "questiontitle" || name == "dynamicquestion";
        }

        private static bool IsMainTitleLabel(TMP_Text label)
        {
            if (label == null)
            {
                return false;
            }

            return string.Equals(label.gameObject.name, "Title", StringComparison.Ordinal);
        }

        private void ApplyReadableButtonSizing()
        {
            Canvas canvas = FindCanvasByName();
            Transform searchRoot = canvas != null ? canvas.transform : transform;
            Button[] buttons = searchRoot.GetComponentsInChildren<Button>(true);

            for (int index = 0; index < buttons.Length; index++)
            {
                Button button = buttons[index];
                if (button == null)
                {
                    continue;
                }

                RectTransform rectTransform = button.GetComponent<RectTransform>();
                if (rectTransform == null)
                {
                    continue;
                }

                var name = button.gameObject.name.ToLowerInvariant();
                var size = rectTransform.sizeDelta;

                if (name.StartsWith("rating_", StringComparison.Ordinal))
                {
                    size.x = Mathf.Max(size.x, 160f);
                    size.y = Mathf.Max(size.y, 132f);
                }
                else if (name.StartsWith("emotion_", StringComparison.Ordinal))
                {
                    size.x = Mathf.Max(size.x, 180f);
                    size.y = Mathf.Max(size.y, 88f);
                }
                else
                {
                    size.x = Mathf.Max(size.x, 190f);
                    size.y = Mathf.Max(size.y, 68f);
                }

                rectTransform.sizeDelta = size;

                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    Stretch(label.rectTransform, 20f, 10f, 20f, 10f);
                }
            }
        }

        private void ApplyReadableLayout()
        {
            RectTransform mainCard = FindSceneRect("MainCard");
            if (mainCard != null)
            {
                SetAnchored(mainCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1660f, 860f), Vector2.zero);
            }

            RectTransform stepperRoot = FindSceneRect("Stepper");
            if (stepperRoot != null)
            {
                SetAnchored(stepperRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 88f), new Vector2(0f, -38f));
            }

            RectTransform screenContainer = FindSceneRect("ScreenContainer");
            if (screenContainer != null)
            {
                Stretch(screenContainer, 120f, 100f, 120f, 140f);
            }

            ApplyInstructionsLayout();
            ApplySelfAssessmentLayout();
            ApplyEmotionLayout();
            ApplyFinalLayout();
        }

        private void ApplyInstructionsLayout()
        {
            if (screenInstructions == null)
            {
                return;
            }

            SetChildAnchored(screenInstructions, "Title", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(840f, 72f), new Vector2(0f, -28f));
            SetChildAnchored(screenInstructions, "Description", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(900f, 118f), new Vector2(0f, -118f));
            SetChildAnchored(screenInstructions, "ImportantCallout", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(800f, 190f), new Vector2(0f, -270f));
            SetChildAnchored(screenInstructions, "InfoIcon", new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(34f, 34f), new Vector2(48f, -42f));
            SetChildAnchored(screenInstructions, "CalloutTitle", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(650f, 34f), new Vector2(90f, -28f));
            SetChildAnchored(screenInstructions, "CalloutBody", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(650f, 120f), new Vector2(90f, -66f));
            SetChildAnchored(screenInstructions, "Button_Start", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(270f, 64f), new Vector2(0f, 16f));
        }

        private void ApplySelfAssessmentLayout()
        {
            if (screenSelfAssessment == null)
            {
                return;
            }

            SetChildAnchored(screenSelfAssessment, "ProgressLabel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, 24f), new Vector2(0f, -6f));
            SetChildAnchored(screenSelfAssessment, "ProgressBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(520f, 8f), new Vector2(0f, -42f));
            SetChildAnchored(screenSelfAssessment, "Question", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1120f, 116f), new Vector2(0f, -78f));
            SetChildActive(screenSelfAssessment, "Subtitle", false);
            SetChildAnchored(screenSelfAssessment, "RatingOptions", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1080f, 170f), new Vector2(0f, -230f));
            SetChildAnchored(screenSelfAssessment, "Button_Previous", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, 64f), new Vector2(0f, 18f));
            SetChildActive(screenSelfAssessment, "Button_Previous", false);
            SetChildAnchored(screenSelfAssessment, "Button_Continue", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(260f, 64f), new Vector2(0f, 18f));
        }

        private void ApplyEmotionLayout()
        {
            if (screenEmotion == null)
            {
                return;
            }

            SetChildAnchored(screenEmotion, "ProgressLabel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, 24f), new Vector2(0f, -6f));
            SetChildAnchored(screenEmotion, "ProgressBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(520f, 8f), new Vector2(0f, -42f));
            SetChildAnchored(screenEmotion, "Question", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(980f, 72f), new Vector2(300f, -80f));
            SetChildAnchored(screenEmotion, "Subtitle", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(960f, 62f), new Vector2(300f, -146f));
            SetChildAnchored(screenEmotion, "FacePlaceholder", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, 240f), new Vector2(0f, -190f));
            SetChildAnchored(screenEmotion, "EmotionOptions", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(820f, 170f), new Vector2(300f, -235f));
            SetChildAnchored(screenEmotion, "Button_Previous", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, 64f), new Vector2(0f, 18f));
            SetChildActive(screenEmotion, "Button_Previous", false);
            SetChildAnchored(screenEmotion, "Button_ConfirmEmotion", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(300f, 64f), new Vector2(0f, 18f));
        }

        private void ApplyFinalLayout()
        {
            if (screenFinal == null)
            {
                return;
            }

            SetChildAnchored(screenFinal, "SuccessIcon", new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(86f, 86f), new Vector2(0f, -118f));
            SetChildAnchored(screenFinal, "Title", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 110f), new Vector2(0f, -205f));
            SetChildAnchored(screenFinal, "Subtitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 80f), new Vector2(0f, -330f));
            SetChildAnchored(screenFinal, "Button_Finish", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(280f, 64f), new Vector2(0f, -430f));
        }

        private void ApplyUiMotion()
        {
            AddPanelAnimator(screenInstructions);
            AddPanelAnimator(screenSelfAssessment);
            AddPanelAnimator(screenEmotion);
            AddPanelAnimator(screenFinal);

            Canvas canvas = FindCanvasByName();
            Transform searchRoot = canvas != null ? canvas.transform : transform;
            Button[] buttons = searchRoot.GetComponentsInChildren<Button>(true);
            for (int index = 0; index < buttons.Length; index++)
            {
                AddButtonAnimator(buttons[index]);
            }
        }

        private static void AddPanelAnimator(GameObject target)
        {
            if (target != null && target.GetComponent<LeanUIPanelAnimator>() == null)
            {
                target.AddComponent<LeanUIPanelAnimator>();
            }
        }

        private static void AddButtonAnimator(Button button)
        {
            if (button != null && button.GetComponent<LeanUIButtonAnimator>() == null)
            {
                button.gameObject.AddComponent<LeanUIButtonAnimator>();
            }
        }

        private RectTransform FindSceneRect(string name)
        {
            GameObject target = FindSceneObject(name);
            return target != null ? target.GetComponent<RectTransform>() : null;
        }

        private static void SetChildActive(GameObject root, string name, bool active)
        {
            GameObject child = FindChildObject(root, name);
            if (child != null)
            {
                child.SetActive(active);
            }
        }

        private static void SetChildAnchored(GameObject root, string name, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            GameObject child = FindChildObject(root, name);
            RectTransform rectTransform = child != null ? child.GetComponent<RectTransform>() : null;
            if (rectTransform != null)
            {
                SetAnchored(rectTransform, anchor, pivot, size, position);
            }
        }

        private static bool ShouldUseDarkText(TMP_Text label)
        {
            if (label == null || label.color.a <= 0.01f)
            {
                return false;
            }

            if (GetLuminance(label.color) > 0.35f)
            {
                return !HasDarkGraphicParent(label);
            }

            return false;
        }

        private static bool HasDarkGraphicParent(TMP_Text label)
        {
            Graphic[] graphics = label.GetComponentsInParent<Graphic>(true);
            for (int index = 0; index < graphics.Length; index++)
            {
                Graphic graphic = graphics[index];
                if (graphic == null || graphic.gameObject == label.gameObject || graphic.color.a <= 0.1f)
                {
                    continue;
                }

                return GetLuminance(graphic.color) < 0.35f;
            }

            return false;
        }

        private static float GetLuminance(Color color)
        {
            return (0.2126f * color.r) + (0.7152f * color.g) + (0.0722f * color.b);
        }

        private StepperUI BuildStepper(Transform parent)
        {
            RectTransform stepperRoot = CreateRectTransform("Stepper", parent);
            SetAnchored(stepperRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 95f), new Vector2(0f, -44f));

            StepperUI stepperUi = stepperRoot.gameObject.AddComponent<StepperUI>();

            string[] stepLabels = ResolveStepperLabels();
            float[] xPositions = { -330f, -110f, 110f, 330f };
            Image[] circles = new Image[4];
            Outline[] outlines = new Outline[4];
            TMP_Text[] circleTexts = new TMP_Text[4];
            TMP_Text[] labels = new TMP_Text[4];
            Image[] lines = new Image[3];

            for (int index = 0; index < lines.Length; index++)
            {
                Image line = CreateImage($"Line_{index + 1}", stepperRoot, Border, null, false);
                float centerX = (xPositions[index] + xPositions[index + 1]) * 0.5f;
                SetAnchored(line.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(140f, 2f), new Vector2(centerX, -27f));
                lines[index] = line;
            }

            for (int index = 0; index < stepLabels.Length; index++)
            {
                Image circle = CreateImage($"Step_{index + 1}_Circle", stepperRoot, White, roundedSprite, false);
                SetAnchored(circle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(42f, 42f), new Vector2(xPositions[index], -27f));
                Outline outline = circle.gameObject.AddComponent<Outline>();
                outline.effectColor = Border;
                outline.effectDistance = new Vector2(1f, -1f);

                TMP_Text circleLabel = CreateText("Value", circle.transform, (index + 1).ToString(), 18f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
                Stretch(circleLabel.rectTransform);

                TMP_Text stepLabel = CreateText($"Step_{index + 1}_Label", stepperRoot, stepLabels[index], 14f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal);
                SetAnchored(stepLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(175f, 28f), new Vector2(xPositions[index], -74f));

                circles[index] = circle;
                outlines[index] = outline;
                circleTexts[index] = circleLabel;
                labels[index] = stepLabel;
            }

            stepperUi.Configure(circles, outlines, circleTexts, labels, lines);
            return stepperUi;
        }

        private RectTransform BuildInstructionsScreen(Transform parent)
        {
            RectTransform screen = CreateScreen("Screen_Instructions", parent);
            BindStep(screen, 0);
            BriefingPanel briefingPanel = screen.gameObject.AddComponent<BriefingPanel>();

            TMP_Text title = CreateText("Title", screen, AppLocalization.T("ui.instructions.title"), 48f, Navy, titleFont, TextAlignmentOptions.Left, FontStyles.Normal);
            SetAnchored(title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(840f, 72f), new Vector2(0f, -28f));

            TMP_Text description = CreateText(
                "Description",
                screen,
                AppLocalization.T("ui.instructions.description"),
                24f,
                MainText,
                bodyFont,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            SetAnchored(description.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(900f, 118f), new Vector2(0f, -118f));

            Image callout = CreateImage("ImportantCallout", screen, CalloutBackground, roundedSprite, false);
            SetAnchored(callout.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(800f, 190f), new Vector2(0f, -270f));
            Outline calloutOutline = callout.gameObject.AddComponent<Outline>();
            calloutOutline.effectColor = Border;
            calloutOutline.effectDistance = new Vector2(1f, -1f);

            Image infoCircle = CreateImage("InfoIcon", callout.transform, Navy, roundedSprite, false);
            SetAnchored(infoCircle.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(34f, 34f), new Vector2(48f, -42f));
            TMP_Text infoText = CreateText("InfoText", infoCircle.transform, "i", 20f, White, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(infoText.rectTransform);

            TMP_Text calloutTitle = CreateText("CalloutTitle", callout.transform, AppLocalization.T("ui.instructions.callout_title"), 24f, MainText, bodyFont, TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchored(calloutTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(650f, 34f), new Vector2(90f, -28f));

            TMP_Text calloutBody = CreateText(
                "CalloutBody",
                callout.transform,
                AppLocalization.T("ui.instructions.callout_body"),
                20f,
                MainText,
                bodyFont,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            SetAnchored(calloutBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(650f, 120f), new Vector2(90f, -66f));

            CreateButton(
                "Button_Start",
                screen,
                AppLocalization.T("ui.button.start"),
                Navy,
                White,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(260f, 68f),
                new Vector2(0f, 12f),
                briefingPanel.MarkReady,
                true);

            return screen;
        }

        private RectTransform BuildSelfAssessmentScreen(Transform parent)
        {
            RectTransform screen = CreateScreen("Screen_SelfAssessment", parent);
            BindStep(screen, 1);
            screen.gameObject.AddComponent<QuestionnairePanel>();
            QuestionnairePanelUI questionnairePanelUi = screen.gameObject.AddComponent<QuestionnairePanelUI>();

            TMP_Text progressLabel = CreateText("ProgressLabel", screen, AppLocalization.T("question.progress.default"), 20f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(progressLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, 24f), new Vector2(0f, -6f));

            selfAssessmentProgress = CreateProgressBar("ProgressBar", screen, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(520f, 8f), new Vector2(0f, -42f), 0f);

            TMP_Text question = CreateText("Question", screen, AppLocalization.T("ui.self.question"), 42f, Navy, titleFont, TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchored(question.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1120f, 116f), new Vector2(0f, -78f));

            TMP_Text subtitle = CreateText("Subtitle", screen, AppLocalization.T("ui.self.subtitle"), 28f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1040f, 48f), new Vector2(0f, -168f));
            subtitle.gameObject.SetActive(false);

            string[] labels =
            {
                AppLocalization.T("ui.self.1"),
                AppLocalization.T("ui.self.2"),
                AppLocalization.T("ui.self.3"),
                AppLocalization.T("ui.self.4"),
                AppLocalization.T("ui.self.5")
            };
            float[] xPositions = { -360f, -180f, 0f, 180f, 360f };

            RectTransform ratingOptions = CreateRectTransform("RatingOptions", screen);
            SetAnchored(ratingOptions, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1080f, 170f), new Vector2(0f, -230f));

            for (int index = 0; index < labels.Length; index++)
            {
                int ratingValue = index + 1;
                string text = $"<size=42>{ratingValue}</size>\n<size=18>{labels[index]}</size>";
                SelectableOptionButton option = CreateOptionButton(
                    $"Rating_{ratingValue}",
                    ratingOptions,
                    text,
                    ratingValue.ToString(),
                    ratingValue,
                    false,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(160f, 132f),
                    new Vector2(xPositions[index], 0f),
                    HandleRatingClicked);
                ratingButtons.Add(option);
            }

            ratingOptions.gameObject.AddComponent<TimedButtonResponseGroup>();

            Button previousButton = CreateButton(
                "Button_Previous",
                screen,
                AppLocalization.T("ui.button.previous"),
                White,
                Navy,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(190f, 68f),
                new Vector2(0f, 12f),
                Previous,
                false);
            previousButton.gameObject.SetActive(false);

            continueButton = CreateButton(
                "Button_Continue",
                screen,
                AppLocalization.T("ui.button.continue"),
                Navy,
                White,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(260f, 68f),
                new Vector2(0f, 12f),
                questionnairePanelUi.Submit,
                true);
            continueButton.interactable = false;

            return screen;
        }

        private RectTransform BuildEmotionScreen(Transform parent)
        {
            RectTransform screen = CreateScreen("Screen_Emotion", parent);
            BindStep(screen, 2);
            EmotionResponsePanel emotionResponsePanel = screen.gameObject.AddComponent<EmotionResponsePanel>();

            TMP_Text progressLabel = CreateText("ProgressLabel", screen, AppLocalization.T("ui.progress.image"), 20f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchored(progressLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(260f, 24f), new Vector2(0f, -6f));

            emotionProgress = CreateProgressBar("ProgressBar", screen, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(520f, 8f), new Vector2(0f, -42f), 0f);

            TMP_Text question = CreateText("Question", screen, AppLocalization.T("ui.emotion.question"), 40f, Navy, titleFont, TextAlignmentOptions.Left, FontStyles.Normal);
            SetAnchored(question.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(980f, 72f), new Vector2(300f, -80f));

            TMP_Text subtitle = CreateText("Subtitle", screen, AppLocalization.T("ui.emotion.subtitle"), 22f, SecondaryText, bodyFont, TextAlignmentOptions.Left, FontStyles.Normal);
            SetAnchored(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(960f, 62f), new Vector2(300f, -146f));

            Sprite faceSprite = facePlaceholderSprite != null ? facePlaceholderSprite : roundedSprite;
            Color faceColor = facePlaceholderSprite != null ? White : Hex("#D9DEE7");
            Image facePlaceholder = CreateImage("FacePlaceholder", screen, faceColor, faceSprite, false);
            facePlaceholder.type = facePlaceholderSprite != null ? Image.Type.Simple : facePlaceholder.type;
            facePlaceholder.preserveAspect = facePlaceholderSprite != null;
            SetAnchored(facePlaceholder.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, 240f), new Vector2(0f, -190f));

            if (facePlaceholderSprite == null)
            {
                TMP_Text faceText = CreateText("PlaceholderText", facePlaceholder.transform, AppLocalization.T("ui.face.pending"), 18f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
                Stretch(faceText.rectTransform, 14f, 14f, 14f, 14f);
            }

            RectTransform emotionOptions = CreateRectTransform("EmotionOptions", screen);
            SetAnchored(emotionOptions, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(820f, 170f), new Vector2(300f, -235f));

            string[] emotions = { "joy", "sadness", "anger", "fear", "neutral", "disgust", "surprise" };
            for (int index = 0; index < emotions.Length; index++)
            {
                int row = index < 4 ? 0 : 1;
                int column = index < 4 ? index : index - 4;
                int rowCount = row == 0 ? 4 : 3;
                float x = 410f + (column - (rowCount - 1) * 0.5f) * 190f;
                float y = -row * 96f;

                SelectableOptionButton option = CreateOptionButton(
                    $"Emotion_{emotions[index]}",
                    emotionOptions,
                    ResolveEmotionLabel(index),
                    emotions[index],
                    0,
                    true,
                    new Vector2(0f, 1f),
                    new Vector2(0.5f, 1f),
                    new Vector2(180f, 88f),
                    new Vector2(x, y),
                    HandleEmotionClicked);
                emotionButtons.Add(option);
            }

            emotionOptions.gameObject.AddComponent<TimedButtonResponseGroup>();

            Button previousButton = CreateButton(
                "Button_Previous",
                screen,
                AppLocalization.T("ui.button.previous"),
                White,
                Navy,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(190f, 68f),
                new Vector2(0f, 12f),
                Previous,
                false);
            previousButton.gameObject.SetActive(false);

            confirmEmotionButton = CreateButton(
                "Button_ConfirmEmotion",
                screen,
                AppLocalization.T("ui.button.confirm"),
                Navy,
                White,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(300f, 68f),
                new Vector2(0f, 12f),
                emotionResponsePanel.Show,
                true);
            confirmEmotionButton.interactable = false;

            return screen;
        }

        private RectTransform BuildFinalScreen(Transform parent)
        {
            RectTransform screen = CreateScreen("Screen_Final", parent);
            BindStep(screen, 3);
            FinalPanel finalPanel = screen.gameObject.AddComponent<FinalPanel>();

            Image iconCircle = CreateImage("SuccessIcon", screen, SelectedLight, roundedSprite, false);
            SetAnchored(iconCircle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(96f, 96f), new Vector2(0f, -122f));
            TMP_Text check = CreateText("Check", iconCircle.transform, "\u2713", 44f, Navy, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(check.rectTransform);

            TMP_Text title = CreateText("Title", screen, AppLocalization.T("ui.final.title"), 68f, Navy, titleFont, TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchored(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(720f, 150f), new Vector2(0f, -205f));

            TMP_Text subtitle = CreateText("Subtitle", screen, AppLocalization.T("ui.final.subtitle"), 28f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(720f, 36f), new Vector2(0f, -370f));

            CreateButton(
                "Button_Finish",
                screen,
                AppLocalization.T("ui.button.finish"),
                Navy,
                White,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(280f, 68f),
                new Vector2(0f, -450f),
                finalPanel.RequestNewSession,
                true);

            return screen;
        }

        private void BuildLoadingOverlay(Transform parent)
        {
            Image overlay = CreateImage("LoadingPanel", parent, new Color(0.95686275f, 0.9647059f, 0.98039216f, 0.92f), null, true);
            Stretch(overlay.rectTransform);

            overlay.gameObject.AddComponent<LoadingPanel>();
            Image badge = CreateImage("LoadingBadge", overlay.transform, White, roundedSprite, false);
            SetAnchored(badge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, 120f), Vector2.zero);

            TMP_Text message = CreateText("LoadingMessage", badge.transform, AppLocalization.T("loading.default"), 34f, Navy, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(message.rectTransform, 24f, 0f, 24f, 0f);

            overlay.gameObject.SetActive(false);
        }

        private void BindStep(RectTransform screen, int stepIndex)
        {
            UIScreenStepBinder binder = screen.gameObject.AddComponent<UIScreenStepBinder>();
            binder.Configure(this, stepIndex);
        }

        private void HandleRatingClicked(SelectableOptionButton option)
        {
            SelectRating(option.NumericValue);
        }

        private void HandleEmotionClicked(SelectableOptionButton option)
        {
            SelectEmotion(option.Value);
        }

        private void ShowScreen(int index)
        {
            currentScreenIndex = Mathf.Clamp(index, 0, 3);

            GameObject[] screens =
            {
                screenInstructions,
                screenSelfAssessment,
                screenEmotion,
                screenFinal
            };

            for (int screenIndex = 0; screenIndex < screens.Length; screenIndex++)
            {
                if (screens[screenIndex] != null)
                {
                    screens[screenIndex].SetActive(screenIndex == currentScreenIndex);
                }
            }

            if (stepper != null)
            {
                stepper.SetStep(currentScreenIndex);
            }

            if (continueButton != null)
            {
                continueButton.interactable = selectedRating > 0;
            }

            if (confirmEmotionButton != null)
            {
                confirmEmotionButton.interactable = !string.IsNullOrWhiteSpace(selectedEmotion);
            }
        }

        private void ResetSelections()
        {
            selectedRating = 0;
            selectedEmotion = string.Empty;

            for (int index = 0; index < ratingButtons.Count; index++)
            {
                ratingButtons[index].SetSelected(false);
            }

            for (int index = 0; index < emotionButtons.Count; index++)
            {
                emotionButtons[index].SetSelected(false);
            }

            if (continueButton != null)
            {
                continueButton.interactable = false;
            }

            if (confirmEmotionButton != null)
            {
                confirmEmotionButton.interactable = false;
            }
        }

        private Canvas GetOrCreateCanvas()
        {
            Canvas canvas = FindCanvasByName();
            GameObject canvasObject = canvas != null ? canvas.gameObject : null;

            if (canvas == null)
            {
                canvasObject = new GameObject("UI", typeof(RectTransform));
                canvas = canvasObject.AddComponent<Canvas>();
            }

            canvasObject.SetActive(true);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = canvasObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (canvasObject.GetComponent<GraphicRaycaster>() == null)
            {
                canvasObject.AddComponent<GraphicRaycaster>();
            }

            return canvas;
        }

        private static Canvas FindCanvasByName()
        {
            GameObject canvasObject = GameObject.Find("UI");
            if (canvasObject == null)
            {
                canvasObject = GameObject.Find("Canvas");
            }

            if (canvasObject != null)
            {
                Canvas namedCanvas = canvasObject.GetComponent<Canvas>();
                if (namedCanvas != null)
                {
                    return namedCanvas;
                }
            }

#if UNITY_2023_1_OR_NEWER
            return FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
#else
            return FindObjectOfType<Canvas>(true);
#endif
        }

        private static void DestroySmart(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            EventSystem existingEventSystem = FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
#else
            EventSystem existingEventSystem = FindObjectOfType<EventSystem>(true);
#endif
            if (existingEventSystem != null)
            {
                return;
            }

            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();
        }

        private RectTransform CreateScreen(string name, Transform parent)
        {
            RectTransform screen = CreateRectTransform(name, parent);
            Stretch(screen);
            return screen;
        }

        private Button CreateButton(
            string name,
            Transform parent,
            string text,
            Color background,
            Color textColor,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 size,
            Vector2 position,
            UnityAction onClick,
            bool primary)
        {
            Image buttonImage = CreateImage(name, parent, background, roundedSprite, true);
            SetAnchored(buttonImage.rectTransform, anchor, pivot, size, position);

            Button button = buttonImage.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;

            ColorBlock colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = primary ? NavyDark : SelectedLight;
            colors.pressedColor = primary ? NavyDark : Border;
            colors.selectedColor = background;
            colors.disabledColor = new Color(background.r, background.g, background.b, primary ? 0.35f : 0.65f);
            button.colors = colors;

            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Outline outline = buttonImage.gameObject.AddComponent<Outline>();
            outline.effectColor = primary ? new Color(0f, 0f, 0f, 0f) : Border;
            outline.effectDistance = new Vector2(1f, -1f);

            if (primary)
            {
                Shadow shadow = buttonImage.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(7f / 255f, 26f / 255f, 54f / 255f, 0.22f);
                shadow.effectDistance = new Vector2(0f, -3f);
            }

            TMP_Text label = CreateText("Label", buttonImage.transform, text, 22f, textColor, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(label.rectTransform, 20f, 10f, 20f, 10f);
            AddButtonAnimator(button);

            return button;
        }

        private SelectableOptionButton CreateOptionButton(
            string name,
            Transform parent,
            string text,
            string value,
            int numericValue,
            bool selectedUsesDarkFill,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 size,
            Vector2 position,
            System.Action<SelectableOptionButton> onClick)
        {
            Image optionImage = CreateImage(name, parent, White, roundedSprite, true);
            SetAnchored(optionImage.rectTransform, anchor, pivot, size, position);

            Button button = optionImage.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = optionImage;

            Outline outline = optionImage.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text label = CreateText("Label", optionImage.transform, text, 22f, Navy, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold);
            label.richText = true;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18f;
            label.fontSizeMax = 26f;
            Stretch(label.rectTransform, 20f, 10f, 20f, 10f);

            SelectableOptionButton option = optionImage.gameObject.AddComponent<SelectableOptionButton>();
            option.SetPalette(White, Navy, Navy, Navy, Navy, Navy, White, White);
            option.Initialize(value, numericValue, selectedUsesDarkFill, label, onClick);
            AddButtonAnimator(button);
            return option;
        }

        private ProgressBarUI CreateProgressBar(
            string name,
            Transform parent,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 size,
            Vector2 position,
            float progress)
        {
            Image background = CreateImage(name, parent, ProgressBackground, roundedSprite, false);
            background.pixelsPerUnitMultiplier = ProgressSlicePixelsPerUnitMultiplier;
            SetAnchored(background.rectTransform, anchor, pivot, size, position);

            Image fill = CreateImage("Fill", background.transform, Navy, roundedSprite, false);
            fill.pixelsPerUnitMultiplier = ProgressSlicePixelsPerUnitMultiplier;
            Stretch(fill.rectTransform);

            ProgressBarUI progressBar = background.gameObject.AddComponent<ProgressBarUI>();
            progressBar.SetFill(fill);
            progressBar.SetProgress(progress);
            return progressBar;
        }

        private Image CreateImage(string name, Transform parent, Color color, Sprite sprite, bool raycastTarget)
        {
            RectTransform rectTransform = CreateRectTransform(name, parent);
            Image image = rectTransform.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;

            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        private TMP_Text CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TMP_FontAsset font,
            TextAlignmentOptions alignment,
            FontStyles fontStyle)
        {
            RectTransform rectTransform = CreateRectTransform(name, parent);
            TextMeshProUGUI label = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = fontStyle | FontStyles.Bold;
            label.enableWordWrapping = true;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.margin = new Vector4(8f, 4f, 8f, 4f);

            if (font != null)
            {
                label.font = font;
            }

            return label;
        }

        private static RectTransform CreateRectTransform(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rectTransform, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);
        }

        private static void SetAnchored(RectTransform rectTransform, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            rectTransform.anchorMin = anchor;
            rectTransform.anchorMax = anchor;
            rectTransform.pivot = pivot;
            rectTransform.sizeDelta = size;
            rectTransform.anchoredPosition = position;
        }

        private void ResolveVisualAssets()
        {
#if UNITY_EDITOR
            if (titleFont == null)
            {
                titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Instrument_Serif/InstrumentSerif-Regular SDF.asset");
                titleFont = titleFont != null
                    ? titleFont
                    : AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Instrument_Serif/InstrumentSerif-Regular SDF 1.asset");
            }

            if (bodyFont == null)
            {
                bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Source_Sans_3/SourceSans3-VariableFont_wght SDF.asset");
            }

            if (roundedSprite == null)
            {
                roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/VRTemplateAssets/Sprites/UI/Round Radius 10.png");
            }

            if (facePlaceholderSprite == null && AssetDatabase.IsValidFolder("Assets/UI/Images"))
            {
                string[] imageGuids = AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/UI/Images" });
                if (imageGuids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(imageGuids[0]);
                    facePlaceholderSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
            }
#endif
        }

        private static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out Color color) ? color : Color.white;
        }
    }
}
