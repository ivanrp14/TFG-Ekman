using UnityEngine;

namespace TfgVrEkman.UI
{
    public class EmotionResponsePanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Renderer wallRenderer;
        [SerializeField] private string[] emotions =
        {
            "alegria",
            "tristesa",
            "ira",
            "fastig",
            "por",
            "sorpresa"
        };
        [SerializeField] private float dwellSeconds = 0.8f;

        private float _trialStartedAt;
        private bool _confirmed;

        public string SelectedEmotion { get; private set; } = string.Empty;
        public int LastReactionTimeMs { get; private set; }

        public bool HasConfirmedResponse
        {
            get { return _confirmed; }
        }

        public float DwellSeconds
        {
            get { return dwellSeconds; }
        }

        public void Show()
        {
            SetVisible(true);
        }

        public void Hide()
        {
            _confirmed = false;
            SetVisible(false);
        }

        public void ShowBlackScreen()
        {
            if (wallRenderer != null)
            {
                wallRenderer.material.mainTexture = null;
            }
        }

        public void BeginTrial(ImageData image, Texture2D texture)
        {
            _confirmed = false;
            SelectedEmotion = string.Empty;
            LastReactionTimeMs = 0;
            _trialStartedAt = Time.realtimeSinceStartup;
            SetVisible(true);

            if (wallRenderer != null)
            {
                wallRenderer.material.mainTexture = texture;
            }
        }

        public void ConfirmEmotion(string emotion)
        {
            if (!IsAllowedEmotion(emotion))
            {
                return;
            }

            SelectedEmotion = emotion;
            LastReactionTimeMs = Mathf.RoundToInt((Time.realtimeSinceStartup - _trialStartedAt) * 1000f);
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
