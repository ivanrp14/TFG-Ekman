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
        private const string ScenarioHeaderKey = Prefix + "ScenarioHeader";
        private const string ScenarioOrderKey = Prefix + "ScenarioOrder";
        private const string StartedAtKey = Prefix + "StartedAtUnix";
        private const string LastExportPathKey = Prefix + "LastExportPath";
        private const string QuestionnaireCompletedKey = Prefix + "QuestionnaireCompleted";
        private const string QuestionnaireSessionIdKey = Prefix + "QuestionnaireSessionId";
        private const string QuestionnaireCompletedAtKey = Prefix + "QuestionnaireCompletedAtUnix";
        private const string FinalQuestionnairePendingKey = Prefix + "FinalQuestionnairePending";
        private const string FinalQuestionnaireSessionIdKey = Prefix + "FinalQuestionnaireSessionId";

        private static readonly SequenceSceneInfo UiScene = new SequenceSceneInfo("ui", "UIScene", "UI", "ui");
        private static readonly SequenceSceneInfo MuseumScene = new SequenceSceneInfo("museum", "MuseumScene", "Museum", "museum");
        private static readonly SequenceSceneInfo TensionScene = new SequenceSceneInfo("tension", "DangerScene", "Tension", "tension");
        private static readonly SequenceSceneInfo RelaxedScene = new SequenceSceneInfo("relaxed", "ForestScene", "Relaxed", "relaxed");

        private static readonly SequenceSceneInfo[] AllScenes =
        {
            UiScene,
            MuseumScene,
            TensionScene,
            RelaxedScene
        };

        public static int SceneCount
        {
            get { return GetOrderedScenes().Length; }
        }

        public static bool IsSequenceActive
        {
            get { return PlayerPrefs.GetInt(ActiveKey, 0) == 1; }
        }

        public static bool AllScenesCompleted
        {
            get
            {
                var orderedScenes = GetOrderedScenes();
                for (var i = 0; i < orderedScenes.Length; i++)
                {
                    if (!IsCompleted(orderedScenes[i].SceneName))
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        public static string ScenarioOrderHeader
        {
            get { return PlayerPrefs.GetString(ScenarioHeaderKey, string.Empty); }
        }

        public static bool HasResolvedParticipant
        {
            get
            {
                return !string.IsNullOrWhiteSpace(PeekParticipantCode()) &&
                       !string.IsNullOrWhiteSpace(ParticipantId);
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

                for (var i = 0; i < AllScenes.Length; i++)
                {
                    participantId = PlayerPrefs.GetString(SceneKey(AllScenes[i], "ParticipantId"), string.Empty);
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
                       IsCompleted(UiScene.SceneName);
            }
        }

        public static bool IsFinalQuestionnairePending
        {
            get { return PlayerPrefs.GetInt(FinalQuestionnairePendingKey, 0) == 1; }
        }

        public static string FinalQuestionnaireSessionId
        {
            get { return PlayerPrefs.GetString(FinalQuestionnaireSessionIdKey, string.Empty); }
        }

        public static SequenceSceneInfo GetScene(int index)
        {
            var orderedScenes = GetOrderedScenes();
            return index >= 0 && index < orderedScenes.Length ? orderedScenes[index] : null;
        }

        public static SequenceSceneInfo GetNextScene()
        {
            var orderedScenes = GetOrderedScenes();
            for (var i = 0; i < orderedScenes.Length; i++)
            {
                if (!IsCompleted(orderedScenes[i].SceneName))
                {
                    return orderedScenes[i];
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

            PlayerPrefs.Save();
        }

        public static void ResetSequence()
        {
            PlayerPrefs.DeleteKey(ActiveKey);
            PlayerPrefs.DeleteKey(ParticipantCodeKey);
            PlayerPrefs.DeleteKey(ParticipantIdKey);
            PlayerPrefs.DeleteKey(ScenarioHeaderKey);
            PlayerPrefs.DeleteKey(ScenarioOrderKey);
            PlayerPrefs.DeleteKey(StartedAtKey);
            PlayerPrefs.DeleteKey(LastExportPathKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedKey);
            PlayerPrefs.DeleteKey(QuestionnaireSessionIdKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedAtKey);
            PlayerPrefs.DeleteKey(FinalQuestionnairePendingKey);
            PlayerPrefs.DeleteKey(FinalQuestionnaireSessionIdKey);

            for (var i = 0; i < AllScenes.Length; i++)
            {
                DeleteSceneKeys(AllScenes[i]);
            }

            PlayerPrefs.Save();
        }

        public static string PeekParticipantCode()
        {
            return PlayerPrefs.GetString(ParticipantCodeKey, string.Empty);
        }

        public static void SetScenarioOrderHeader(string header)
        {
            var normalizedHeader = NormalizeHeader(header);
            if (string.IsNullOrEmpty(normalizedHeader))
            {
                return;
            }

            PlayerPrefs.SetString(ScenarioHeaderKey, normalizedHeader);
            PlayerPrefs.Save();
        }

        public static void StoreResolvedParticipant(string participantCode, string participantId, string header, string[] order)
        {
            var normalizedParticipantCode = string.IsNullOrWhiteSpace(participantCode) ? string.Empty : participantCode.Trim();
            var existingParticipantCode = PeekParticipantCode();
            if (!string.IsNullOrEmpty(existingParticipantCode) &&
                !string.Equals(existingParticipantCode, normalizedParticipantCode, StringComparison.Ordinal))
            {
                ClearRunProgress();
            }

            if (!string.IsNullOrWhiteSpace(participantCode))
            {
                PlayerPrefs.SetString(ParticipantCodeKey, normalizedParticipantCode);
            }

            if (!string.IsNullOrWhiteSpace(participantId))
            {
                PlayerPrefs.SetString(ParticipantIdKey, participantId.Trim());
            }

            var normalizedHeader = NormalizeHeader(header);
            if (!string.IsNullOrEmpty(normalizedHeader))
            {
                PlayerPrefs.SetString(ScenarioHeaderKey, normalizedHeader);
            }

            var serializedOrder = SerializeScenarioOrder(order);
            if (!string.IsNullOrEmpty(serializedOrder))
            {
                PlayerPrefs.SetString(ScenarioOrderKey, serializedOrder);
            }
            else
            {
                PlayerPrefs.DeleteKey(ScenarioOrderKey);
            }

            PlayerPrefs.SetInt(ActiveKey, 1);
            PlayerPrefs.SetString(StartedAtKey, GetStartedAtUnix().ToString());
            PlayerPrefs.Save();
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

        public static void MarkFinalQuestionnairePending(string sessionId)
        {
            PlayerPrefs.SetInt(FinalQuestionnairePendingKey, 1);
            PlayerPrefs.SetString(FinalQuestionnaireSessionIdKey, string.IsNullOrEmpty(sessionId) ? GetLastCompletedSessionId() : sessionId);
            PlayerPrefs.Save();
        }

        public static void MarkFinalQuestionnaireCompleted()
        {
            PlayerPrefs.DeleteKey(FinalQuestionnairePendingKey);
            PlayerPrefs.DeleteKey(FinalQuestionnaireSessionIdKey);
            PlayerPrefs.Save();
        }

        public static string GetLastCompletedSessionId()
        {
            var orderedScenes = GetOrderedScenes();
            for (var i = orderedScenes.Length - 1; i >= 0; i--)
            {
                var scene = orderedScenes[i];
                if (!IsCompleted(scene.SceneName))
                {
                    continue;
                }

                var sessionId = PlayerPrefs.GetString(SceneKey(scene, "SessionId"), string.Empty);
                if (!string.IsNullOrEmpty(sessionId))
                {
                    return sessionId;
                }
            }

            return string.Empty;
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
            var orderedScenes = GetOrderedScenes();
            for (var i = 0; i < orderedScenes.Length; i++)
            {
                progress.Add(GetProgress(orderedScenes[i]));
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

            for (var i = 0; i < AllScenes.Length; i++)
            {
                if (string.Equals(AllScenes[i].SceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                {
                    return AllScenes[i];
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

        private static void ClearRunProgress()
        {
            PlayerPrefs.DeleteKey(LastExportPathKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedKey);
            PlayerPrefs.DeleteKey(QuestionnaireSessionIdKey);
            PlayerPrefs.DeleteKey(QuestionnaireCompletedAtKey);
            PlayerPrefs.DeleteKey(FinalQuestionnairePendingKey);
            PlayerPrefs.DeleteKey(FinalQuestionnaireSessionIdKey);

            for (var i = 0; i < AllScenes.Length; i++)
            {
                DeleteSceneKeys(AllScenes[i]);
            }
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

        public static SequenceSceneInfo[] GetOrderedScenes()
        {
            var orderedScenes = new List<SequenceSceneInfo> { UiScene };
            var storedOrder = DeserializeScenarioOrder(PlayerPrefs.GetString(ScenarioOrderKey, string.Empty));

            if (storedOrder.Length > 0)
            {
                for (var i = 0; i < storedOrder.Length; i++)
                {
                    var scene = ResolveSceneForScenario(storedOrder[i]);
                    if (scene != null && !ContainsScene(orderedScenes, scene))
                    {
                        orderedScenes.Add(scene);
                    }
                }

                AddMissingVrScenes(orderedScenes);
                return orderedScenes.ToArray();
            }

            var header = NormalizeHeader(ScenarioOrderHeader);

            if (string.IsNullOrEmpty(header))
            {
                AddMissingVrScenes(orderedScenes);
                return orderedScenes.ToArray();
            }

            for (var i = 0; i < header.Length; i++)
            {
                var scene = ResolveSceneForHeaderDigit(header[i]);
                if (scene != null && !ContainsScene(orderedScenes, scene))
                {
                    orderedScenes.Add(scene);
                }
            }

            AddMissingVrScenes(orderedScenes);
            return orderedScenes.ToArray();
        }

        private static void AddMissingVrScenes(IList<SequenceSceneInfo> orderedScenes)
        {
            if (!ContainsScene(orderedScenes, MuseumScene))
            {
                orderedScenes.Add(MuseumScene);
            }

            if (!ContainsScene(orderedScenes, TensionScene))
            {
                orderedScenes.Add(TensionScene);
            }

            if (!ContainsScene(orderedScenes, RelaxedScene))
            {
                orderedScenes.Add(RelaxedScene);
            }
        }

        private static SequenceSceneInfo ResolveSceneForHeaderDigit(char digit)
        {
            switch (digit)
            {
                case '1':
                    return MuseumScene;
                case '2':
                    return TensionScene;
                case '3':
                    return RelaxedScene;
                default:
                    return null;
            }
        }

        private static SequenceSceneInfo ResolveSceneForScenario(string scenario)
        {
            var normalized = NormalizeScenario(scenario);
            if (string.Equals(normalized, MuseumScene.Scenario, StringComparison.OrdinalIgnoreCase))
            {
                return MuseumScene;
            }

            if (string.Equals(normalized, TensionScene.Scenario, StringComparison.OrdinalIgnoreCase))
            {
                return TensionScene;
            }

            if (string.Equals(normalized, RelaxedScene.Scenario, StringComparison.OrdinalIgnoreCase))
            {
                return RelaxedScene;
            }

            if (string.Equals(normalized, UiScene.Scenario, StringComparison.OrdinalIgnoreCase))
            {
                return UiScene;
            }

            return null;
        }

        private static bool ContainsScene(IList<SequenceSceneInfo> scenes, SequenceSceneInfo scene)
        {
            if (scenes == null || scene == null)
            {
                return false;
            }

            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i] != null && string.Equals(scenes[i].Id, scene.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string SerializeScenarioOrder(string[] order)
        {
            if (order == null || order.Length == 0)
            {
                return string.Empty;
            }

            var normalized = new List<string>();
            for (var i = 0; i < order.Length; i++)
            {
                var scenario = NormalizeScenario(order[i]);
                if (!string.IsNullOrEmpty(scenario) &&
                    !string.Equals(scenario, UiScene.Scenario, StringComparison.OrdinalIgnoreCase) &&
                    !ContainsScenario(normalized, scenario))
                {
                    normalized.Add(scenario);
                }
            }

            return normalized.Count > 0 ? string.Join("|", normalized) : string.Empty;
        }

        private static string[] DeserializeScenarioOrder(string serialized)
        {
            if (string.IsNullOrWhiteSpace(serialized))
            {
                return Array.Empty<string>();
            }

            var parts = serialized.Split('|');
            var normalized = new List<string>();
            for (var i = 0; i < parts.Length; i++)
            {
                var scenario = NormalizeScenario(parts[i]);
                if (!string.IsNullOrEmpty(scenario) && !ContainsScenario(normalized, scenario))
                {
                    normalized.Add(scenario);
                }
            }

            return normalized.ToArray();
        }

        private static bool ContainsScenario(IList<string> scenarios, string scenario)
        {
            if (scenarios == null || string.IsNullOrEmpty(scenario))
            {
                return false;
            }

            for (var i = 0; i < scenarios.Count; i++)
            {
                if (string.Equals(scenarios[i], scenario, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeScenario(string scenario)
        {
            if (string.IsNullOrWhiteSpace(scenario))
            {
                return string.Empty;
            }

            var normalized = scenario.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "museu":
                    return "museum";
                case "tensio":
                case "tensi\u00f3":
                    return "tension";
                case "relaxat":
                    return "relaxed";
                case "ui":
                case "museum":
                case "tension":
                case "relaxed":
                    return normalized;
                default:
                    return string.Empty;
            }
        }

        private static string NormalizeHeader(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
            {
                return string.Empty;
            }

            var normalized = header.Trim();
            if (normalized.Length != 3)
            {
                return string.Empty;
            }

            var seen1 = false;
            var seen2 = false;
            var seen3 = false;
            for (var i = 0; i < normalized.Length; i++)
            {
                switch (normalized[i])
                {
                    case '1':
                        if (seen1) return string.Empty;
                        seen1 = true;
                        break;
                    case '2':
                        if (seen2) return string.Empty;
                        seen2 = true;
                        break;
                    case '3':
                        if (seen3) return string.Empty;
                        seen3 = true;
                        break;
                    default:
                        return string.Empty;
                }
            }

            return seen1 && seen2 && seen3 ? normalized : string.Empty;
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
