using UnityEngine;
using System.IO;
using Rush.Core;
using System.Linq.Expressions;

namespace Rush.Race
{
    public static class CampaignStorage
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "campaign.json");

        public static CampaignProgress Load()
        {
            if (!File.Exists(FilePath))
                return new CampaignProgress();

            try
            {
                return JsonUtility.FromJson<CampaignProgress>(File.ReadAllText(FilePath)) ?? new CampaignProgress();
            }
            catch(System.Exception e)
            {
                Debug.LogWarning($"Could not read {FilePath}: {e.Message}");
                return new CampaignProgress();
            }
        }

        public static void Save(CampaignProgress progress)
        {
            File.WriteAllText(FilePath, JsonUtility.ToJson(progress, true));
        }
    }
}
