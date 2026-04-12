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
        public string escenari;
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
        public int activacio = 3;
        public int valencia = 3;
        public string emocio_dominant = "neutre";
        public int cansament = 3;
        public string notes_lliures = string.Empty;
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
        public string estat;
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
