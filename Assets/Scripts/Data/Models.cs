using System;
using System.Collections.Generic;

namespace TfgVrEkman
{
    public enum SessionPhase
    {
        Connection,
        Registration,
        Briefing,
        SessionCreation,
        Questionnaire,
        Experiment,
        Upload,
        Final,
        Error
    }

    [Serializable]
    public class ParticipantRequest
    {
        public string codi;
        public int edat;
        public string genere;
        public string origen;
        public string exp_vr;
        public int exp_vr_hores;
    }

    [Serializable]
    public class ParticipantResponse
    {
        public string id;
        public string participant_id;
        public string codi;

        public string ParticipantId
        {
            get { return !string.IsNullOrEmpty(participant_id) ? participant_id : id; }
        }
    }

    [Serializable]
    public class SessionRequest
    {
        public string participant_id;
        public string scenario;
        public string notes;
    }

    [Serializable]
    public class ImageData
    {
        public string imatge_id;
        public string emocio;
        public string url;
        public int ordre;
    }

    [Serializable]
    public class SessionResponse
    {
        public string session_id;
        public string scenario;
        public string escenari;
        public ImageData[] ordre_imatges;
        public ImageData[] imatges;

        public ImageData[] OrderedImages
        {
            get
            {
                if (ordre_imatges != null && ordre_imatges.Length > 0)
                {
                    return ordre_imatges;
                }

                return imatges ?? Array.Empty<ImageData>();
            }
        }
    }

    [Serializable]
    public class QuestionnaireRequest
    {
        public string questionnaire_id = string.Empty;
        public string questionnaire_version = string.Empty;
        public string comentari = string.Empty;
        public List<QuestionnaireAnswer> answers = new List<QuestionnaireAnswer>();
    }

    [Serializable]
    public class QuestionnaireAnswer
    {
        public string question_id;
        public string key;
        public string field;
        public string value;
        public int numeric_value;
        public int temps_reaccio_ms;
        public int ordre;
    }

    [Serializable]
    public class QuestionnaireDefinitionResponse
    {
        public string questionnaire_id;
        public string id;
        public string title;
        public string titol;
        public string version;
        public QuestionnaireDefinitionQuestion[] questions;
        public QuestionnaireDefinitionQuestion[] preguntes;
        public QuestionnaireDefinitionQuestion[] items;

        public string QuestionnaireId
        {
            get { return !string.IsNullOrEmpty(questionnaire_id) ? questionnaire_id : id; }
        }

        public string DisplayTitle
        {
            get { return !string.IsNullOrEmpty(title) ? title : titol; }
        }

        public QuestionnaireDefinitionQuestion[] ResolvedQuestions
        {
            get
            {
                if (questions != null && questions.Length > 0)
                {
                    return questions;
                }

                if (preguntes != null && preguntes.Length > 0)
                {
                    return preguntes;
                }

                return items ?? Array.Empty<QuestionnaireDefinitionQuestion>();
            }
        }
    }

    [Serializable]
    public class QuestionnaireDefinitionQuestion
    {
        public string question_id;
        public string id;
        public string key;
        public string field;
        public string response_key;
        public string title;
        public string titol;
        public string prompt;
        public string text;
        public int ordre;
        public int min_value = 1;
        public int max_value = 5;
        public QuestionnaireDefinitionOption[] options;
        public QuestionnaireDefinitionOption[] opcions;
        public string[] button_labels;
        public string[] labels;

        public string QuestionId
        {
            get { return !string.IsNullOrEmpty(question_id) ? question_id : id; }
        }

        public string ResponseKey
        {
            get
            {
                if (!string.IsNullOrEmpty(response_key))
                {
                    return response_key;
                }

                if (!string.IsNullOrEmpty(field))
                {
                    return field;
                }

                return key;
            }
        }

        public string DisplayTitle
        {
            get
            {
                if (!string.IsNullOrEmpty(title))
                {
                    return title;
                }

                if (!string.IsNullOrEmpty(titol))
                {
                    return titol;
                }

                if (!string.IsNullOrEmpty(prompt))
                {
                    return prompt;
                }

                return text;
            }
        }

        public QuestionnaireDefinitionOption[] ResolvedOptions
        {
            get
            {
                if (options != null && options.Length > 0)
                {
                    return options;
                }

                return opcions ?? Array.Empty<QuestionnaireDefinitionOption>();
            }
        }

        public string[] ResolvedLabels
        {
            get
            {
                if (button_labels != null && button_labels.Length > 0)
                {
                    return button_labels;
                }

                return labels ?? Array.Empty<string>();
            }
        }
    }

    [Serializable]
    public class QuestionnaireDefinitionOption
    {
        public string label;
        public string text;
        public string value;
        public int numeric_value;
        public int valor;
        public int ordre;

        public string DisplayLabel
        {
            get
            {
                if (!string.IsNullOrEmpty(label))
                {
                    return label;
                }

                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }

                return value;
            }
        }

        public string ResponseValue
        {
            get { return !string.IsNullOrEmpty(value) ? value : DisplayLabel; }
        }

        public int NumericValue
        {
            get { return numeric_value != 0 ? numeric_value : valor; }
        }
    }

    [Serializable]
    public class Vec3Sample
    {
        public float x;
        public float y;
        public float z;
        public float t;
    }

    [Serializable]
    public class TrialResult
    {
        public string imatge_id;
        public int ordre;
        public string emocio_correcta;
        public string emocio_resposta;
        public int temps_reaccio_ms;
        public List<Vec3Sample> trajectoria_ma = new List<Vec3Sample>();
        public Dictionary<string, float> face_tracking = new Dictionary<string, float>();
        public bool correcta;
    }

    [Serializable]
    public class BulkResultsRequest
    {
        public List<TrialResult> respostes = new List<TrialResult>();
    }

    [Serializable]
    public class StatusRequest
    {
        public string status;
        public string notes;
    }

    [Serializable]
    public sealed class SessionRuntimeState
    {
        public string participant_id;
        public string participant_code;
        public string session_id;
        public string phase;
        public long saved_at_unix;
    }

    [Serializable]
    public sealed class QuestionnaireBackup
    {
        public string session_id;
        public QuestionnaireRequest questionnaire;
        public long saved_at_unix;
    }
}
