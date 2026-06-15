using TfgVrEkman.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TfgVrEkman.Editor
{
    public static class EmbodiedAvatarSceneInstaller
    {
        private const string XrHandsSetupPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Hands Variant.prefab";
        private const string AvatarRootName = "EmbodiedAvatar";

        private static readonly string[] UiScenePaths =
        {
            "Assets/Scenes/UIScene.unity",
            "Assets/Scenes/MuseumScene.unity",
            "Assets/Scenes/DangerScene.unity",
            "Assets/Scenes/ForestScene.unity"
        };

        [MenuItem("TFG Ekman/VR/Install Avatar In Current Scene")]
        public static void InstallAvatarInCurrentScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
            {
                Debug.LogWarning("[EmbodiedAvatarSceneInstaller] No active scene found.");
                return;
            }

            InstallInOpenScene(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("TFG Ekman/VR/Install Avatar In UI Scenes")]
        public static void InstallAvatarInUiScenes()
        {
            for (int index = 0; index < UiScenePaths.Length; index++)
            {
                Scene scene = EditorSceneManager.OpenScene(UiScenePaths[index], OpenSceneMode.Single);
                InstallInOpenScene(scene);
                EditorSceneManager.SaveScene(scene);
            }

            Debug.Log("[EmbodiedAvatarSceneInstaller] Avatar installed in UI scenes.");
        }

        public static void InstallAvatarInUiScenesFromBatch()
        {
            InstallAvatarInUiScenes();
        }

        private static void InstallInOpenScene(Scene scene)
        {
            GameObject xrSetup = EnsureXrHandsSetup(scene);
            ConfigureXrSetup(xrSetup);
            EnsureAvatar(scene);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static GameObject EnsureXrHandsSetup(Scene scene)
        {
            GameObject existing = FindSceneObject(scene, "Complete XR Origin Set Up Hands Variant");
            if (existing != null)
            {
                return existing;
            }

            GameObject setupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrHandsSetupPath);
            if (setupPrefab == null)
            {
                Debug.LogWarning("[EmbodiedAvatarSceneInstaller] XR hands setup prefab not found at " + XrHandsSetupPath);
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(setupPrefab, scene);
            instance.name = "Complete XR Origin Set Up Hands Variant";
            instance.transform.position = Vector3.zero;
            instance.transform.rotation = Quaternion.identity;
            return instance;
        }

        private static void ConfigureXrSetup(GameObject xrSetup)
        {
            if (xrSetup == null)
            {
                return;
            }

            XRFeatureToggleController featureToggle = xrSetup.GetComponent<XRFeatureToggleController>();
            if (featureToggle == null)
            {
                featureToggle = xrSetup.AddComponent<XRFeatureToggleController>();
            }

            SerializedObject serializedToggle = new SerializedObject(featureToggle);
            SetBool(serializedToggle, "applyOnAwake", true);
            SetBool(serializedToggle, "autoCollectOnAwake", true);
            SetObject(serializedToggle, "searchRoot", xrSetup.transform);
            SetBool(serializedToggle, "movementEnabled", false);
            SetBool(serializedToggle, "teleportEnabled", false);
            SetBool(serializedToggle, "leftRayEnabled", true);
            SetBool(serializedToggle, "rightRayEnabled", true);
            serializedToggle.ApplyModifiedPropertiesWithoutUndo();

            featureToggle.AutoCollectFromChildren();
            featureToggle.ApplyCurrentState();
            EditorUtility.SetDirty(featureToggle);
        }

        private static void EnsureAvatar(Scene scene)
        {
            GameObject avatar = FindSceneObject(scene, AvatarRootName);
            if (avatar == null)
            {
                avatar = new GameObject(AvatarRootName);
                SceneManager.MoveGameObjectToScene(avatar, scene);
            }

            avatar.transform.position = Vector3.zero;
            avatar.transform.rotation = Quaternion.identity;

            EmbodiedAvatarRig rig = avatar.GetComponent<EmbodiedAvatarRig>();
            if (rig == null)
            {
                rig = avatar.AddComponent<EmbodiedAvatarRig>();
            }

            SerializedObject serializedRig = new SerializedObject(rig);
            SetBool(serializedRig, "autoResolveTargets", true);
            SetBool(serializedRig, "showTorso", true);
            SetBool(serializedRig, "showArms", true);
            SetBool(serializedRig, "showHands", true);
            serializedRig.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(rig);
        }

        private static GameObject FindSceneObject(Scene scene, string objectName)
        {
            GameObject[] rootObjects = scene.GetRootGameObjects();
            for (int index = 0; index < rootObjects.Length; index++)
            {
                Transform match = FindChildRecursive(rootObjects[index].transform, objectName);
                if (match != null)
                {
                    return match.gameObject;
                }
            }

            return null;
        }

        private static Transform FindChildRecursive(Transform root, string objectName)
        {
            if (root.name == objectName)
            {
                return root;
            }

            for (int index = 0; index < root.childCount; index++)
            {
                Transform match = FindChildRecursive(root.GetChild(index), objectName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        private static void SetBool(SerializedObject serializedObject, string propertyName, bool value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
            {
                property.boolValue = value;
            }
        }

        private static void SetObject(SerializedObject serializedObject, string propertyName, Object value)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property != null)
            {
                property.objectReferenceValue = value;
            }
        }
    }
}
