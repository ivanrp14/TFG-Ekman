using System.Collections;
using System.Globalization;
using System.Text;
using TMPro;
using TfgEkman.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TfgVrEkman.UI
{
    public class EmotionResponsePanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TimedButtonResponseGroup responseGroup;
        [SerializeField] private GameObject responseRoot;
        [SerializeField] private Renderer wallRenderer;
        [SerializeField] private RawImage canvasRawImage;
        [SerializeField] private Image canvasImage;
        [SerializeField] private TMP_Text progressLabel;
        [SerializeField] private ProgressBarUI progressBar;
        [SerializeField] private TMP_Text instructionLabel;
        [SerializeField] private TMP_Text secondaryInstructionLabel;
        [SerializeField] private Color emptyCanvasColor = Color.black;
        [SerializeField] private Color visibleCanvasColor = Color.white;
        [SerializeField] private string viewingPromptKey = "emotion.viewing_prompt";
        [SerializeField] private string countdownPromptKey = "emotion.countdown_prompt";
        [SerializeField] private string responsePromptKey = "emotion.response_prompt";
        [SerializeField, Min(0f)] private float viewingDelaySeconds = 5f;
        [SerializeField] private RectTransform worldResponseCanvas;
        [SerializeField] private bool preserveManualResponseLayout = true;
        [SerializeField] private string[] emotions =
        {
            "alegria",
            "tristesa",
            "ira",
            "fastig",
            "por",
            "neutre",
            "sorpresa"
        };
        [SerializeField] private float dwellSeconds = 0.8f;

        private float _trialStartedAt;
        private bool _confirmed;
        private Sprite _runtimeSprite;
        private Coroutine _responseRevealRoutine;
        private RectTransform _worldResponseCanvas;
        private Texture2D _pendingTrialTexture;
        private int _lastCurrentTrial;
        private int _lastTotalTrials;
        private int _lastRemainingSeconds;

        private const float ResponseRootMaxWidth = 760f;
        private const float ResponseRootMinWidth = 620f;
        private const float ResponseRootHorizontalMargin = 18f;
        private const float ResponseButtonMinWidth = 146f;
        private const float ResponseButtonMaxWidth = 176f;
        private const float ResponseButtonMinHeight = 72f;
        private const float ResponseButtonMaxHeight = 82f;

        public string SelectedEmotion { get; private set; } = string.Empty;
        public int LastReactionTimeMs { get; private set; }
        public bool IsResponseWindowActive { get; private set; }

        public bool HasConfirmedResponse
        {
            get { return _confirmed; }
        }

        public float DwellSeconds
        {
            get { return dwellSeconds; }
        }

        private void Awake()
        {
            ResolveResponseGroup();
            ResolveCanvasTargets();
            ResolveProgressReferences();
            ResolveInstructionReferences();
            ApplyEmotionResponseOptions();
            ApplyTexture(null);
            ApplyTrialProgress(0, 0);
        }

        private void OnEnable()
        {
            AppLocalization.LanguageChanged -= HandleLanguageChanged;
            AppLocalization.LanguageChanged += HandleLanguageChanged;
            BindResponseGroup();
        }

        private void OnDisable()
        {
            AppLocalization.LanguageChanged -= HandleLanguageChanged;
            StopResponseRevealRoutine();
            IsResponseWindowActive = false;
            _pendingTrialTexture = null;
            UnbindResponseGroup();
        }

        private void OnDestroy()
        {
            AppLocalization.LanguageChanged -= HandleLanguageChanged;
            UnbindResponseGroup();
            ReleaseRuntimeSprite();
        }

        public void Show()
        {
            SetVisible(true);
        }

        public void Hide()
        {
            StopResponseRevealRoutine();
            _confirmed = false;
            IsResponseWindowActive = false;
            _pendingTrialTexture = null;
            responseGroup?.ClearResponse();
            ResetSelectableOptionButtons();
            SetResponseControlsVisible(false);
            SetVisible(false);
        }

        public void ShowBlackScreen()
        {
            StopResponseRevealRoutine();
            _confirmed = false;
            IsResponseWindowActive = false;
            _pendingTrialTexture = null;
            SelectedEmotion = string.Empty;
            LastReactionTimeMs = 0;
            responseGroup?.ClearResponse();
            ResetSelectableOptionButtons();
            SetVisible(true);
            SetResponseControlsVisible(false);
            ApplyTexture(null);
        }

        public void BeginTrial(ImageData image, Texture2D texture)
        {
            BeginTrial(image, texture, 1, 1);
        }

        public void BeginTrial(ImageData image, Texture2D texture, int currentTrial, int totalTrials)
        {
            StopResponseRevealRoutine();
            _confirmed = false;
            IsResponseWindowActive = false;
            _pendingTrialTexture = null;
            SelectedEmotion = string.Empty;
            LastReactionTimeMs = 0;
            _trialStartedAt = 0f;
            ApplyTrialProgress(currentTrial, totalTrials);
            SetVisible(true);
            EnsureWorldResponseControls();
            ResetSelectableOptionButtons();
            ApplyEmotionResponseOptions();

            if (ShouldShowViewingCountdown(currentTrial))
            {
                _pendingTrialTexture = texture;
                ApplyTexture(texture);
                SetInstructionText(Mathf.CeilToInt(Mathf.Max(0f, viewingDelaySeconds)));
                ShowResponseControlsPreview();
                _responseRevealRoutine = StartCoroutine(RevealResponseControlsAfterViewingDelay());
                return;
            }

            ApplyTexture(texture);
            ShowResponseControlsImmediately();
        }

        public void ConfirmEmotion(string emotion)
        {
            ConfirmEmotion(emotion, Mathf.RoundToInt((Time.realtimeSinceStartup - _trialStartedAt) * 1000f));
        }

        public void ConfirmEmotion(string emotion, int reactionTimeMs)
        {
            if (_confirmed || !TryNormalizeEmotion(emotion, out var normalizedEmotion))
            {
                return;
            }

            SelectedEmotion = normalizedEmotion;
            LastReactionTimeMs = Mathf.Max(0, reactionTimeMs);
            _confirmed = true;
        }

        public void ShowFeedback(string emotion, bool isCorrect)
        {
            Debug.Log("[EmotionResponsePanel] Confirmed " + emotion + " correct=" + isCorrect);
        }

        private bool IsAllowedEmotion(string emotion)
        {
            if (string.IsNullOrEmpty(emotion) || emotions == null || emotions.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < emotions.Length; i++)
            {
                if (emotions[i] == emotion)
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryNormalizeEmotion(string value, out string normalizedEmotion)
        {
            normalizedEmotion = string.Empty;

            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            if (emotions == null || emotions.Length == 0)
            {
                return false;
            }

            var lookup = NormalizeLookup(value);
            for (var i = 0; i < emotions.Length; i++)
            {
                if (NormalizeLookup(emotions[i]) == lookup)
                {
                    normalizedEmotion = emotions[i];
                    return true;
                }
            }

            if (lookup.Contains("alegr") || lookup.Contains("joy") || lookup.Contains("happ"))
            {
                normalizedEmotion = "alegria";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("trist") || lookup.Contains("sad"))
            {
                normalizedEmotion = "tristesa";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("ira") || lookup.Contains("anger") || lookup.Contains("rab") || lookup.Contains("enfad") || lookup.Contains("enoj"))
            {
                normalizedEmotion = "ira";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("fastig") || lookup.Contains("fastic") || lookup.Contains("asco") || lookup.Contains("disgust"))
            {
                normalizedEmotion = "fastig";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("por") || lookup.Contains("miedo") || lookup.Contains("fear"))
            {
                normalizedEmotion = "por";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("neut") || lookup.Contains("neutral"))
            {
                normalizedEmotion = "neutre";
                return IsAllowedEmotion(normalizedEmotion);
            }

            if (lookup.Contains("sorp") || lookup.Contains("surpris"))
            {
                normalizedEmotion = "sorpresa";
                return IsAllowedEmotion(normalizedEmotion);
            }

            return false;
        }

        private void ResolveResponseGroup()
        {
            if (responseGroup == null)
            {
                responseGroup = GetComponentInChildren<TimedButtonResponseGroup>(true);
            }

            if (responseRoot == null && responseGroup != null)
            {
                responseRoot = responseGroup.gameObject;
            }
        }

        private void BindResponseGroup()
        {
            ResolveResponseGroup();

            if (responseGroup == null)
            {
                return;
            }

            responseGroup.ResponseSubmitted -= HandleTrackedResponse;
            responseGroup.ResponseSubmitted += HandleTrackedResponse;
            ApplyEmotionResponseOptions();
        }

        private void UnbindResponseGroup()
        {
            if (responseGroup != null)
            {
                responseGroup.ResponseSubmitted -= HandleTrackedResponse;
            }
        }

        private void HandleTrackedResponse(TimedButtonResponse response)
        {
            if (response != null)
            {
                ConfirmEmotion(response.Value, response.ReactionTimeMs);
            }
        }

        private void SetVisible(bool visible)
        {
            ResolveVisibilityRoot().SetActive(visible);
        }

        private void SetResponseControlsVisible(bool visible)
        {
            var responseCanvas = ResolveWorldResponseCanvas();
            if (responseCanvas != null)
            {
                responseCanvas.gameObject.SetActive(visible);
            }

            if (responseRoot != null)
            {
                responseRoot.SetActive(visible);
            }
        }

        private void ResetSelectableOptionButtons()
        {
            ResetSelectableOptionButtons(GetComponentsInChildren<SelectableOptionButton>(true));

            if (responseRoot != null && !responseRoot.transform.IsChildOf(transform))
            {
                ResetSelectableOptionButtons(responseRoot.GetComponentsInChildren<SelectableOptionButton>(true));
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private static void ResetSelectableOptionButtons(SelectableOptionButton[] options)
        {
            for (var i = 0; i < options.Length; i++)
            {
                if (options[i] != null)
                {
                    options[i].SetSelected(false);
                }
            }
        }

        private GameObject ResolveVisibilityRoot()
        {
            if (root != null && (root == gameObject || root.transform.IsChildOf(transform)))
            {
                return root;
            }

            return gameObject;
        }

        private void ResolveCanvasTargets()
        {
            if (canvasRawImage == null)
            {
                var rawImages = GetComponentsInChildren<RawImage>(true);
                if (rawImages.Length == 1)
                {
                    canvasRawImage = rawImages[0];
                }
            }

            if (canvasImage == null)
            {
                var faceImageTransform = transform.Find("FacePlaceholder");
                if (faceImageTransform != null)
                {
                    canvasImage = faceImageTransform.GetComponent<Image>();
                }
            }

            if (canvasImage == null)
            {
                var images = GetComponentsInChildren<Image>(true);
                if (images.Length == 1)
                {
                    canvasImage = images[0];
                }
            }
        }

        private void ResolveProgressReferences()
        {
            if (progressLabel == null)
            {
                var labelTransform = transform.Find("ProgressLabel");
                progressLabel = labelTransform != null
                    ? labelTransform.GetComponent<TMP_Text>()
                    : null;
            }

            if (progressLabel == null)
            {
                var labels = GetComponentsInChildren<TMP_Text>(true);
                for (var i = 0; i < labels.Length; i++)
                {
                    var current = labels[i];
                    if (current != null && NormalizeLookup(current.gameObject.name).Contains("progress"))
                    {
                        progressLabel = current;
                        break;
                    }
                }
            }

            if (progressBar == null)
            {
                progressBar = GetComponentInChildren<ProgressBarUI>(true);
            }
        }

        private void ResolveInstructionReferences()
        {
            if (instructionLabel == null)
            {
                instructionLabel = FindTextChild("Question");
            }

            if (secondaryInstructionLabel == null)
            {
                secondaryInstructionLabel = FindTextChild("Subtitle");
            }
        }

        private TMP_Text FindTextChild(string childName)
        {
            var labels = GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                var current = labels[i];
                if (current != null && current.gameObject.name == childName && !IsUnderResponseRoot(current.transform))
                {
                    return current;
                }
            }

            return null;
        }

        private bool IsUnderResponseRoot(Transform target)
        {
            return target != null && responseRoot != null && target.IsChildOf(responseRoot.transform);
        }

        private void SetInstructionText(int remainingSeconds)
        {
            ResolveInstructionReferences();
            _lastRemainingSeconds = Mathf.Max(0, remainingSeconds);
            var viewingPrompt = AppLocalization.T(viewingPromptKey);

            if (instructionLabel != null)
            {
                instructionLabel.text = viewingPrompt;
            }

            if (secondaryInstructionLabel != null)
            {
                secondaryInstructionLabel.text = remainingSeconds > 0
                    ? AppLocalization.F(countdownPromptKey, remainingSeconds)
                    : AppLocalization.T(responsePromptKey);
                return;
            }

            if (instructionLabel != null && remainingSeconds > 0)
            {
                instructionLabel.text = viewingPrompt + "\n" + AppLocalization.F(countdownPromptKey, remainingSeconds);
            }
        }

        private IEnumerator RevealResponseControlsAfterViewingDelay()
        {
            var delay = Mathf.Max(0f, viewingDelaySeconds);
            if (delay > 0f)
            {
                var revealAt = Time.realtimeSinceStartup + delay;
                while (Time.realtimeSinceStartup < revealAt)
                {
                    var remaining = Mathf.Max(1, Mathf.CeilToInt(revealAt - Time.realtimeSinceStartup));
                    SetInstructionText(remaining);
                    yield return null;
                }
            }

            ApplyTexture(_pendingTrialTexture);
            _pendingTrialTexture = null;
            SetInstructionText(0);
            ActivateResponseControls();
            _trialStartedAt = Time.realtimeSinceStartup;
            IsResponseWindowActive = true;
            responseGroup?.BeginResponseWindow();
            SetResponseButtonsInteractable(true);
            _responseRevealRoutine = null;
        }

        private bool ShouldShowViewingCountdown(int currentTrial)
        {
            return viewingDelaySeconds > 0f && currentTrial <= 1;
        }

        private void ShowResponseControlsImmediately()
        {
            SetInstructionText(0);
            ActivateResponseControls();
            _trialStartedAt = Time.realtimeSinceStartup;
            IsResponseWindowActive = true;
            responseGroup?.BeginResponseWindow();
            SetResponseButtonsInteractable(true);
        }

        private void ShowResponseControlsPreview()
        {
            responseGroup?.ClearResponse();
            EnsureWorldResponseControls();
            SetResponseControlsVisible(true);
            ApplyEmotionButtonLayoutIfAllowed();
            ResetSelectableOptionButtons();
            SetResponseButtonsInteractable(false);
            IsResponseWindowActive = false;
        }

        private void ActivateResponseControls()
        {
            responseGroup?.ClearResponse();
            EnsureWorldResponseControls();
            SetResponseControlsVisible(true);
            ApplyEmotionButtonLayoutIfAllowed();
            ResetSelectableOptionButtons();
            SetResponseButtonsInteractable(true);
        }

        private void StopResponseRevealRoutine()
        {
            if (_responseRevealRoutine == null)
            {
                return;
            }

            StopCoroutine(_responseRevealRoutine);
            _responseRevealRoutine = null;
        }

        private void EnsureWorldResponseControls()
        {
            ResolveWorldResponseCanvas();
            ReparentResponseRootToWorldCanvas();
        }

        private RectTransform ResolveWorldResponseCanvas()
        {
            if (_worldResponseCanvas == null)
            {
                _worldResponseCanvas = worldResponseCanvas;
            }

            return _worldResponseCanvas;
        }

        private void ReparentResponseRootToWorldCanvas()
        {
            if (_worldResponseCanvas == null || responseRoot == null || responseRoot.transform.parent == _worldResponseCanvas)
            {
                return;
            }

            responseRoot.transform.SetParent(_worldResponseCanvas, false);

            var responseRect = responseRoot.transform as RectTransform;
            if (responseRect != null)
            {
                responseRect.anchorMin = new Vector2(0.5f, 0.5f);
                responseRect.anchorMax = new Vector2(0.5f, 0.5f);
                responseRect.pivot = new Vector2(0.5f, 0.5f);
                responseRect.anchoredPosition = Vector2.zero;
                responseRect.localRotation = Quaternion.identity;
                responseRect.localScale = Vector3.one;
                responseRect.localPosition = Vector3.zero;
            }
            else
            {
                responseRoot.transform.localPosition = Vector3.zero;
                responseRoot.transform.localRotation = Quaternion.identity;
                responseRoot.transform.localScale = Vector3.one;
            }
        }

        private void ApplyEmotionButtonLayoutIfAllowed()
        {
            if (preserveManualResponseLayout)
            {
                return;
            }

            ApplyEmotionButtonLayout();
        }

        private void ApplyEmotionButtonLayout()
        {
            var buttonRoot = responseRoot != null
                ? responseRoot.transform
                : responseGroup != null ? responseGroup.transform : null;
            if (buttonRoot == null)
            {
                return;
            }

            var buttons = buttonRoot.GetComponentsInChildren<Button>(true);
            if (buttons == null || buttons.Length == 0)
            {
                return;
            }

            var activeButtons = new System.Collections.Generic.List<Button>(buttons.Length);
            for (var i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.activeSelf)
                {
                    activeButtons.Add(buttons[i]);
                }
            }

            var count = activeButtons.Count;
            if (count == 0)
            {
                return;
            }

            var rootRect = buttonRoot as RectTransform;

            var firstRowCount = count <= 4 ? count : Mathf.CeilToInt(count / 2f);
            if (count == 7)
            {
                firstRowCount = 4;
            }

            var secondRowCount = Mathf.Max(0, count - firstRowCount);
            var widestRowCount = Mathf.Max(firstRowCount, secondRowCount);
            var horizontalGap = count <= 4 ? 22f : 16f;
            var verticalGap = 16f;
            var availableWidth = ResolveResponseRootWidth(rootRect);
            var maxButtonWidth = (availableWidth - Mathf.Max(0, widestRowCount - 1) * horizontalGap) / Mathf.Max(1, widestRowCount);
            var buttonSize = ResolveEmotionButtonSize(activeButtons, maxButtonWidth);
            var rowStep = buttonSize.y + verticalGap;
            var layoutHeight = secondRowCount > 0 ? rowStep + buttonSize.y : buttonSize.y;

            if (rootRect != null)
            {
                rootRect.sizeDelta = new Vector2(availableWidth, layoutHeight);
                rootRect.anchorMin = new Vector2(0.5f, 0.5f);
                rootRect.anchorMax = new Vector2(0.5f, 0.5f);
                rootRect.pivot = new Vector2(0.5f, 0.5f);
                rootRect.anchoredPosition = Vector2.zero;
                rootRect.localRotation = Quaternion.identity;
                rootRect.localScale = Vector3.one;
                rootRect.localPosition = new Vector3(rootRect.localPosition.x, rootRect.localPosition.y, 0f);
            }

            for (var i = 0; i < count; i++)
            {
                var row = i < firstRowCount ? 0 : 1;
                var column = row == 0 ? i : i - firstRowCount;
                var rowCount = row == 0 ? firstRowCount : secondRowCount;
                var x = (column - (rowCount - 1) * 0.5f) * (buttonSize.x + horizontalGap);
                var y = secondRowCount > 0
                    ? (row == 0 ? rowStep * 0.5f : -rowStep * 0.5f)
                    : 0f;

                var rect = activeButtons[i].transform as RectTransform;
                if (rect == null)
                {
                    continue;
                }

                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = buttonSize;
                rect.anchoredPosition = new Vector2(x, y);
                rect.localRotation = Quaternion.identity;
                rect.localScale = Vector3.one;
                rect.localPosition = new Vector3(rect.localPosition.x, rect.localPosition.y, 0f);
            }
        }

        private static float ResolveResponseRootWidth(RectTransform rootRect)
        {
            var parentRect = rootRect != null ? rootRect.parent as RectTransform : null;
            var parentWidth = parentRect != null && parentRect.rect.width > 1f
                ? parentRect.rect.width
                : ResponseRootMaxWidth;
            var availableWidth = parentWidth - ResponseRootHorizontalMargin * 2f;

            return Mathf.Clamp(availableWidth, ResponseRootMinWidth, ResponseRootMaxWidth);
        }

        private static Vector2 ResolveEmotionButtonSize(System.Collections.Generic.List<Button> buttons, float maxWidth)
        {
            var height = ResponseButtonMaxHeight;
            for (var i = 0; i < buttons.Count; i++)
            {
                var rect = buttons[i] != null ? buttons[i].transform as RectTransform : null;
                if (rect != null && rect.rect.width > 20f && rect.rect.height > 20f)
                {
                    height = Mathf.Clamp(rect.rect.height, ResponseButtonMinHeight, ResponseButtonMaxHeight);
                    break;
                }
            }

            return new Vector2(
                Mathf.Clamp(maxWidth, ResponseButtonMinWidth, ResponseButtonMaxWidth),
                height);
        }

        private void SetResponseButtonsInteractable(bool interactable)
        {
            var buttonRoot = responseRoot != null
                ? responseRoot.transform
                : responseGroup != null ? responseGroup.transform : null;
            if (buttonRoot == null)
            {
                return;
            }

            var buttons = buttonRoot.GetComponentsInChildren<Button>(true);
            for (var i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null)
                {
                    buttons[i].interactable = interactable;
                }
            }
        }

        private void ApplyTrialProgress(int currentTrial, int totalTrials)
        {
            ResolveProgressReferences();
            _lastCurrentTrial = currentTrial;
            _lastTotalTrials = totalTrials;

            var total = Mathf.Max(0, totalTrials);
            var current = total > 0 ? Mathf.Clamp(currentTrial, 1, total) : 0;

            if (progressLabel != null)
            {
                progressLabel.text = total > 0
                    ? AppLocalization.F("emotion.progress", current, total)
                    : AppLocalization.T("ui.progress.image");
            }

            if (progressBar != null)
            {
                progressBar.SetProgress(total > 0 ? current / (float)total : 0f);
            }
        }

        private void ApplyTexture(Texture2D texture)
        {
            if (wallRenderer != null)
            {
                wallRenderer.material.mainTexture = texture;
            }

            if (canvasRawImage != null)
            {
                canvasRawImage.texture = texture;
                canvasRawImage.color = texture != null ? visibleCanvasColor : emptyCanvasColor;
            }

            if (canvasImage != null)
            {
                canvasImage.sprite = BuildSprite(texture);
                canvasImage.color = texture != null ? visibleCanvasColor : emptyCanvasColor;
                SetPlaceholderLabelsVisible(texture == null);
            }
        }

        private void SetPlaceholderLabelsVisible(bool visible)
        {
            if (canvasImage == null)
            {
                return;
            }

            var tmpLabels = canvasImage.GetComponentsInChildren<TMPro.TMP_Text>(true);
            for (var i = 0; i < tmpLabels.Length; i++)
            {
                if (tmpLabels[i] != null)
                {
                    tmpLabels[i].gameObject.SetActive(visible);
                }
            }

            var uiLabels = canvasImage.GetComponentsInChildren<Text>(true);
            for (var i = 0; i < uiLabels.Length; i++)
            {
                if (uiLabels[i] != null)
                {
                    uiLabels[i].gameObject.SetActive(visible);
                }
            }
        }

        private Sprite BuildSprite(Texture2D texture)
        {
            ReleaseRuntimeSprite();

            if (texture == null)
            {
                return null;
            }

            _runtimeSprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f));

            return _runtimeSprite;
        }

        private void ReleaseRuntimeSprite()
        {
            if (_runtimeSprite != null)
            {
                Destroy(_runtimeSprite);
                _runtimeSprite = null;
            }
        }

        private void HandleLanguageChanged()
        {
            ApplyEmotionButtonLabels();
            ApplyTrialProgress(_lastCurrentTrial, _lastTotalTrials);
            SetInstructionText(IsResponseWindowActive ? 0 : _lastRemainingSeconds);
        }

        private void ApplyEmotionResponseOptions()
        {
            if (responseGroup != null && emotions != null && emotions.Length > 0)
            {
                responseGroup.SetOptionValues(emotions);
            }

            ApplyEmotionButtonLabels();
        }

        private void ApplyEmotionButtonLabels()
        {
            var buttonRoot = responseRoot != null
                ? responseRoot.transform
                : responseGroup != null ? responseGroup.transform : null;
            if (buttonRoot == null || emotions == null || emotions.Length == 0)
            {
                return;
            }

            var buttons = buttonRoot.GetComponentsInChildren<Button>(true);
            for (var i = 0; i < buttons.Length && i < emotions.Length; i++)
            {
                if (buttons[i] == null)
                {
                    continue;
                }

                var label = buttons[i].GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = ResolveEmotionDisplayName(emotions[i]);
                }
            }

            ApplyEmotionButtonLayoutIfAllowed();
        }

        private static string ResolveEmotionDisplayName(string value)
        {
            var lookup = NormalizeLookup(value);
            if (lookup.Contains("alegr") || lookup.Contains("joy") || lookup.Contains("happ"))
            {
                return AppLocalization.T("ui.emotion.joy");
            }

            if (lookup.Contains("trist") || lookup.Contains("sad"))
            {
                return AppLocalization.T("ui.emotion.sadness");
            }

            if (lookup.Contains("ira") ||
                lookup.Contains("anger") ||
                lookup.Contains("rab") ||
                lookup.Contains("enfad") ||
                lookup.Contains("enoj") ||
                lookup.Contains("enuig"))
            {
                return AppLocalization.T("ui.emotion.anger");
            }

            if (lookup.Contains("fastig") || lookup.Contains("fastic") || lookup.Contains("asco") || lookup.Contains("disgust"))
            {
                return AppLocalization.T("ui.emotion.disgust");
            }

            if (lookup.Contains("por") || lookup.Contains("miedo") || lookup.Contains("fear"))
            {
                return AppLocalization.T("ui.emotion.fear");
            }

            if (lookup.Contains("neut") || lookup.Contains("neutral"))
            {
                return AppLocalization.T("ui.emotion.neutral");
            }

            if (lookup.Contains("sorp") || lookup.Contains("surpris"))
            {
                return AppLocalization.T("ui.emotion.surprise");
            }

            return value ?? string.Empty;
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
