using UnityEngine;

namespace TfgVrEkman
{
    [CreateAssetMenu(menuName = "TFG/App Config", fileName = "AppConfig")]
    public class AppConfig : ScriptableObject
    {
        [Header("Connection")]
        public string BaseUrl = "http://localhost:8000";
        public string UnityToken = "change-me-unity-long-random";
        [Min(1)] public int TimeoutSeconds = 10;
        [Min(1)] public int MaxRetries = 3;

        [Header("API Debug")]
        public bool EnableApiDebugLogs = true;
        public bool LogRequestBodies = true;
        public bool LogResponseBodies = true;

        [Header("Flow")]
        public bool AutoStartOnPlay = true;
        public bool SkipConnectionCheck = false;
        public bool UseVrFlow = true;
        public bool SkipRegistrationPanelInVr = true;
        public string GeneratedParticipantCodePrefix = "VR";
        public string QuestionnaireDefinitionPath = "/questionnaires/active";
        public string QuestionnaireMode = "vr";
        public string Scenario = "museu";

        [Header("Timings")]
        [Min(0f)] public float QuestionnaireDwellSeconds = 0.6f;
        [Min(0f)] public float TrialDwellSeconds = 0.8f;
        [Min(0)] public int BlackScreenMs = 200;
        [Min(0)] public int InterTrialPauseMs = 250;
        [Min(1)] public int HandSampleIntervalMs = 100;
    }
}
