using TfgVrEkman;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TfgVrEkman.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color32(244, 246, 250, 255);
        private static readonly Color PanelColor = new Color32(255, 255, 255, 255);
        private static readonly Color PrimaryColor = new Color32(16, 42, 86, 255);
        private static readonly Color PrimaryDisabledColor = new Color32(118, 128, 145, 255);
        private static readonly Color BorderColor = new Color32(211, 219, 232, 255);
        private static readonly Color TextColor = new Color32(14, 27, 51, 255);
        private static readonly Color MutedTextColor = new Color32(57, 72, 96, 255);

        private Font _font;
        private Text _statusLabel;
        private Text _participantLabel;
        private Button _continueButton;
        private Button[] _sceneButtons;

        private void Start()
        {
            _font = ResolveMenuFont();
            ExperimentSequenceProgress.StartSequence(false);
            EnsureEventSystem();
            BuildUi();
            Refresh();
        }

        private void BuildUi()
        {
            var canvasObject = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = CreatePanel("Background", canvasObject.transform, BackgroundColor);
            Stretch(background.rectTransform);

            var content = CreatePanel("Content", background.transform, PanelColor);
            var contentRect = content.rectTransform;
            contentRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentRect.pivot = new Vector2(0.5f, 0.5f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = new Vector2(780f, 700f);

            var outline = content.gameObject.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(42, 42, 30, 30);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateText("Title", content.transform, "Menú de l'experiment", 36, FontStyle.Bold, TextColor, 58f);
            _participantLabel = CreateText("Participant", content.transform, string.Empty, 18, FontStyle.Normal, MutedTextColor, 28f);
            _statusLabel = CreateText("Status", content.transform, string.Empty, 20, FontStyle.Normal, TextColor, 72f);

            _sceneButtons = new Button[ExperimentSequenceProgress.SceneCount];
            for (var i = 0; i < _sceneButtons.Length; i++)
            {
                var scene = ExperimentSequenceProgress.GetScene(i);
                var button = CreateButton("Scene_" + scene.SceneName, content.transform, string.Empty, 54f, PrimaryColor);
                var capturedScene = scene;
                button.onClick.AddListener(() => LoadSequenceScene(capturedScene));
                _sceneButtons[i] = button;
            }

            _continueButton = CreateButton("Continue", content.transform, "Continuar seqüència", 54f, PrimaryColor);
            _continueButton.onClick.AddListener(LoadNextScene);
            CreateButton("Download", content.transform, "Descarregar dades", 54f, new Color32(17, 99, 84, 255))
                .onClick.AddListener(DownloadData);
            CreateButton("Reset", content.transform, "Reiniciar progrés", 46f, PrimaryDisabledColor)
                .onClick.AddListener(ResetProgress);
        }

        private void Refresh()
        {
            var participantCode = ExperimentSequenceProgress.GetOrCreateParticipantCode();
            _participantLabel.text = "Participant: " + participantCode;

            var nextScene = ExperimentSequenceProgress.GetNextScene();
            if (ExperimentSequenceProgress.AllScenesCompleted)
            {
                _statusLabel.text = string.IsNullOrEmpty(ExperimentSequenceProgress.LastExportPath)
                    ? "Seqüència completada. Pots descarregar les dades."
                    : "Seqüència completada. Última exportació: " + ExperimentSequenceProgress.LastExportPath;
            }
            else
            {
                _statusLabel.text = nextScene != null
                    ? "Següent escena: " + nextScene.DisplayName
                    : "Selecciona una escena per començar.";
            }

            for (var i = 0; i < _sceneButtons.Length; i++)
            {
                var scene = ExperimentSequenceProgress.GetScene(i);
                var completed = ExperimentSequenceProgress.IsCompleted(scene.SceneName);
                var canLaunch = ExperimentSequenceProgress.CanLaunch(scene.SceneName);
                var label = _sceneButtons[i].GetComponentInChildren<Text>();

                if (completed)
                {
                    label.text = (i + 1) + ". " + scene.DisplayName + " - completat";
                }
                else if (canLaunch)
                {
                    label.text = (i + 1) + ". " + scene.DisplayName + " - començar";
                }
                else
                {
                    label.text = (i + 1) + ". " + scene.DisplayName + " - pendent";
                }

                _sceneButtons[i].interactable = canLaunch;
            }

            if (_continueButton != null)
            {
                _continueButton.interactable = !ExperimentSequenceProgress.AllScenesCompleted;
            }
        }

        private void LoadNextScene()
        {
            var nextScene = ExperimentSequenceProgress.GetNextScene();
            if (nextScene != null)
            {
                LoadSequenceScene(nextScene);
            }
        }

        private void LoadSequenceScene(SequenceSceneInfo scene)
        {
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
            _statusLabel.text = "Dades exportades a: " + path;
        }

        private void ResetProgress()
        {
            ExperimentSequenceProgress.StartSequence(true);
            Refresh();
        }

        private Image CreatePanel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var image = panel.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private Text CreateText(string name, Transform parent, string value, int size, FontStyle style, Color color, float height)
        {
            var textObject = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            textObject.transform.SetParent(parent, false);

            var text = textObject.GetComponent<Text>();
            text.text = value;
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            var layout = textObject.GetComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;

            return text;
        }

        private Button CreateButton(string name, Transform parent, string label, float height, Color color)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);

            var image = buttonObject.GetComponent<Image>();
            image.color = color;

            var button = buttonObject.GetComponent<Button>();
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.12f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.selectedColor = color;
            colors.disabledColor = new Color32(189, 196, 207, 255);
            button.colors = colors;

            var layout = buttonObject.GetComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;

            var text = CreateText("Label", buttonObject.transform, label, 20, FontStyle.Bold, Color.white, height);
            Stretch(text.rectTransform, 18f, 4f, 18f, 4f);

            return button;
        }

        private static void Stretch(RectTransform rectTransform, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);
        }

        private static void EnsureEventSystem()
        {
            var eventSystem = FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }

            if (eventSystem.GetComponent<BaseInputModule>() != null)
            {
                return;
            }

#if ENABLE_INPUT_SYSTEM
            var inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
#else
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }

        private static Font ResolveMenuFont()
        {
            var font = TryLoadBuiltinFont("LegacyRuntime.ttf") ?? TryLoadBuiltinFont("Arial.ttf");
            if (font != null)
            {
                return font;
            }

            return Font.CreateDynamicFontFromOSFont("Arial", 18);
        }

        private static Font TryLoadBuiltinFont(string path)
        {
            try
            {
                return Resources.GetBuiltinResource<Font>(path);
            }
            catch (System.ArgumentException)
            {
                return null;
            }
        }
    }
}
