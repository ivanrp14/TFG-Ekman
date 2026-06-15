using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TfgVrEkman
{
    public static class LocalStorage
    {
        private static string RootDirectory
        {
            get
            {
                var path = Path.Combine(Application.persistentDataPath, "ekman-session-data");
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }

                return path;
            }
        }

        public static string DataDirectory
        {
            get { return RootDirectory; }
        }

        public static void SaveRuntimeState(SessionRuntimeState state)
        {
            if (state != null)
            {
                WriteJson("runtime_state.json", state);
            }
        }

        public static void ClearRuntimeState()
        {
            var filePath = Path.Combine(RootDirectory, "runtime_state.json");
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }

        public static void SaveQuestionnaire(string sessionId, QuestionnaireRequest questionnaire)
        {
            SaveQuestionnaire(sessionId, questionnaire, string.Empty);
        }

        public static void SaveQuestionnaire(string sessionId, QuestionnaireRequest questionnaire, string kind)
        {
            if (!string.IsNullOrEmpty(sessionId) && questionnaire != null)
            {
                var normalizedKind = SanitizeFileName(kind);
                var suffix = !string.IsNullOrWhiteSpace(kind) ? "_" + normalizedKind : string.Empty;

                WriteJson(
                    "questionnaire_" + SanitizeFileName(sessionId) + suffix + ".json",
                    new QuestionnaireBackup
                    {
                        session_id = sessionId,
                        kind = kind ?? string.Empty,
                        questionnaire = questionnaire,
                        saved_at_unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    });
            }
        }

        public static void SaveTrialResult(string sessionId, TrialResult result)
        {
            if (!string.IsNullOrEmpty(sessionId) && result != null)
            {
                WriteJson(
                    string.Format(
                        "trial_{0}_{1:000}_{2}.json",
                        SanitizeFileName(sessionId),
                        result.trial_order,
                        DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                    result);
            }
        }

        public static void SaveBulkResults(string sessionId, IList<TrialResult> results)
        {
            if (!string.IsNullOrEmpty(sessionId) && results != null)
            {
                var payload = new BulkResultsRequest();
                payload.responses.AddRange(results);
                WriteJson(
                    "bulk_" + SanitizeFileName(sessionId) + "_" + DateTimeOffset.UtcNow.ToUnixTimeSeconds() + ".json",
                    payload);
            }
        }

        public static List<string> GetPendingBulkFiles()
        {
            return new List<string>(Directory.GetFiles(RootDirectory, "bulk_*.json"));
        }

        public static List<string> GetJsonBackupFiles()
        {
            return new List<string>(Directory.GetFiles(RootDirectory, "*.json"));
        }

        public static void Delete(string absolutePath)
        {
            if (!string.IsNullOrEmpty(absolutePath) && File.Exists(absolutePath))
            {
                File.Delete(absolutePath);
            }
        }

        private static void WriteJson(string fileName, object payload)
        {
            try
            {
                var absolutePath = Path.Combine(RootDirectory, fileName);
                File.WriteAllText(absolutePath, MiniJson.Serialize(payload));
                Debug.Log("[LocalStorage] Saved backup to " + absolutePath);
            }
            catch (Exception exception)
            {
                Debug.LogError("[LocalStorage] Failed to save backup: " + exception.Message);
            }
        }

        private static string SanitizeFileName(string value)
        {
            foreach (var invalidCharacter in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalidCharacter, '_');
            }

            return string.IsNullOrEmpty(value) ? "unknown" : value;
        }
    }
}
