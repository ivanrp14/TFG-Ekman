using UnityEngine;

namespace TfgVrEkman.UI
{
    public sealed class RegisterPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private bool overwriteCodeOnPrepare = true;
        [SerializeField] private string participantCode = "P001";
        [SerializeField] private int age = 18;
        [SerializeField] private string origin = string.Empty;
        [SerializeField] private string vrExperience = "cap";
        [SerializeField] private string gender = "na";
        [SerializeField] private int vrHours;

        private bool _submitted;

        public bool HasSubmission
        {
            get { return _submitted; }
        }

        public void Show(int suggestedSequence)
        {
            if (overwriteCodeOnPrepare || string.IsNullOrEmpty(participantCode))
            {
                participantCode = "P" + suggestedSequence.ToString("000");
            }

            _submitted = false;
            SetVisible(true);
        }

        public void Hide()
        {
            _submitted = false;
            SetVisible(false);
        }

        public void Submit()
        {
            _submitted = !string.IsNullOrWhiteSpace(participantCode) && age > 0;
            Debug.Log("Submited participant: " + participantCode);
            
        }

        public ParticipantRequest ConsumeSubmission()
        {
            _submitted = false;
            return new ParticipantRequest
            {
                codi = participantCode,
                edat = age,
                origen = origin,
                exp_vr = vrExperience,
                genere = gender,
                exp_vr_hores = vrHours
            };
        }

        public void SetParticipantCode(string value)
        {
            participantCode = value;
        }

        public void SetAge(string value)
        {
            if (int.TryParse(value, out var parsedAge))
            {
                age = parsedAge;
            }
        }

        public void SetAge(int value)
        {
            age = value;
        }

        public void SetOrigin(string value)
        {
            origin = value;
        }

        public void SetVrExperience(string value)
        {
            vrExperience = value;
        }

        public void SetGender(string value)
        {
            gender = value;
        }

        public void SetVrHours(string value)
        {
            if (int.TryParse(value, out var parsedHours))
            {
                vrHours = parsedHours;
            }
        }

        public void SetVrHours(int value)
        {
            vrHours = value;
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
