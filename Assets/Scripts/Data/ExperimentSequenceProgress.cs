using System;
using System.Collections.Generic;
using UnityEngine;

namespace TfgVrEkman
{
    public static class ExperimentSequenceProgress
    {
        public const string MenuSceneName = "MenuScene";

        private const string Prefix = "TfgVrEkman.Sequence.";
        private const string ActiveKey = Prefix + "Active";
        private const string ParticipantCodeKey = Prefix + "ParticipantCode";
        private const string ParticipantIdKey = Prefix + "ParticipantId";
        private const string StartedAtKey = Prefix + "StartedAtUnix";
        private const string LastExportPathKey = Prefix + "LastExportPath";
        private const string QuestionnaireCompletedKey = Prefix + "QuestionnaireCompleted";
        private const string QuestionnaireSessionIdKey = Prefix + "QuestionnaireSessionId";
        private const string QuestionnaireCompletedAtKey = Prefix + "QuestionnaireCompletedAtUnix";

        private static readonly SequenceSceneInfo[] OrderedScenes =
        {
            new SequenceSceneInfo("ui", "UIScene", "UI", "ui"),
            new SequenceSceneInfo("museum", "MuseumScene", "Museu", "museu"),
            new SequenceSceneInfo("forest", "ForestScene", "Relaxat", "relaxat"),
            new SequenceSceneInfo("danger", "DangerScene", "Tensio", "tensio")
        };

        public static int SceneCount
        {
            get { return OrderedScenes.Length; }
        }

        public static bool IsSequenceActive
        {
            get { return PlayerPrefs.GetInt(ActiveKey, 0) == 1; }
        }

