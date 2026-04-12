using TfgVrEkman;
using UnityEngine;
using UnityEngine.Serialization;

namespace TfgVrEkman.UI
{
    public sealed class QuestionnairePanel : MonoBehaviour
    {
        public const int MinScaleValue = 1;
        public const int MaxScaleValue = 5;
        public const int DefaultScaleValue = 3;
        public const string DefaultEmotionValue = "neutre";

        [FormerlySerializedAs("activacio")]
        [SerializeField] private int arousal = DefaultScaleValue;
        [FormerlySerializedAs("valencia")]
        [SerializeField] private int valence = DefaultScaleValue;
        [FormerlySerializedAs("emocioDominant")]
        [SerializeField] private string dominantEmotion = DefaultEmotionValue;
        [FormerlySerializedAs("cansament")]
        [SerializeField] private int fatigue = DefaultScaleValue;
        [FormerlySerializedAs("notesLliures")]
        [SerializeField] private string freeNotes = string.Empty;

        private bool _confirmed;

        public bool HasConfirmed
        {
            get { return _confirmed; }
        }

        public int Arousal
        {
            get { return arousal; }
        }

        public int Valence
        {
            get { return valence; }
        }

        public string DominantEmotion
        {
            get { return dominantEmotion; }
        }

        public int Fatigue
        {
            get { return fatigue; }
        }

        public string FreeNotes
        {
            get { return freeNotes; }
        }

        public void ResetConfirmation()
        {
            _confirmed = false;
        }

        public void Confirm()
        {
            _confirmed = true;
        }

        public QuestionnaireRequest ConsumeSubmission()
        {
            _confirmed = false;
            return BuildRequest();
        }

        public QuestionnaireRequest BuildRequest()
        {
            return new QuestionnaireRequest
            {
                activacio = Mathf.Clamp(arousal, MinScaleValue, MaxScaleValue),
                valencia = Mathf.Clamp(valence, MinScaleValue, MaxScaleValue),
                emocio_dominant = string.IsNullOrWhiteSpace(dominantEmotion) ? DefaultEmotionValue : dominantEmotion,
                cansament = Mathf.Clamp(fatigue, MinScaleValue, MaxScaleValue),
                notes_lliures = freeNotes ?? string.Empty
            };
        }

        public void SetArousal(int value)
        {
            arousal = Mathf.Clamp(value, MinScaleValue, MaxScaleValue);
        }

        public void SetValence(int value)
        {
            valence = Mathf.Clamp(value, MinScaleValue, MaxScaleValue);
        }

        public void SetDominantEmotion(string value)
        {
            dominantEmotion = string.IsNullOrWhiteSpace(value) ? DefaultEmotionValue : value;
        }

        public void SetFatigue(int value)
        {
            fatigue = Mathf.Clamp(value, MinScaleValue, MaxScaleValue);
        }

        public void SetFreeNotes(string value)
        {
            freeNotes = value ?? string.Empty;
        }
    }
}
