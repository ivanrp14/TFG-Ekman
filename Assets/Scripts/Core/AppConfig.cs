using UnityEngine;
using UnityEngine.Serialization;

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
        [FormerlySerializedAs("FormDefinitionName")] public string PreExperimentFormName = "pre_experiment_v1";
        [FormerlySerializedAs("PostScenarioQuestionnaireDefinitionName")] public string PostScenarioFormName = "post_scenario_presence_v1";
        public bool RunInitialQuestionnaireOncePerSequence = true;
        [FormerlySerializedAs("FinalQuestionnaireDefinitionName")] public string FinalExperimentFormName = "final_experiment_v1";
        public string Scenario = "museum";

        [System.Obsolete("Use PreExperimentFormName.")]
        public string FormDefinitionName
        {
            get { return PreExperimentFormName; }
            set { PreExperimentFormName = value; }
        }

        [System.Obsolete("Use PostScenarioFormName.")]
        public string PostScenarioQuestionnaireDefinitionName
        {
            get { return PostScenarioFormName; }
            set { PostScenarioFormName = value; }
        }

        [System.Obsolete("Use FinalExperimentFormName.")]
        public string FinalQuestionnaireDefinitionName
        {
            get { return FinalExperimentFormName; }
            set { FinalExperimentFormName = value; }
        }

        [Header("Timings")]
        [Min(0f)] public float QuestionnaireDwellSeconds = 0.6f;
        [Min(0f)] public float TrialDwellSeconds = 0.8f;
        [Min(0)] public int BlackScreenMs = 200;
        [Min(0)] public int InterTrialPauseMs = 250;
        [Min(1)] public int HandSampleIntervalMs = 100;
    }
}
