using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TfgVrEkman
{
    public static class SessionDataExporter
    {
        public static string ExportSequenceData()
        {
            return Export(false);
        }

        public static string ExportAllLocalData()
        {
            return Export(true);
        }

        private static string Export(bool includeAllLocalFiles)
        {
            var participantCode = ExperimentSequenceProgress.GetOrCreateParticipantCode();
            var progress = ExperimentSequenceProgress.GetAllProgress();
            var export = new SessionDataExport
            {
                export_id = Guid.NewGuid().ToString("N"),
                participant_code = participantCode,
                exported_at_unix = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                data_directory = LocalStorage.DataDirectory,
                include_all_local_files = includeAllLocalFiles,
                scenes = progress,
                files = CollectBackupFiles(progress, includeAllLocalFiles)
            };

            var exportDirectory = ResolveExportDirectory();
            Directory.CreateDirectory(exportDirectory);

            var fileName = "ekman_" + SanitizeFileName(participantCode) + "_" +
                           DateTime.UtcNow.ToString("yyyyMMdd_HHmmss") + ".json";
            var path = Path.Combine(exportDirectory, fileName);
            File.WriteAllText(path, MiniJson.Serialize(export));
            Debug.Log("[SessionDataExporter] Exported data to " + path);
            return path;
        }

        private static List<SessionBackupFile> CollectBackupFiles(IList<SequenceSceneProgress> progress, bool includeAllLocalFiles)
        {
            var sessionIds = new List<string>();
            if (progress != null)
            {
                for (var i = 0; i < progress.Count; i++)
                {
                    if (progress[i] != null && !string.IsNullOrEmpty(progress[i].session_id))
                    {
                        sessionIds.Add(progress[i].session_id);
                    }
                }
            }

            var files = new List<SessionBackupFile>();
            var backupFiles = LocalStorage.GetJsonBackupFiles();
            for (var i = 0; i < backupFiles.Count; i++)
            {
                var path = backupFiles[i];
                if (!includeAllLocalFiles && !MatchesAnySession(path, sessionIds))
                {
                    continue;
                }

                try
                {
                    files.Add(new SessionBackupFile
                    {
                        file_name = Path.GetFileName(path),
                        absolute_path = path,
                        modified_at_unix = new DateTimeOffset(File.GetLastWriteTimeUtc(path)).ToUnixTimeSeconds(),
                        json = File.ReadAllText(path)
                    });
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[SessionDataExporter] Could not include " + path + ": " + exception.Message);
                }
            }

            return files;
        }

        private static bool MatchesAnySession(string path, IList<string> sessionIds)
        {
            if (sessionIds == null || sessionIds.Count == 0)
            {
                return true;
            }

            var fileName = Path.GetFileName(path);
            for (var i = 0; i < sessionIds.Count; i++)
            {
                var sanitizedSessionId = SanitizeFileName(sessionIds[i]);
                if (!string.IsNullOrEmpty(sanitizedSessionId) &&
                    fileName.IndexOf(sanitizedSessionId, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static string ResolveExportDirectory()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Path.Combine(Application.persistentDataPath, "exports");
#else
            var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                var downloads = Path.Combine(userProfile, "Downloads");
                if (Directory.Exists(downloads))
                {
                    return downloads;
                }
            }

            return Path.Combine(Application.persistentDataPath, "exports");
#endif
        }

        private static string SanitizeFileName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "unknown";
            }

            foreach (var invalidCharacter in Path.GetInvalidFileNameChars())
            {
                value = value.Replace(invalidCharacter, '_');
            }

            return value;
        }
    }

    [Serializable]
    public sealed class SessionDataExport
    {
        public string export_id;
        public string participant_code;
        public long exported_at_unix;
        public string data_directory;
        public bool include_all_local_files;
        public List<SequenceSceneProgress> scenes = new List<SequenceSceneProgress>();
        public List<SessionBackupFile> files = new List<SessionBackupFile>();
    }

    [Serializable]
    public sealed class SessionBackupFile
    {
        public string file_name;
        public string absolute_path;
        public long modified_at_unix;
        public string json;
    }
}
