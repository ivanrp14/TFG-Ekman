using UnityEngine;

namespace TfgEkman.UI
{
    public sealed class UIScreenStepBinder : MonoBehaviour
    {
        [SerializeField] private UIExperimentManager manager;
        [SerializeField] private int stepIndex;

        public void Configure(UIExperimentManager owner, int index)
        {
            manager = owner;
            stepIndex = index;
        }

        private void OnEnable()
        {
            if (manager == null)
            {
                manager = GetComponentInParent<UIExperimentManager>(true);
            }

            manager?.SetVisualStep(stepIndex);
        }
    }
}
