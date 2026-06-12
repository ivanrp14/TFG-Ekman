using TMPro;
using TfgVrEkman;
using TfgVrEkman.Api;
using TfgVrEkman.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TfgEkman.UI.Editor
{
    public static class MenuSceneBuilderEditor
    {
        private const string MenuScenePath = "Assets/Scenes/MenuScene.unity";

        private static readonly Color BackgroundColor = Hex("#F4F6FA");
        private static readonly Color CardColor = Hex("#FFFFFF");
        private static readonly Color Navy = Hex("#102A56");
        private static readonly Color NavyDark = Hex("#071A36");
        private static readonly Color Green = Hex("#116354");
        private static readonly Color Disabled = Hex("#768091");
        private static readonly Color MainText = Hex("#0E1B33");
        private static readonly Color SecondaryText = Hex("#26354D");
        private static readonly Color Border = Hex("#DCE3EC");
        private static readonly Color LightFill = Hex("#F2F6FC");
        private static readonly Color White = Hex("#FFFFFF");

        [MenuItem("TFG Ekman/UI/Rebuild MenuScene UI")]
        public static void RebuildMenuScene()
        {
            Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
            RebuildOpenScene(scene);
        }

        public static void RebuildMenuSceneFromBatch()
        {
            RebuildMenuScene();
        }

        private static void RebuildOpenScene(Scene scene)
        {
            TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Instrument_Serif/InstrumentSerif-Regular SDF.asset");
            TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Source_Sans_3/SourceSans3-VariableFont_wght SDF.asset");
            Sprite roundedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/VRTemplateAssets/Sprites/UI/Round Radius 10.png");
            AppConfig config = AssetDatabase.LoadAssetAtPath<AppConfig>("Assets/Data/SO/ui.asset");

            ClearGeneratedUi(scene);
            MainMenuController controller = FindOrCreateController();
            ApiClient apiClient = EnsureComponent<ApiClient>(controller.gameObject);
            ScenarioOrderService scenarioOrderService = EnsureComponent<ScenarioOrderService>(controller.gameObject);

            Canvas canvas = CreateCanvas();
            Image background = CreateImage("Background", canvas.transform, BackgroundColor, null, false);
            Stretch(background.rectTransform);

            Image card = CreateImage("MainCard", background.transform, CardColor, roundedSprite, false);
            SetAnchored(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1100f, 930f), Vector2.zero);
            Shadow cardShadow = card.gameObject.AddComponent<Shadow>();
            cardShadow.effectColor = new Color(0.03f, 0.1f, 0.21f, 0.12f);
            cardShadow.effectDistance = new Vector2(0f, -10f);

            VerticalLayoutGroup cardLayout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cardLayout.padding = new RectOffset(64, 64, 44, 44);
            cardLayout.spacing = 12f;
            cardLayout.childAlignment = TextAnchor.UpperCenter;
            cardLayout.childControlWidth = true;
            cardLayout.childForceExpandWidth = true;
            cardLayout.childForceExpandHeight = false;

            TMP_Text titleLabel = CreateText("Title", card.transform, AppLocalization.T("menu.title"), 56f, Navy, titleFont, TextAlignmentOptions.Center, FontStyles.Normal, 76f);
            TMP_Text participantLabel = CreateText("Participant", card.transform, AppLocalization.T("menu.participant.pending"), 23f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal, 32f);

            TMP_InputField participantCodeInput;
            TMP_Text codeStatusLabel;
            Button validateCodeButton;
            BuildCodeEntry(card.transform, bodyFont, roundedSprite, out participantCodeInput, out codeStatusLabel, out validateCodeButton);

            Button[] languageButtons = BuildLanguageSelector(card.transform, bodyFont, roundedSprite);
            TMP_Text statusLabel = CreateText("Status", card.transform, AppLocalization.T("menu.code.required"), 25f, MainText, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold, 74f);
            Button[] sceneButtons = BuildSceneButtons(card.transform, bodyFont, roundedSprite);

            RectTransform actionRow = CreateRectTransform("Actions", card.transform);
            HorizontalLayoutGroup actionLayout = actionRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            actionLayout.spacing = 12f;
            actionLayout.childAlignment = TextAnchor.MiddleCenter;
            actionLayout.childControlWidth = true;
            actionLayout.childForceExpandWidth = true;
            actionLayout.childControlHeight = true;
            actionLayout.childForceExpandHeight = false;
            LayoutElement actionElement = actionRow.gameObject.AddComponent<LayoutElement>();
            actionElement.preferredHeight = 62f;
            actionElement.minHeight = 62f;

            Button continueButton = CreateButton("Continue", actionRow, AppLocalization.T("menu.continue"), Navy, White, bodyFont, roundedSprite, 60f, true);
            Button downloadButton = CreateButton("Download", actionRow, AppLocalization.T("menu.download"), Green, White, bodyFont, roundedSprite, 60f, true);
            Button resetButton = CreateButton("Reset", card.transform, AppLocalization.T("menu.reset"), Disabled, White, bodyFont, roundedSprite, 52f, true);

            EnsureEventSystem();

            SerializedObject serializedController = new SerializedObject(controller);
            Assign(serializedController, "config", config);
            Assign(serializedController, "apiClient", apiClient);
            Assign(serializedController, "scenarioOrderService", scenarioOrderService);
            Assign(serializedController, "menuCanvas", canvas);
            Assign(serializedController, "titleLabel", titleLabel);
            Assign(serializedController, "participantLabel", participantLabel);
            Assign(serializedController, "participantCodeInput", participantCodeInput);
            Assign(serializedController, "codeStatusLabel", codeStatusLabel);
            Assign(serializedController, "validateCodeButton", validateCodeButton);
            AssignArray(serializedController, "languageButtons", languageButtons);
            Assign(serializedController, "statusLabel", statusLabel);
            AssignArray(serializedController, "sceneButtons", sceneButtons);
            Assign(serializedController, "continueButton", continueButton);
            Assign(serializedController, "downloadButton", downloadButton);
            Assign(serializedController, "resetButton", resetButton);
            Assign(serializedController, "titleFont", titleFont);
            Assign(serializedController, "bodyFont", bodyFont);
            Assign(serializedController, "roundedSprite", roundedSprite);
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedApiClient = new SerializedObject(apiClient);
            Assign(serializedApiClient, "config", config);
            serializedApiClient.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject serializedScenarioOrder = new SerializedObject(scenarioOrderService);
            Assign(serializedScenarioOrder, "apiClient", apiClient);
            serializedScenarioOrder.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(apiClient);
            EditorUtility.SetDirty(scenarioOrderService);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("MenuScene UI rebuilt and saved.");
        }

        private static void BuildCodeEntry(
            Transform parent,
            TMP_FontAsset bodyFont,
            Sprite roundedSprite,
            out TMP_InputField participantCodeInput,
            out TMP_Text codeStatusLabel,
            out Button validateCodeButton)
        {
            RectTransform group = CreateRectTransform("ParticipantCodeEntry", parent);
            VerticalLayoutGroup groupLayout = group.gameObject.AddComponent<VerticalLayoutGroup>();
            groupLayout.spacing = 8f;
            groupLayout.childAlignment = TextAnchor.MiddleCenter;
            groupLayout.childControlWidth = true;
            groupLayout.childForceExpandWidth = true;
            groupLayout.childControlHeight = true;
            groupLayout.childForceExpandHeight = false;
            LayoutElement groupElement = group.gameObject.AddComponent<LayoutElement>();
            groupElement.preferredHeight = 98f;
            groupElement.minHeight = 98f;

            RectTransform row = CreateRectTransform("ParticipantCodeRow", group);
            HorizontalLayoutGroup rowLayout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12f;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;
            rowLayout.childForceExpandWidth = false;
            rowLayout.childControlHeight = true;
            rowLayout.childForceExpandHeight = false;
            LayoutElement rowElement = row.gameObject.AddComponent<LayoutElement>();
            rowElement.preferredHeight = 54f;
            rowElement.minHeight = 54f;

            participantCodeInput = CreateInputField("ParticipantCodeInput", row, AppLocalization.T("menu.code.placeholder"), bodyFont, roundedSprite);
            validateCodeButton = CreateButton("ValidateParticipantCode", row, AppLocalization.T("menu.code.validate"), Navy, White, bodyFont, roundedSprite, 54f, true);
            LayoutElement validateElement = validateCodeButton.GetComponent<LayoutElement>();
            validateElement.preferredWidth = 228f;
            validateElement.minWidth = 228f;

            codeStatusLabel = CreateText("ParticipantCodeStatus", group, string.Empty, 18f, SecondaryText, bodyFont, TextAlignmentOptions.Center, FontStyles.Normal, 28f);
        }

        private static Button[] BuildLanguageSelector(Transform parent, TMP_FontAsset bodyFont, Sprite roundedSprite)
        {
            RectTransform row = CreateRectTransform("LanguageSelector", parent);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            LayoutElement rowElement = row.gameObject.AddComponent<LayoutElement>();
            rowElement.preferredHeight = 46f;
            rowElement.minHeight = 46f;

            return new[]
            {
                CreateButton("Language_English", row, AppLocalization.LanguageLabel(AppLanguage.English), Disabled, White, bodyFont, roundedSprite, 44f, false),
                CreateButton("Language_Spanish", row, AppLocalization.LanguageLabel(AppLanguage.Spanish), Disabled, White, bodyFont, roundedSprite, 44f, false),
                CreateButton("Language_Catalan", row, AppLocalization.LanguageLabel(AppLanguage.Catalan), Navy, White, bodyFont, roundedSprite, 44f, false)
            };
        }

        private static Button[] BuildSceneButtons(Transform parent, TMP_FontAsset bodyFont, Sprite roundedSprite)
        {
            RectTransform group = CreateRectTransform("SceneButtons", parent);
            VerticalLayoutGroup layout = group.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childForceExpandWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            LayoutElement groupElement = group.gameObject.AddComponent<LayoutElement>();
            groupElement.preferredHeight = 276f;
            groupElement.minHeight = 276f;

            return new[]
            {
                CreateButton("Scene_UIScene", group, AppLocalization.F("menu.scene.pending", 1, AppLocalization.T("scene.ui")), Navy, White, bodyFont, roundedSprite, 54f, true),
                CreateButton("Scene_MuseumScene", group, AppLocalization.F("menu.scene.pending", 2, AppLocalization.T("scene.museum")), Navy, White, bodyFont, roundedSprite, 54f, true),
                CreateButton("Scene_DangerScene", group, AppLocalization.F("menu.scene.pending", 3, AppLocalization.T("scene.tension")), Navy, White, bodyFont, roundedSprite, 54f, true),
                CreateButton("Scene_ForestScene", group, AppLocalization.F("menu.scene.pending", 4, AppLocalization.T("scene.relaxed")), Navy, White, bodyFont, roundedSprite, 54f, true)
            };
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, TMP_FontAsset bodyFont, Sprite roundedSprite)
        {
            Image inputImage = CreateImage(name, parent, White, roundedSprite, true);
            Outline outline = inputImage.gameObject.AddComponent<Outline>();
            outline.effectColor = Border;
            outline.effectDistance = new Vector2(1f, -1f);

            LayoutElement layout = inputImage.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 54f;
            layout.minHeight = 54f;
            layout.flexibleWidth = 1f;

            TMP_InputField input = inputImage.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = inputImage;
            input.characterLimit = 32;

            RectTransform textArea = CreateRectTransform("Text Area", inputImage.transform);
            Stretch(textArea, 18f, 6f, 18f, 6f);
            input.textViewport = textArea;

            TMP_Text text = CreateText("Text", textArea, string.Empty, 23f, MainText, bodyFont, TextAlignmentOptions.MidlineLeft, FontStyles.Normal, 42f);
            Stretch(text.rectTransform);
            input.textComponent = text;

            TMP_Text placeholderLabel = CreateText("Placeholder", textArea, placeholder, 23f, SecondaryText, bodyFont, TextAlignmentOptions.MidlineLeft, FontStyles.Italic, 42f);
            Stretch(placeholderLabel.rectTransform);
            input.placeholder = placeholderLabel;

            return input;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color background,
            Color textColor,
            TMP_FontAsset bodyFont,
            Sprite roundedSprite,
            float height,
            bool primary)
        {
            Image image = CreateImage(name, parent, background, roundedSprite, true);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            LayoutElement layout = image.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;

            ColorBlock colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = primary ? NavyDark : LightFill;
            colors.pressedColor = primary ? NavyDark : Border;
            colors.selectedColor = background;
            colors.disabledColor = new Color(background.r, background.g, background.b, primary ? 0.35f : 0.65f);
            button.colors = colors;

            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = primary ? new Color(0f, 0f, 0f, 0f) : Border;
            outline.effectDistance = new Vector2(1f, -1f);

            if (primary)
            {
                Shadow shadow = image.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.03f, 0.1f, 0.21f, 0.14f);
                shadow.effectDistance = new Vector2(0f, -3f);
            }

            TMP_Text text = CreateText("Label", image.transform, label, 22f, textColor, bodyFont, TextAlignmentOptions.Center, FontStyles.Bold, height);
            Stretch(text.rectTransform, 20f, 8f, 20f, 8f);
            ConfigureButtonLabel(text, bodyFont, textColor);

            LeanUIButtonAnimator animator = image.gameObject.AddComponent<LeanUIButtonAnimator>();
            animator.ConfigureMotion(1.02f, 0.97f, 0f, 0f, 0.08f);
            return button;
        }

        private static void ConfigureButtonLabel(TMP_Text label, TMP_FontAsset font, Color textColor)
        {
            if (label == null)
            {
                return;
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
            label.color = textColor;

            if (font != null)
            {
                label.font = font;
            }
        }

        private static TMP_Text CreateText(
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
            RectTransform rectTransform = CreateRectTransform(name, parent);
            TextMeshProUGUI label = rectTransform.gameObject.AddComponent<TextMeshProUGUI>();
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

            LayoutElement layout = rectTransform.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            return label;
        }

        private static Image CreateImage(string name, Transform parent, Color color, Sprite sprite, bool raycastTarget)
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

        private static RectTransform CreateRectTransform(string name, Transform parent)
        {
            GameObject target = new GameObject(name, typeof(RectTransform));
            target.transform.SetParent(parent, false);
            return target.GetComponent<RectTransform>();
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new GameObject("MenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private static MainMenuController FindOrCreateController()
        {
            MainMenuController controller = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (controller != null)
            {
                controller.gameObject.name = "MenuController";
                controller.gameObject.SetActive(true);
                return controller;
            }

            GameObject controllerObject = new GameObject("MenuController");
            return controllerObject.AddComponent<MainMenuController>();
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (eventSystem == null)
            {
                eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
            }

            eventSystem.gameObject.SetActive(true);

#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            if (inputModule.actionsAsset == null)
            {
                inputModule.AssignDefaultActions();
            }

            inputModule.enabled = true;

            StandaloneInputModule standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (standaloneModule != null)
            {
                standaloneModule.enabled = false;
            }
#else
            StandaloneInputModule standaloneModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (standaloneModule == null)
            {
                standaloneModule = eventSystem.gameObject.AddComponent<StandaloneInputModule>();
            }

            standaloneModule.enabled = true;
#endif
        }

        private static void ClearGeneratedUi(Scene scene)
        {
            string[] names =
            {
                "MenuCanvas",
                "Background",
                "MainCard",
                "EventSystem"
            };

            GameObject[] sceneObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int objectIndex = 0; objectIndex < sceneObjects.Length; objectIndex++)
            {
                GameObject sceneObject = sceneObjects[objectIndex];
                if (sceneObject == null || sceneObject.scene != scene)
                {
                    continue;
                }

                for (int nameIndex = 0; nameIndex < names.Length; nameIndex++)
                {
                    if (sceneObject.name == names[nameIndex])
                    {
                        Object.DestroyImmediate(sceneObject);
                        break;
                    }
                }
            }
        }

        private static void Assign(SerializedObject serializedObject, string propertyName, Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }

        private static void AssignArray(SerializedObject serializedObject, string propertyName, Object[] values)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                return;
            }

            property.arraySize = values != null ? values.Length : 0;
            for (int index = 0; index < property.arraySize; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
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

        private static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out Color color) ? color : Color.white;
        }
    }
}
