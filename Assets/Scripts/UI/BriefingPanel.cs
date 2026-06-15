using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TfgVrEkman.UI
{
    public sealed class BriefingPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text calloutTitleText;
        [SerializeField] private TMP_Text calloutBodyText;
        [SerializeField] private Button continueButton;

        private bool _ready;

        public bool HasReadySignal
        {
            get { return _ready; }
        }

        public void Show()
        {
            _ready = false;
            SetVisible(true);
        }

        public void Hide()
        {
            _ready = false;
            SetVisible(false);
        }

        public void MarkReady()
        {
            _ready = true;
        }

        public void ConsumeReady()
        {
            _ready = false;
        }

        public ContentSnapshot CaptureContent()
        {
            ResolveContentReferences();

            return new ContentSnapshot
            {
                Title = GetText(titleText),
                Description = GetText(descriptionText),
                CalloutTitle = GetText(calloutTitleText),
                CalloutBody = GetText(calloutBodyText),
                Button = GetButtonText()
            };
        }

        public void RestoreContent(ContentSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            SetContent(snapshot.Title, snapshot.Description, snapshot.CalloutTitle, snapshot.CalloutBody, snapshot.Button);
        }

        public void SetLocalizedContent(
            string titleKey,
            string descriptionKey,
            string calloutTitleKey,
            string calloutBodyKey,
            string buttonKey)
        {
            SetContent(
                AppLocalization.T(titleKey),
                AppLocalization.T(descriptionKey),
                AppLocalization.T(calloutTitleKey),
                AppLocalization.T(calloutBodyKey),
                AppLocalization.T(buttonKey));
        }

        private void SetContent(string title, string description, string calloutTitle, string calloutBody, string button)
        {
            ResolveContentReferences();
            SetText(titleText, title);
            SetText(descriptionText, description);
            SetText(calloutTitleText, calloutTitle);
            SetText(calloutBodyText, calloutBody);
            SetButtonText(button);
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

        private void ResolveContentReferences()
        {
            titleText = ResolveText(titleText, "Title");
            descriptionText = ResolveText(descriptionText, "Description");
            calloutTitleText = ResolveText(calloutTitleText, "CalloutTitle");
            calloutBodyText = ResolveText(calloutBodyText, "CalloutBody");
            continueButton = ResolveComponent(continueButton, "Button_Start");
        }

        private TMP_Text ResolveText(TMP_Text current, string childName)
        {
            return current != null ? current : ResolveComponent<TMP_Text>(null, childName);
        }

        private T ResolveComponent<T>(T current, string childName) where T : Component
        {
            if (current != null)
            {
                return current;
            }

            var children = GetComponentsInChildren<T>(true);
            for (var index = 0; index < children.Length; index++)
            {
                if (children[index] != null && children[index].gameObject.name == childName)
                {
                    return children[index];
                }
            }

            return null;
        }

        private static string GetText(TMP_Text text)
        {
            return text != null ? text.text : string.Empty;
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }

        private string GetButtonText()
        {
            var label = continueButton != null ? continueButton.GetComponentInChildren<TMP_Text>(true) : null;
            return GetText(label);
        }

        private void SetButtonText(string value)
        {
            var label = continueButton != null ? continueButton.GetComponentInChildren<TMP_Text>(true) : null;
            SetText(label, value);
        }

        public sealed class ContentSnapshot
        {
            public string Title;
            public string Description;
            public string CalloutTitle;
            public string CalloutBody;
            public string Button;
        }
    }
}
