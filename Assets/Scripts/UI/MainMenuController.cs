using System.Collections;
using TMPro;
using TfgVrEkman;
using TfgVrEkman.Api;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TfgVrEkman.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color32(244, 246, 250, 255);
        private static readonly Color CardColor = Color.white;
        private static readonly Color Navy = new Color32(16, 42, 86, 255);
        private static readonly Color NavyDark = new Color32(7, 26, 54, 255);
        private static readonly Color Green = new Color32(17, 99, 84, 255);
        private static readonly Color Disabled = new Color32(118, 128, 145, 255);
        private static readonly Color Border = new Color32(220, 227, 236, 255);
        private static readonly Color MainText = new Color32(14, 27, 51, 255);
        private static readonly Color SecondaryText = new Color32(38, 53, 77, 255);
        private static readonly Color LightFill = new Color32(242, 246, 252, 255);

        [Header("Services")]
        [SerializeField] private AppConfig config;
        [SerializeField] private ApiClient apiClient;
        [SerializeField] private ScenarioOrderService scenarioOrderService;

        [Header("Scene UI")]
        [SerializeField] private Canvas menuCanvas;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text participantLabel;
        [SerializeField] private TMP_InputField participantCodeInput;
        [SerializeField] private TMP_Text codeStatusLabel;
        [SerializeField] private Button validateCodeButton;
        [SerializeField] private Button[] languageButtons;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private Button[] sceneButtons;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button downloadButton;
        [SerializeField] private Button resetButton;

        [Header("Visual Assets")]
        [SerializeField] private TMP_FontAsset titleFont;
        [SerializeField] private TMP_FontAsset bodyFont;
        [SerializeField] private Sprite roundedSprite;

        private Coroutine _resolveCodeRoutine;
        private string _codeStatusMessage = string.Empty;
        private bool _isResolvingCode;

        private void Start()
        {
            ResolveApiServices();
            ExperimentSequenceProgress.StartSequence(false);
            EnsureEventSystem();
            EnsureUi();
            Refresh();
        }

        private void OnDestroy()
        {
            AppLocalization.LanguageChanged -= Refresh;
            UnbindUiEvents();
        }

        private void EnsureUi()
        {
            AppLocalization.LanguageChanged -= Refresh;
            AppLocalization.LanguageChanged += Refresh;

            ResolveVisualAssets();
            if (!TryBindSceneUi())
            {
                BuildRuntimeFallbackUi();
                TryBindSceneUi();
            }

            BindUiEvents();
        }

        private bool TryBindSceneUi()
        {
            if (menuCanvas == null)
            {
                menuCanvas = FindSceneComponent<Canvas>("MenuCanvas") ?? FindSceneComponent<Canvas>("UI");
            }

            titleLabel = Resolve(titleLabel, "Title");
            participantLabel = Resolve(participantLabel, "Participant");
            participantCodeInput = Resolve(participantCodeInput, "ParticipantCodeInput");
            codeStatusLabel = Resolve(codeStatusLabel, "ParticipantCodeStatus");
            validateCodeButton = Resolve(validateCodeButton, "ValidateParticipantCode");
            statusLabel = Resolve(statusLabel, "Status");
            continueButton = Resolve(continueButton, "Continue");
            downloadButton = Resolve(downloadButton, "Download");
            resetButton = Resolve(resetButton, "Reset");

            if (!HasButtonSet(languageButtons, 3))
            {
                languageButtons = new[]
                {
                    FindSceneComponent<Button>("Language_English"),
                    FindSceneComponent<Button>("Language_Spanish"),
                    FindSceneComponent<Button>("Language_Catalan")
                };
            }

            if (!HasButtonSet(sceneButtons, ExperimentSequenceProgress.SceneCount))
            {
                sceneButtons = new[]
                {
                    FindSceneComponent<Button>("Scene_UIScene"),
                    FindSceneComponent<Button>("Scene_MuseumScene"),
                    FindSceneComponent<Button>("Scene_DangerScene"),
                    FindSceneComponent<Button>("Scene_ForestScene")
                };
            }

            return titleLabel != null &&
                   participantLabel != null &&
                   participantCodeInput != null &&
                   codeStatusLabel != null &&
                   validateCodeButton != null &&
                   statusLabel != null &&
                   HasButtonSet(languageButtons, 3) &&
                   sceneButtons != null &&
                   HasButtonSet(sceneButtons, ExperimentSequenceProgress.SceneCount) &&
                   continueButton != null &&
                   downloadButton != null &&
                   resetButton != null;
        }

        private void BindUiEvents()
        {
            UnbindUiEvents();

            if (participantCodeInput != null)
            {
                participantCodeInput.onValueChanged.AddListener(HandleParticipantCodeChanged);
            }

            if (validateCodeButton != null)
            {
                validateCodeButton.onClick.AddListener(ValidateParticipantCode);
            }

            BindSceneButton(0, LoadSceneIndex0);
            BindSceneButton(1, LoadSceneIndex1);
            BindSceneButton(2, LoadSceneIndex2);
            BindSceneButton(3, LoadSceneIndex3);

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(LoadNextScene);
            }

            if (downloadButton != null)
            {
                downloadButton.onClick.AddListener(DownloadData);
            }

            if (resetButton != null)
            {
                resetButton.onClick.AddListener(ResetProgress);
            }

            if (languageButtons != null && languageButtons.Length >= 3)
            {
                languageButtons[0]?.onClick.AddListener(SetEnglish);
                languageButtons[1]?.onClick.AddListener(SetSpanish);
                languageButtons[2]?.onClick.AddListener(SetCatalan);
            }
        }

        private void UnbindUiEvents()
        {
            if (participantCodeInput != null)
            {
                participantCodeInput.onValueChanged.RemoveListener(HandleParticipantCodeChanged);
            }

            if (validateCodeButton != null)
            {
                validateCodeButton.onClick.RemoveListener(ValidateParticipantCode);
            }

            UnbindSceneButton(0, LoadSceneIndex0);
            UnbindSceneButton(1, LoadSceneIndex1);
            UnbindSceneButton(2, LoadSceneIndex2);
            UnbindSceneButton(3, LoadSceneIndex3);

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(LoadNextScene);
            }

            if (downloadButton != null)
            {
                downloadButton.onClick.RemoveListener(DownloadData);
            }

            if (resetButton != null)
            {
                resetButton.onClick.RemoveListener(ResetProgress);
            }

            if (languageButtons != null && languageButtons.Length >= 3)
            {
                languageButtons[0]?.onClick.RemoveListener(SetEnglish);
                languageButtons[1]?.onClick.RemoveListener(SetSpanish);
                languageButtons[2]?.onClick.RemoveListener(SetCatalan);
            }
        }

        private void Refresh()
        {
            if (!TryBindSceneUi())
            {
                return;
            }

            titleLabel.text = AppLocalization.T("menu.title");

            var participantCode = ExperimentSequenceProgress.PeekParticipantCode();
            var hasResolvedParticipant = ExperimentSequenceProgress.HasResolvedParticipant;
            participantLabel.text = string.IsNullOrEmpty(participantCode)
                ? AppLocalization.T("menu.participant.pending")
                : AppLocalization.F("menu.participant", participantCode);

            if (!participantCodeInput.isFocused &&
                !string.Equals(participantCodeInput.text, participantCode, System.StringComparison.Ordinal))
            {
                participantCodeInput.SetTextWithoutNotify(participantCode);
            }

            if (participantCodeInput.placeholder is TMP_Text placeholderText)
            {
                placeholderText.text = AppLocalization.T("menu.code.placeholder");
            }

            codeStatusLabel.text = _codeStatusMessage;

            var nextScene = ExperimentSequenceProgress.GetNextScene();
            if (ExperimentSequenceProgress.AllScenesCompleted)
            {
                statusLabel.text = string.IsNullOrEmpty(ExperimentSequenceProgress.LastExportPath)
                    ? AppLocalization.T("menu.completed.no_export")
                    : AppLocalization.F("menu.completed.export", ExperimentSequenceProgress.LastExportPath);
            }
            else
            {
                statusLabel.text = !hasResolvedParticipant
                    ? AppLocalization.T("menu.code.required")
                    : nextScene != null
                    ? AppLocalization.F("menu.next_scene", GetDisplayName(nextScene))
                    : AppLocalization.T("menu.select_scene");
            }

            var sceneCount = Mathf.Min(sceneButtons.Length, ExperimentSequenceProgress.SceneCount);
            for (var i = 0; i < sceneCount; i++)
            {
                var scene = ExperimentSequenceProgress.GetScene(i);
                var button = sceneButtons[i];
                if (button == null)
                {
                    continue;
                }

                if (scene == null)
                {
                    button.gameObject.SetActive(false);
                    continue;
                }

                button.gameObject.SetActive(true);
                var completed = ExperimentSequenceProgress.IsCompleted(scene.SceneName);
                var canLaunch = hasResolvedParticipant && ExperimentSequenceProgress.CanLaunch(scene.SceneName);

                if (completed)
                {
                    SetButtonText(button, AppLocalization.F("menu.scene.completed", i + 1, GetDisplayName(scene)), MainText);
                }
                else if (canLaunch)
                {
                    SetButtonText(button, AppLocalization.F("menu.scene.start", i + 1, GetDisplayName(scene)), Color.white);
                }
                else
                {
                    SetButtonText(button, AppLocalization.F("menu.scene.pending", i + 1, GetDisplayName(scene)), MainText);
                }

                button.interactable = canLaunch;
            }

            for (var i = sceneCount; i < sceneButtons.Length; i++)
            {
                if (sceneButtons[i] != null)
                {
                    sceneButtons[i].gameObject.SetActive(false);
                }
            }

            var canContinue = hasResolvedParticipant && !ExperimentSequenceProgress.AllScenesCompleted;
            SetButtonText(continueButton, AppLocalization.T("menu.continue"), canContinue ? Color.white : MainText);
            continueButton.interactable = canContinue;

            SetButtonText(validateCodeButton, _isResolvingCode ? AppLocalization.T("menu.code.validating") : AppLocalization.T("menu.code.validate"), Color.white);
            validateCodeButton.interactable = !_isResolvingCode;

            SetButtonText(downloadButton, AppLocalization.T("menu.download"), Color.white);
            SetButtonText(resetButton, AppLocalization.T("menu.reset"), Color.white);
            RefreshLanguageButtons();
        }

        private void HandleParticipantCodeChanged(string _)
        {
            if (!_isResolvingCode)
            {
                _codeStatusMessage = string.Empty;
            }
        }

        private void ValidateParticipantCode()
        {
            if (_isResolvingCode)
            {
                return;
            }

            var code = participantCodeInput != null ? participantCodeInput.text.Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(code))
            {
                _codeStatusMessage = AppLocalization.T("error.empty_participant_code");
                Refresh();
                return;
            }

            if (_resolveCodeRoutine != null)
            {
                StopCoroutine(_resolveCodeRoutine);
            }

            _resolveCodeRoutine = StartCoroutine(ResolveParticipantCode(code));
        }

        private IEnumerator ResolveParticipantCode(string code)
        {
            ResolveApiServices();

            if (scenarioOrderService == null)
            {
                _codeStatusMessage = AppLocalization.T("error.scenario_order_service_missing");
                Refresh();
                yield break;
            }

            _isResolvingCode = true;
            _codeStatusMessage = AppLocalization.T("menu.code.validating");
            Refresh();

            var success = false;
            var error = string.Empty;
            ScenarioOrderByCodeResponse response = null;
            yield return scenarioOrderService.FetchByCode(code, (ok, resolvedResponse, message) =>
            {
                success = ok;
                response = resolvedResponse;
                error = message;
            });

            _isResolvingCode = false;
            _resolveCodeRoutine = null;

            if (success && response != null)
            {
                var participantCode = string.IsNullOrWhiteSpace(response.code) ? code.Trim() : response.code.Trim();
                ExperimentSequenceProgress.StoreResolvedParticipant(
                    participantCode,
                    response.ParticipantId,
                    response.header,
                    response.ResolvedOrder);
                _codeStatusMessage = AppLocalization.F("menu.code.validated", participantCode);
            }
            else
            {
                _codeStatusMessage = string.IsNullOrWhiteSpace(error)
                    ? AppLocalization.T("error.order")
                    : error;
            }

            Refresh();
        }

        private void LoadNextScene()
        {
            if (!ExperimentSequenceProgress.HasResolvedParticipant)
            {
                _codeStatusMessage = AppLocalization.T("error.participant_unresolved");
                Refresh();
                return;
            }

            var nextScene = ExperimentSequenceProgress.GetNextScene();
            if (nextScene != null)
            {
                LoadSequenceScene(nextScene);
            }
        }

        private void LoadSceneIndex0() { LoadSequenceSceneAt(0); }
        private void LoadSceneIndex1() { LoadSequenceSceneAt(1); }
        private void LoadSceneIndex2() { LoadSequenceSceneAt(2); }
        private void LoadSceneIndex3() { LoadSequenceSceneAt(3); }

        private void LoadSequenceSceneAt(int index)
        {
            LoadSequenceScene(ExperimentSequenceProgress.GetScene(index));
        }

        private void LoadSequenceScene(SequenceSceneInfo scene)
        {
            if (!ExperimentSequenceProgress.HasResolvedParticipant)
            {
                _codeStatusMessage = AppLocalization.T("error.participant_unresolved");
                Refresh();
                return;
            }

            if (scene == null || !ExperimentSequenceProgress.CanLaunch(scene.SceneName))
            {
                Refresh();
                return;
            }

            ExperimentSequenceProgress.StartSequence(false);
            SceneManager.LoadScene(scene.SceneName);
        }

        private void DownloadData()
        {
            var path = SessionDataExporter.ExportAllLocalData();
            ExperimentSequenceProgress.SetLastExportPath(path);
            GUIUtility.systemCopyBuffer = path;
            Refresh();
            statusLabel.text = AppLocalization.F("menu.exported", path);
        }

        private void ResetProgress()
        {
            ExperimentSequenceProgress.StartSequence(true);
            _codeStatusMessage = string.Empty;
            participantCodeInput?.SetTextWithoutNotify(string.Empty);
            Refresh();
        }

        private void ResolveApiServices()
        {
            if (apiClient == null)
            {
                apiClient = FindAnyObjectByType<ApiClient>(FindObjectsInactive.Include);
            }

            if (config == null && apiClient != null)
            {
                config = apiClient.Config;
            }

            if (config == null)
            {
                config = ResolveDefaultMenuConfig();
            }

            if (apiClient == null)
            {
                apiClient = gameObject.AddComponent<ApiClient>();
            }

            apiClient.Configure(config, true);

            if (scenarioOrderService == null)
            {
                scenarioOrderService = GetComponent<ScenarioOrderService>();
            }

            if (scenarioOrderService == null)
            {
                scenarioOrderService = gameObject.AddComponent<ScenarioOrderService>();
            }
        }

        private static AppConfig ResolveDefaultMenuConfig()
        {
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<AppConfig>("Assets/Data/SO/ui.asset");
#else
            return null;
#endif
        }

        private void SetEnglish() { AppLocalization.SetLanguage(AppLanguage.English); }
        private void SetSpanish() { AppLocalization.SetLanguage(AppLanguage.Spanish); }
        private void SetCatalan() { AppLocalization.SetLanguage(AppLanguage.Catalan); }

        private void RefreshLanguageButtons()
        {
            if (languageButtons == null)
            {
                return;
            }

            for (var i = 0; i < languageButtons.Length; i++)
            {
                if (languageButtons[i] == null)
                {
                    continue;
                }

                var language = (AppLanguage)i;
                var selected = AppLocalization.CurrentLanguage == language;
                SetButtonText(languageButtons[i], AppLocalization.LanguageLabel(language), Color.white);
                SetButtonColor(languageButtons[i], selected ? Navy : Disabled, Color.white);
            }
        }

        private void BuildRuntimeFallbackUi()
        {
            var canvasObject = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            menuCanvas = canvasObject.GetComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = CreateImage("Background", canvasObject.transform, BackgroundColor, null, false);
            Stretch(background.rectTransform);

            var card = CreateImage("MainCard", background.transform, CardColor, roundedSprite, false);
            SetAnchored(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1040f, 920f), Vector2.zero);
            card.gameObject.AddComponent<Shadow>().effectColor = new Color(0.03f, 0.1f, 0.21f, 0.12f);
            var cardLayout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(58, 58, 42, 42);
            cardLayout.spacing = 12f;
            cardLayout.childAlignment = TextAnchor.UpperCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            titleLabel = CreateText("Title", card.transform, string.Empty, 52f, Navy, titleFont, TextAlignmentOptions.Center, FontStyles.Normal, 72f);
            participantLabel = CreateText("Participant", card.transform, string.Empty, 22f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal, 32f);
            BuildCodeEntry(card.transform);
            BuildLanguageSelector(card.transform);
            statusLabel = CreateText("Status", card.transform, string.Empty, 24f, MainText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold, 72f);
            BuildSceneButtons(card.transform);
            continueButton = CreateButton("Continue", card.transform, string.Empty, Navy, Color.white, 56f, true);
            downloadButton = CreateButton("Download", card.transform, string.Empty, Green, Color.white, 56f, true);
            resetButton = CreateButton("Reset", card.transform, string.Empty, Disabled, Color.white, 50f, true);
        }

        private void BuildCodeEntry(Transform parent)
        {
            var group = CreateRectTransform("ParticipantCodeEntry", parent);
            var layout = group.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var element = group.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 96f;
            element.minHeight = 96f;

            var row = CreateRectTransform("ParticipantCodeRow", group);
            var rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 10f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

            participantCodeInput = CreateInputField("ParticipantCodeInput", row, AppLocalization.T("menu.code.placeholder"));
            validateCodeButton = CreateButton("ValidateParticipantCode", row, AppLocalization.T("menu.code.validate"), Navy, Color.white, 52f, true);
            var validateLayout = validateCodeButton.GetComponent<LayoutElement>();
            validateLayout.preferredWidth = 220f;
            validateLayout.minWidth = 220f;

            codeStatusLabel = CreateText("ParticipantCodeStatus", group, string.Empty, 18f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal, 28f);
        }

        private void BuildLanguageSelector(Transform parent)
        {
            var row = CreateRectTransform("LanguageSelector", parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            languageButtons = new[]
            {
                CreateButton("Language_English", row, AppLocalization.LanguageLabel(AppLanguage.English), Disabled, Color.white, 42f, false),
                CreateButton("Language_Spanish", row, AppLocalization.LanguageLabel(AppLanguage.Spanish), Disabled, Color.white, 42f, false),
                CreateButton("Language_Catalan", row, AppLocalization.LanguageLabel(AppLanguage.Catalan), Navy, Color.white, 42f, false)
            };
        }

        private void BuildSceneButtons(Transform parent)
        {
            var group = CreateRectTransform("SceneButtons", parent);
            var layout = group.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            group.gameObject.AddComponent<LayoutElement>().preferredHeight = 276f;

            sceneButtons = new[]
            {
                CreateButton("Scene_UIScene", group, string.Empty, Navy, Color.white, 54f, true),
                CreateButton("Scene_MuseumScene", group, string.Empty, Navy, Color.white, 54f, true),
                CreateButton("Scene_DangerScene", group, string.Empty, Navy, Color.white, 54f, true),
                CreateButton("Scene_ForestScene", group, string.Empty, Navy, Color.white, 54f, true)
            };
        }

        private TMP_InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var inputImage = CreateImage(name, parent, Color.white, roundedSprite, true);
            inputImage.gameObject.AddComponent<Outline>().effectColor = Border;

            var layout = inputImage.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 52f;
            layout.minHeight = 52f;
            layout.flexibleWidth = 1f;

            var input = inputImage.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = inputImage;
            input.characterLimit = 32;

            var textArea = CreateRectTransform("Text Area", inputImage.transform);
            Stretch(textArea, 16f, 6f, 16f, 6f);
            input.textViewport = textArea;

            var text = CreateText("Text", textArea, string.Empty, 22f, MainText, bodyFont, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 40f);
            Stretch(text.rectTransform);
            input.textComponent = text;

            var placeholderLabel = CreateText("Placeholder", textArea, placeholder, 22f, SecondaryText, bodyFont, TextAlignmentOptions.MidlineLeft, FontStyles.Italic, 40f);
            Stretch(placeholderLabel.rectTransform);
            input.placeholder = placeholderLabel;

            return input;
        }

        private Button CreateButton(string name, Transform parent, string label, Color background, Color textColor, float height, bool primary)
        {
            var image = CreateImage(name, parent, background, roundedSprite, true);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var layout = image.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;

            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = primary ? NavyDark : LightFill;
            colors.pressedColor = primary ? NavyDark : Border;
            colors.selectedColor = background;
            colors.disabledColor = new Color(background.r, background.g, background.b, primary ? 0.35f : 0.65f);
            button.colors = colors;

            var outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = primary ? new Color(0f, 0f, 0f, 0f) : Border;

            var text = CreateText("Label", image.transform, label, 22f, textColor, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold, height);
            Stretch(text.rectTransform, 20f, 8f, 20f, 8f);

            var animator = image.gameObject.AddComponent<LeanUIButtonAnimator>();
            animator.ConfigureMotion(1.02f, 0.97f, 0f, 0f, 0.08f);
            return button;
        }

        private TMP_Text CreateText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TMP_FontAsset font,
            TextAlignmentOptions alignment,
            FontStyles fontStyle,
            float height)
        {
            var rect = CreateRectTransform(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = fontStyle | FontStyles.Bold;
            label.enableWordWrapping = true;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.margin = new Vector4(8f, 4f, 8f, 4f);
            if (font != null)
            {
                label.font = font;
            }

            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            return label;
        }

        private Image CreateImage(string name, Transform parent, Color color, Sprite sprite, bool raycastTarget)
        {
            var rect = CreateRectTransform(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        private static RectTransform CreateRectTransform(string name, Transform parent)
        {
            var target = new GameObject(name, typeof(RectTransform));
            target.transform.SetParent(parent, false);
            return target.GetComponent<RectTransform>();
        }

        private static string GetDisplayName(SequenceSceneInfo scene)
        {
            return scene != null ? AppLocalization.T("scene." + scene.Id) : string.Empty;
        }

        private void SetButtonText(Button button, string text, Color? textColor = null)
        {
            if (button == null)
            {
                return;
            }

            var label = EnsureButtonLabel(button);
            if (label != null)
            {
                label.text = text ?? string.Empty;
                if (textColor.HasValue)
                {
                    label.color = textColor.Value;
                }
            }
        }

        private void SetButtonColor(Button button, Color background, Color textColor)
        {
            if (button == null)
            {
                return;
            }

            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = background;
            }

            var label = EnsureButtonLabel(button);
            if (label != null)
            {
                label.color = textColor;
            }

            var colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(background, Color.black, 0.18f);
            colors.selectedColor = background;
            colors.disabledColor = new Color32(189, 196, 207, 255);
            button.colors = colors;
        }

        private TMP_Text EnsureButtonLabel(Button button)
        {
            if (button == null)
            {
                return null;
            }

            var label = button.GetComponentInChildren<TMP_Text>(true);
            if (label == null)
            {
                var rectTransform = CreateRectTransform("Label", button.transform);
                label = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
            }

            label.gameObject.SetActive(true);
            label.enabled = true;
            label.transform.SetAsLastSibling();
            label.raycastTarget = false;
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            label.fontSize = 22f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 22f;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.margin = Vector4.zero;
            label.alpha = 1f;
            if (bodyFont != null)
            {
                label.font = bodyFont;
            }

            Stretch(label.rectTransform, 18f, 4f, 18f, 4f);
            return label;
        }

        private void BindSceneButton(int index, UnityEngine.Events.UnityAction action)
        {
            if (sceneButtons != null && index < sceneButtons.Length && sceneButtons[index] != null)
            {
                sceneButtons[index].onClick.AddListener(action);
            }
        }

        private void UnbindSceneButton(int index, UnityEngine.Events.UnityAction action)
        {
            if (sceneButtons != null && index < sceneButtons.Length && sceneButtons[index] != null)
            {
                sceneButtons[index].onClick.RemoveListener(action);
            }
        }

        private static T Resolve<T>(T current, string objectName) where T : Component
        {
            return current != null ? current : FindSceneComponent<T>(objectName);
        }

        private static T FindSceneComponent<T>(string objectName) where T : Component
        {
            var target = GameObject.Find(objectName);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static bool HasButtonSet(Button[] buttons, int requiredCount)
        {
            if (buttons == null || buttons.Length < requiredCount)
            {
                return false;
            }

            for (var i = 0; i < requiredCount; i++)
            {
                if (buttons[i] == null)
                {
                    return false;
                }
            }

            return true;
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

        private static void EnsureEventSystem()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null)
            {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }

            eventSystem.gameObject.SetActive(true);

#if ENABLE_INPUT_SYSTEM
            var inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }

            inputModule.enabled = true;

            var standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (standaloneModule != null)
            {
                standaloneModule.enabled = false;
            }
#else
            var standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (standaloneModule == null)
            {
                standaloneModule = eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }

            standaloneModule.enabled = true;
#endif
        }

        private void ResolveVisualAssets()
        {
#if UNITY_EDITOR
            if (titleFont == null)
            {
                titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Instrument_Serif/InstrumentSerif-Regular SDF.asset");
            }

            if (bodyFont == null)
            {
                bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Source_Sans_3/SourceSans3-VariableFont_wght SDF.asset");
            }

            if (roundedSprite == null)
            {
                roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/VRTemplateAssets/Sprites/UI/Round Radius 10.png");
            }
#endif
        }
    }
}
