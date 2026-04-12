using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class BriefingPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;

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
