using UnityEngine;
using Rush.Core;
using System.IO;

namespace Rush.Replay
{
    public static class GhostStorage
    {
        private static string FileFor(string levelId) => Path.Combine(Application.persistentDataPath, $"ghost_{levelId}.json");

        public static string ToJson(GhostRecording recording) => JsonUtility.ToJson(recording);

        public static GhostRecording FromJson(string json)
        {
            try
            {
                var recording = new GhostRecording(0f);
                JsonUtility.FromJsonOverwrite(json, recording);
                return recording.Count > 0 ? recording : null;
            }
            catch (System.Exception)
            {
                return null;
            }
        }

        public static GhostRecording Load(string levelId)
        {
            string file = FileFor(levelId);
            if (!File.Exists(file))
                return null;

            GhostRecording recording = FromJson(File.ReadAllText(file));
            if(recording == null)
                Debug.LogWarning($"Could not read ghost file {file}");

            return recording;
        }

        public static void Save(string levelId, GhostRecording recording)
        {
            File.WriteAllText(FileFor(levelId), ToJson(recording));
        }
    }
}
