using System.Collections.Generic;
using TfgVrEkman.Tracking;
using UnityEngine;

namespace TfgVrEkman
{
    /// <summary>TODO(Meta Face Tracking): substituir valors reals d’AU o blendshapes.</summary>
    public class FaceTrackingProvider : MonoBehaviour, IFaceTrackingProvider
    {
        [SerializeField] private bool useMockValues = true;

        private bool _trialActive;

        public void BeginTrial()
        {
            _trialActive = true;
        }

        public Dictionary<string, float> EndTrial()
        {
            _trialActive = false;
            return CaptureSnapshot();
        }

        public Dictionary<string, float> CaptureSnapshot()
        {
            if (useMockValues || !_trialActive)
            {
                return new Dictionary<string, float>
                {
                    ["AU6"] = 0f,
                    ["AU12"] = 0f,
                    ["AU1"] = 0f
                };
            }

            return new Dictionary<string, float>();
        }
    }
}
