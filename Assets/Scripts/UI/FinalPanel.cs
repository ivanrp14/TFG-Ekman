using TMPro;
using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class FinalPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private TMP_Text participantCodeLabel;
        [SerializeField] private TMP_Text participantIdLabel;
        [SerializeField] private TMP_Text sessionIdLabel;
        [SerializeField] private TMP_Text clipboardStatusLabel;

        private bool _retryRequested;
        private bool _newSessionRequested;

        public string Title { get; private set; }
        public string Message { get; private set; }
        public string ParticipantCode { get; private set; }
        public string ParticipantId { get; private set; }
        public string SessionId { get; private set; }

        public bool HasRetryRequest
        {
            get { return _retryRequested; }
        }

        public bool HasNewSessionRequest
        {
            get { return _newSessionRequested; }
        }

        public void ShowConnectionError(string message)
        {
            Title = "Error de connexió";
            Message = message;
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetVisible(true);
        }

        public void ShowBlockingError(string title, string message)
        {
            Title = title;
            Message = message;
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetVisible(true);
        }

        public void ShowSummary(int correctCount, int totalCount, bool uploadPending)
        {
            ShowSummary(correctCount, totalCount, uploadPending, string.Empty, string.Empty, string.Empty);
        }

        public void ShowSummary(
            int correctCount,
            int totalCount,
            bool uploadPending,
            string participantCode,
            string participantId,
            string sessionId)
        {
            Title = "Sessió completada";
            ParticipantCode = participantCode ?? string.Empty;
            ParticipantId = participantId ?? string.Empty;
            SessionId = sessionId ?? string.Empty;
            Message = correctCount + "/" + totalCount + " imatges identificades" +
                      (uploadPending ? ". Pujada local pendent." : ".") +
                      (!string.IsNullOrEmpty(ParticipantCode) ? " Codi del participant: " + ParticipantCode + "." : string.Empty);
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetVisible(true);
        }

        public void Hide()
        {
            _retryRequested = false;
            _newSessionRequested = false;
            SetVisible(false);
        }

        public void RequestRetry()
        {
            _retryRequested = true;
        }

        public void RequestNewSession()
        {
            _newSessionRequested = true;
        }

        public void CopyParticipantCodeToClipboard()
        {
            CopyToClipboard(ParticipantCode, "codi del participant");
        }

        public void CopyParticipantIdToClipboard()
        {
            CopyToClipboard(ParticipantId, "id del participant");
        }

        public void CopySessionIdToClipboard()
        {
            CopyToClipboard(SessionId, "id de la sessió");
        }

        public void ConsumeRetry()
        {
            _retryRequested = false;
        }

        public void ConsumeNewSession()
        {
            _newSessionRequested = false;
        }

        private void RefreshLabels()
        {
            ResolveLabels();

            if (titleLabel != null)
            {
                titleLabel.text = Title ?? string.Empty;
            }

            if (messageLabel != null)
            {
                messageLabel.text = Message ?? string.Empty;
            }

            if (participantCodeLabel != null)
            {
                participantCodeLabel.text = ParticipantCode ?? string.Empty;
            }

            if (participantIdLabel != null)
            {
                participantIdLabel.text = ParticipantId ?? string.Empty;
            }

            if (sessionIdLabel != null)
            {
                sessionIdLabel.text = SessionId ?? string.Empty;
            }

            if (clipboardStatusLabel != null)
            {
                clipboardStatusLabel.text = string.Empty;
            }
        }

        private void CopyToClipboard(string value, string label)
        {
            if (string.IsNullOrEmpty(value))
            {
                Debug.LogWarning("[FinalPanel] No hi ha res per copiar per a " + label + ".");
                return;
            }

            GUIUtility.systemCopyBuffer = value;

            if (clipboardStatusLabel != null)
            {
                clipboardStatusLabel.text = "Copiat";
            }

            Debug.Log("[FinalPanel] Copiat " + label + ": " + value);
        }

        private void ResolveLabels()
        {
            if (titleLabel != null && messageLabel != null)
            {
                return;
            }

            var labels = GetComponentsInChildren<TMP_Text>(true);
            for (var i = 0; i < labels.Length; i++)
            {
                var label = labels[i];
                if (label == null)
                {
                    continue;
                }

                var name = label.gameObject.name.ToLowerInvariant();
                if (titleLabel == null && name.Contains("title"))
                {
                    titleLabel = label;
                    continue;
                }

                if (messageLabel == null && (name.Contains("subtitle") || name.Contains("message")))
                {
                    messageLabel = label;
                }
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
}
