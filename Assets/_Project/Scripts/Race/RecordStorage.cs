using UnityEngine;
using System.IO;
using Rush.Core;

namespace Rush.Race
{
    public static class RecordStorage
    {
        private static string FileFor(string levelId) =>
            Path.Combine(Application.persistentDataPath, $"record_{levelId}.json");

        public static RunRecord Load(string levelId)
        {
            string file = FileFor(levelId);
            if (!File.Exists(file))
                return new RunRecord();

            try
            {
                return JsonUtility.FromJson<RunRecord>(File.ReadAllText(file)) ?? new RunRecord();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Could not read {file}: {e.Message}");
                return new RunRecord();
            }
        }

        public static void Save(string levelId, RunRecord record)
        {
            File.WriteAllText(FileFor(levelId), JsonUtility.ToJson(record, true));
        }
    }
}