        public static bool AllScenesCompleted
        {
            get
            {
                for (var i = 0; i < OrderedScenes.Length; i++)
                {
                    if (!IsCompleted(OrderedScenes[i].SceneName))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public static string LastExportPath
        {
            get { return PlayerPrefs.GetString(LastExportPathKey, string.Empty); }
        }

        public static string ParticipantId
        {
            get
            {
                var participantId = PlayerPrefs.GetString(ParticipantIdKey, string.Empty);
                if (!string.IsNullOrEmpty(participantId))
                {
                    return participantId;
                }

                for (var i = 0; i < OrderedScenes.Length; i++)
                {
                    participantId = PlayerPrefs.GetString(SceneKey(OrderedScenes[i], "ParticipantId"), string.Empty);
                    if (!string.IsNullOrEmpty(participantId))
                    {
                        PlayerPrefs.SetString(ParticipantIdKey, participantId);
                        PlayerPrefs.Save();
                        return participantId;
                    }
                }

                return string.Empty;
            }
        }

        public static bool IsQuestionnaireCompleted
        {
            get
            {
                return PlayerPrefs.GetInt(QuestionnaireCompletedKey, 0) == 1 ||
                       IsCompleted(OrderedScenes[0].SceneName);
            }
        }

        public static SequenceSceneInfo GetScene(int index)
        {
            return index >= 0 && index < OrderedScenes.Length ? OrderedScenes[index] : null;
        }

        public static SequenceSceneInfo GetNextScene()
        {
            for (var i = 0; i < OrderedScenes.Length; i++)
            {
                if (!IsCompleted(OrderedScenes[i].SceneName))
                {
                    return OrderedScenes[i];
                }
            }

            return null;
        }

        public static void StartSequence(bool reset)
        {
            if (reset)
            {
                ResetSequence();
            }

            PlayerPrefs.SetInt(ActiveKey, 1);
            PlayerPrefs.SetString(StartedAtKey, GetStartedAtUnix().ToString());

            if (string.IsNullOrEmpty(PlayerPrefs.GetString(ParticipantCodeKey, string.Empty)))
            {
                PlayerPrefs.SetString(ParticipantCodeKey, BuildParticipantCode());
            }

            PlayerPrefs.Save();
        }

        public static void ResetSequence()
        {
            PlayerPrefs.DeleteKey(ActiveKey);
            PlayerPrefs.DeleteKey(ParticipantCodeKey);
            PlayerPrefs.DeleteKey(ParticipantIdKey);
            PlayerPrefs.DeleteKey(StartedAtKey);
            PlayerPrefs.DeleteKey(LastExportPathKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedKey);
            PlayerPrefs.DeleteKey(QuestionnaireSessionIdKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedAtKey);

            for (var i = 0; i < OrderedScenes.Length; i++)
            {
                DeleteSceneKeys(OrderedScenes[i]);
            }

            PlayerPrefs.Save();
        }

        public static string GetOrCreateParticipantCode()
        {
            var participantCode = PlayerPrefs.GetString(ParticipantCodeKey, string.Empty);
            if (!string.IsNullOrEmpty(participantCode))
            {
                return participantCode;
            }

            participantCode = BuildParticipantCode();
            PlayerPrefs.SetString(ParticipantCodeKey, participantCode);
            PlayerPrefs.Save();
            return participantCode;
        }

        public static void StoreParticipant(string participantCode, string participantId)
        {
            if (!string.IsNullOrEmpty(participantCode))
            {
                PlayerPrefs.SetString(ParticipantCodeKey, participantCode);
            }

            if (!string.IsNullOrEmpty(participantId))
            {
                PlayerPrefs.SetString(ParticipantIdKey, participantId);
            }

            PlayerPrefs.Save();
        }

        public static void MarkQuestionnaireCompleted(string sessionId)
        {
            if (PlayerPrefs.GetInt(QuestionnaireCompletedKey, 0) != 1)
            {
                PlayerPrefs.SetString(QuestionnaireCompletedAtKey, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());
            }

            PlayerPrefs.SetInt(QuestionnaireCompletedKey, 1);

            if (!string.IsNullOrEmpty(sessionId))
            {
                PlayerPrefs.SetString(QuestionnaireSessionIdKey, sessionId);
            }

            PlayerPrefs.Save();
        }

        public static bool CanLaunch(string sceneName)
        {
            var nextScene = GetNextScene();
            return nextScene != null &&
                   string.Equals(nextScene.SceneName, sceneName, StringComparison.OrdinalIgnoreCase) &&
                   !IsCompleted(sceneName);
        }

        public static bool IsSequenceScene(string sceneName)
        {
            return FindScene(sceneName) != null;
        }

        public static bool TryGetScenarioForScene(string sceneName, out string scenario)
        {
            var scene = FindScene(sceneName);
            scenario = scene != null ? scene.Scenario : string.Empty;
            return scene != null && !string.IsNullOrEmpty(scene.Scenario);
        }

        public static bool IsCompleted(string sceneName)
        {
            var scene = FindScene(sceneName);
            return scene != null && PlayerPrefs.GetInt(SceneKey(scene, "Completed"), 0) == 1;
        }

        public static void MarkSceneCompleted(
            string sceneName,
            string participantCode,
            string participantId,
            string sessionId,
            string scenario,
            int correctCount,
            int totalCount,
            bool uploadPending)
        {
            var scene = FindScene(sceneName);
            if (scene == null)
            {
                return;
            }

            PlayerPrefs.SetInt(ActiveKey, 1);
            PlayerPrefs.SetInt(SceneKey(scene, "Completed"), 1);
            PlayerPrefs.SetString(SceneKey(scene, "ParticipantCode"), participantCode ?? string.Empty);
            PlayerPrefs.SetString(SceneKey(scene, "ParticipantId"), participantId ?? string.Empty);
            PlayerPrefs.SetString(SceneKey(scene, "SessionId"), sessionId ?? string.Empty);
            PlayerPrefs.SetString(SceneKey(scene, "Scenario"), !string.IsNullOrEmpty(scenario) ? scenario : scene.Scenario);
            PlayerPrefs.SetInt(SceneKey(scene, "CorrectCount"), correctCount);
            PlayerPrefs.SetInt(SceneKey(scene, "TotalCount"), totalCount);
            PlayerPrefs.SetInt(SceneKey(scene, "UploadPending"), uploadPending ? 1 : 0);
            PlayerPrefs.SetString(SceneKey(scene, "CompletedAtUnix"), DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString());

            if (!string.IsNullOrEmpty(participantCode))
            {
                PlayerPrefs.SetString(ParticipantCodeKey, participantCode);
            }

            if (!string.IsNullOrEmpty(participantId))
            {
                PlayerPrefs.SetString(ParticipantIdKey, participantId);
            }

            PlayerPrefs.Save();
        }

        public static SequenceSceneProgress GetProgress(SequenceSceneInfo scene)
        {
            if (scene == null)
            {
                return null;
            }

            return new SequenceSceneProgress
            {
                scene_id = scene.Id,
                scene_name = scene.SceneName,
                display_name = scene.DisplayName,
                scenario = PlayerPrefs.GetString(SceneKey(scene, "Scenario"), scene.Scenario),
                completed = PlayerPrefs.GetInt(SceneKey(scene, "Completed"), 0) == 1,
                participant_code = PlayerPrefs.GetString(SceneKey(scene, "ParticipantCode"), string.Empty),
                participant_id = PlayerPrefs.GetString(SceneKey(scene, "ParticipantId"), string.Empty),
                session_id = PlayerPrefs.GetString(SceneKey(scene, "SessionId"), string.Empty),
                correct_count = PlayerPrefs.GetInt(SceneKey(scene, "CorrectCount"), 0),
                total_count = PlayerPrefs.GetInt(SceneKey(scene, "TotalCount"), 0),
                upload_pending = PlayerPrefs.GetInt(SceneKey(scene, "UploadPending"), 0) == 1,
                completed_at_unix = ParseLong(PlayerPrefs.GetString(SceneKey(scene, "CompletedAtUnix"), "0"))
            };
        }

        public static List<SequenceSceneProgress> GetAllProgress()
        {
            var progress = new List<SequenceSceneProgress>();
            for (var i = 0; i < OrderedScenes.Length; i++)
            {
                progress.Add(GetProgress(OrderedScenes[i]));
            }

            return progress;
        }

        public static void SetLastExportPath(string path)
        {
            PlayerPrefs.SetString(LastExportPathKey, path ?? string.Empty);
            PlayerPrefs.Save();
        }

        private static SequenceSceneInfo FindScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return null;
            }

            for (var i = 0; i < OrderedScenes.Length; i++)
            {
                if (string.Equals(OrderedScenes[i].SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return OrderedScenes[i];
                }
            }

            return null;
        }

        private static void DeleteSceneKeys(SequenceSceneInfo scene)
        {
            PlayerPrefs.DeleteKey(SceneKey(scene, "Completed"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "ParticipantCode"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "ParticipantId"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "SessionId"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "Scenario"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "CorrectCount"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "TotalCount"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "UploadPending"));
            PlayerPrefs.DeleteKey(SceneKey(scene, "CompletedAtUnix"));
        }

        private static string SceneKey(SequenceSceneInfo scene, string suffix)
        {
            return Prefix + scene.Id + "." + suffix;
        }

        private static long GetStartedAtUnix()
        {
            var existing = ParseLong(PlayerPrefs.GetString(StartedAtKey, "0"));
            return existing > 0 ? existing : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private static long ParseLong(string value)
        {
            return long.TryParse(value, out var parsed) ? parsed : 0L;
        }

        private static string BuildParticipantCode()
        {
            return "UNITY-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        }
    }

    public sealed class SequenceSceneInfo
    {
        public readonly string Id;
        public readonly string SceneName;
        public readonly string DisplayName;
        public readonly string Scenario;

        public SequenceSceneInfo(string id, string sceneName, string displayName, string scenario)
        {
            Id = id;
            SceneName = sceneName;
            DisplayName = displayName;
            Scenario = scenario;
        }
    }

    [Serializable]
    public sealed class SequenceSceneProgress
    {
        public string scene_id;
        public string scene_name;
        public string display_name;
        public string scenario;
        public bool completed;
        public string participant_code;
        public string participant_id;
        public string session_id;
        public int correct_count;
        public int total_count;
        public bool upload_pending;
        public long completed_at_unix;
    }
}
