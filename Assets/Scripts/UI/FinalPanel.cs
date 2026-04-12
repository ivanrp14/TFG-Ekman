using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class FinalPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;

        private bool _retryRequested;
        private bool _newSessionRequested;

        public string Title { get; private set; }
        public string Message { get; private set; }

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
            Title = "Connection error";
            Message = message;
            _retryRequested = false;
            _newSessionRequested = false;
            SetVisible(true);
        }

        public void ShowBlockingError(string title, string message)
        {
            Title = title;
            Message = message;
            _retryRequested = false;
            _newSessionRequested = false;
            SetVisible(true);
        }

        public void ShowSummary(int correctCount, int totalCount, bool uploadPending)
        {
            Title = "Session completed";
            Message = correctCount + "/" + totalCount + " images identified" + (uploadPending ? ". Local upload pending." : ".");
            _retryRequested = false;
            _newSessionRequested = false;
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

        public void ConsumeRetry()
        {
            _retryRequested = false;
        }

        public void ConsumeNewSession()
        {
            _newSessionRequested = false;
        }

        private void SetVisible(bool visible)
        {
            if (root != null)
            {
                root.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }
    }
}
