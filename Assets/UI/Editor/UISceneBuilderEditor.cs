using TfgEkman.UI;
using TfgVrEkman.Experiment;
using TfgVrEkman.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TfgEkman.UI.Editor
{
    public static class UISceneBuilderEditor
    {
        private const string UiScenePath = "Assets/Scenes/UIScene.unity";

        [MenuItem("TFG Ekman/UI/Rebuild UIScene UI")]
        public static void RebuildUIScene()
        {
            Scene scene = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Single);
            RebuildOpenScene(scene);
        }

        [MenuItem("TFG Ekman/UI/Rebuild Current UIScene UI")]
        public static void RebuildCurrentUIScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "UIScene")
            {
                Debug.LogWarning("[UISceneBuilder] Open UIScene before rebuilding the UI.");
                return;
            }

            RebuildOpenScene(scene);
        }

        private static void RebuildOpenScene(Scene scene)
        {
            UIExperimentManager manager = FindOrCreateManager();
            manager.RebuildSceneUI();
            LinkAppRootToGeneratedUi();

            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("UIScene UI rebuilt and saved.");
        }

        public static void RebuildUISceneFromBatch()
        {
            RebuildUIScene();
        }

        private static UIExperimentManager FindOrCreateManager()
        {
            UIExperimentManager[] managers = Object.FindObjectsByType<UIExperimentManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            if (managers.Length > 0)
            {
                managers[0].gameObject.name = "UIManager";
                managers[0].gameObject.SetActive(true);
                return managers[0];
            }

            GameObject managerObject = new GameObject("UIManager");
            return managerObject.AddComponent<UIExperimentManager>();
        }

        private static void LinkAppRootToGeneratedUi()
        {
            SessionFlow sessionFlow = Object.FindFirstObjectByType<SessionFlow>(FindObjectsInactive.Include);
            if (sessionFlow == null)
            {
                Debug.LogWarning("[UISceneBuilder] AppRoot SessionFlow not found; generated UI was not linked.");
                return;
            }

            BriefingPanel briefingPanel = FindComponentOnObject<BriefingPanel>("Screen_Instructions");
            QuestionnairePanelUI questionnairePanel = FindComponentOnObject<QuestionnairePanelUI>("Screen_SelfAssessment");
            EmotionResponsePanel emotionPanel = FindComponentOnObject<EmotionResponsePanel>("Screen_Emotion");
            FinalPanel finalPanel = FindComponentOnObject<FinalPanel>("Screen_Final");
            LoadingPanel loadingPanel = FindComponentOnObject<LoadingPanel>("LoadingPanel");

            SerializedObject serializedFlow = new SerializedObject(sessionFlow);
            Assign(serializedFlow, "Questionnaire", questionnairePanel);
            Assign(serializedFlow, "Panel", emotionPanel);
            Assign(serializedFlow, "briefingPanel", briefingPanel);
            Assign(serializedFlow, "questionnairePanel", questionnairePanel);
            Assign(serializedFlow, "trialPanel", emotionPanel);
            Assign(serializedFlow, "finalPanel", finalPanel);
            Assign(serializedFlow, "loadingPanel", loadingPanel);
            serializedFlow.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(sessionFlow);
            Debug.Log("[UISceneBuilder] AppRoot linked to generated UI.");
        }

        private static T FindComponentOnObject<T>(string objectName) where T : Component
        {
            GameObject target = GameObject.Find(objectName);
            return target != null ? target.GetComponent<T>() : null;
        }

        private static void Assign(SerializedObject serializedObject, string propertyName, Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[UISceneBuilder] Missing SessionFlow property: " + propertyName);
                return;
            }

            property.objectReferenceValue = value;
        }
    }
}
