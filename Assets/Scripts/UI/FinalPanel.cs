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
        [SerializeField] private TMP_Text actionButtonLabel;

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
            Title = AppLocalization.T("final.connection_error");
            Message = message;
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetActionButtonText(AppLocalization.T("ui.button.finish"));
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
            SetActionButtonText(AppLocalization.T("ui.button.finish"));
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
            Title = AppLocalization.T("final.completed");
            ParticipantCode = participantCode ?? string.Empty;
            ParticipantId = participantId ?? string.Empty;
            SessionId = sessionId ?? string.Empty;
            Message = AppLocalization.F(
                "final.summary",
                correctCount,
                totalCount,
                uploadPending ? AppLocalization.T("final.upload_pending") : AppLocalization.T("final.done"),
                !string.IsNullOrEmpty(ParticipantCode) ? AppLocalization.F("final.participant_suffix", ParticipantCode) : string.Empty);
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetVisible(true);
        }

        public void ShowSequenceTransition(string nextSceneName)
        {
            Title = AppLocalization.T("sequence.next_scenario.title");
            Message = string.IsNullOrWhiteSpace(nextSceneName)
                ? AppLocalization.T("sequence.next_scenario.message_generic")
                : AppLocalization.F("sequence.next_scenario.message", nextSceneName);
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetActionButtonText(AppLocalization.T("sequence.next_scenario.button"));
            SetVisible(true);
        }

        public void ShowFinalQuestionnaireTransition()
        {
            Title = AppLocalization.T("sequence.final_form.title");
            Message = AppLocalization.T("sequence.final_form.message");
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetActionButtonText(AppLocalization.T("sequence.final_form.button"));
            SetVisible(true);
        }

        public void ShowCompletionMessage(string title, string message)
        {
            Title = title;
            Message = message;
            ParticipantCode = string.Empty;
            ParticipantId = string.Empty;
            SessionId = string.Empty;
            _retryRequested = false;
            _newSessionRequested = false;
            RefreshLabels();
            SetActionButtonText(AppLocalization.T("ui.button.finish"));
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
            CopyToClipboard(ParticipantCode, AppLocalization.T("clipboard.participant_code"));
        }

        public void CopyParticipantIdToClipboard()
        {
            CopyToClipboard(ParticipantId, AppLocalization.T("clipboard.participant_id"));
        }

        public void CopySessionIdToClipboard()
        {
            CopyToClipboard(SessionId, AppLocalization.T("clipboard.session_id"));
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
                Debug.LogWarning("[FinalPanel] " + AppLocalization.F("clipboard.empty", label));
                return;
            }

            GUIUtility.systemCopyBuffer = value;

            if (clipboardStatusLabel != null)
            {
                clipboardStatusLabel.text = AppLocalization.T("clipboard.copied");
            }

            Debug.Log("[FinalPanel] " + AppLocalization.T("clipboard.copied") + " " + label + ": " + value);
        }

        private void ResolveLabels()
        {
            if (titleLabel != null && messageLabel != null && actionButtonLabel != null)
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
                    continue;
                }

                if (actionButtonLabel == null &&
                    (name.Contains("button") || name.Contains("finish") || name.Contains("continue")))
                {
                    actionButtonLabel = label;
                }
            }
        }

        private void SetActionButtonText(string text)
        {
            ResolveLabels();
            if (actionButtonLabel != null)
            {
                actionButtonLabel.text = text ?? string.Empty;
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
