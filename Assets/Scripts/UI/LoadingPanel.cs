using TMPro;
using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class LoadingPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private string defaultMessage = "Carregant...";
        [SerializeField] private bool hideOnAwake = true;

        private bool _showRequested;

        private void Awake()
        {
            if (hideOnAwake && !_showRequested && gameObject.activeSelf)
            {
                SetVisible(false);
            }
        }

        public void Show(string message = null)
        {
            _showRequested = true;
            ResolveMessageLabel();

            if (messageLabel != null)
            {
                messageLabel.text = string.IsNullOrWhiteSpace(message) ? defaultMessage : message;
            }

            SetVisible(true);
        }

        public void Hide()
        {
            _showRequested = false;
            SetVisible(false);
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

        private void ResolveMessageLabel()
        {
            if (messageLabel != null)
            {
                return;
            }

            messageLabel = GetComponentInChildren<TMP_Text>(true);
        }
    }
}
