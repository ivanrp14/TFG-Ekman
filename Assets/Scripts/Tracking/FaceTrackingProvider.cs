using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman
{
    /// <summary>
    /// Captures facial metrics per trial. Returns neutral values until Meta face tracking is connected.
    /// </summary>
    public class FaceTrackingProvider : MonoBehaviour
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

