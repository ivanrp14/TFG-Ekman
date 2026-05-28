using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TfgEkman.UI
{
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(Image))]
    public sealed class SelectableOptionButton : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Button button;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Outline outline;

        [Header("Data")]
        [SerializeField] private string value;
        [SerializeField] private int numericValue;
        [SerializeField] private bool selectedUsesDarkFill;

        [Header("Palette")]
        [SerializeField] private Color normalBackground = Color.white;
        [SerializeField] private Color normalBorder = new Color32(16, 42, 86, 255);
        [SerializeField] private Color normalText = new Color32(16, 42, 86, 255);
        [SerializeField] private Color selectedLightBackground = new Color32(16, 42, 86, 255);
        [SerializeField] private Color selectedDarkBackground = new Color32(16, 42, 86, 255);
        [SerializeField] private Color selectedBorder = new Color32(16, 42, 86, 255);
        [SerializeField] private Color selectedLightText = Color.white;
        [SerializeField] private Color selectedDarkText = Color.white;

        private bool isSelected;
        private Action<SelectableOptionButton> clickCallback;

        public string Value => value;
        public int NumericValue => numericValue;
        public bool IsSelected => isSelected;

        private void Awake()
        {
            ResolveReferences();
            RegisterClickHandler();
            ApplyVisualState();
        }

        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(HandleClick);
            }
        }

        public void Initialize(
            string optionValue,
            int optionNumber,
            bool useDarkSelectedFill,
            TMP_Text optionLabel,
            Action<SelectableOptionButton> onClicked)
        {
            ResolveReferences();
            value = optionValue;
            numericValue = optionNumber;
            selectedUsesDarkFill = useDarkSelectedFill;
            label = optionLabel != null ? optionLabel : label;
            clickCallback = onClicked;
            RegisterClickHandler();
            SetSelected(false);
        }

        public void SetPalette(
            Color normalBg,
            Color normalBorderColor,
            Color normalTextColor,
            Color selectedLightBg,
            Color selectedDarkBg,
            Color selectedBorderColor,
            Color selectedLightTextColor,
            Color selectedDarkTextColor)
        {
            normalBackground = normalBg;
            normalBorder = normalBorderColor;
            normalText = normalTextColor;
            selectedLightBackground = selectedLightBg;
            selectedDarkBackground = selectedDarkBg;
            selectedBorder = selectedBorderColor;
            selectedLightText = selectedLightTextColor;
            selectedDarkText = selectedDarkTextColor;
            ApplyVisualState();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplyVisualState();
        }

        public void SetInteractable(bool interactable)
        {
            ResolveReferences();
            button.interactable = interactable;
        }

        private void ResolveReferences()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (backgroundImage == null)
            {
                backgroundImage = GetComponent<Image>();
            }

            if (outline == null)
            {
                outline = GetComponent<Outline>();
            }

            if (label == null)
            {
                label = GetComponentInChildren<TMP_Text>(true);
            }
        }

        private void RegisterClickHandler()
        {
            if (button == null)
            {
                return;
            }

            button.onClick.RemoveListener(HandleClick);
            button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            clickCallback?.Invoke(this);
        }

        private void ApplyVisualState()
        {
            ResolveReferences();

            if (backgroundImage != null)
            {
                backgroundImage.color = isSelected
                    ? selectedUsesDarkFill ? selectedDarkBackground : selectedLightBackground
                    : normalBackground;
            }

            if (outline != null)
            {
                outline.effectColor = isSelected ? selectedBorder : normalBorder;
            }

            if (label != null)
            {
                label.color = isSelected
                    ? selectedUsesDarkFill ? selectedDarkText : selectedLightText
                    : normalText;
            }
        }
    }
}
