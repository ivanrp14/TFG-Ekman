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
