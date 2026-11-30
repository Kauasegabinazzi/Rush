namespace Rush.Core
{
    [System.Serializable]
    public class CampaignProgress
    {
        public int levelsCompleted;
        public bool IsUnlocked(int levelIndex) => levelIndex <= levelsCompleted;
        public bool AllCompleted(int levelCount) => levelsCompleted >= levelCount;
        public int NextLevel(int levelCount) => levelsCompleted < levelCount ? levelsCompleted : 0;

        public bool Complete(int levelIndex)
        {
            if (levelIndex != levelsCompleted)
                return false;

            levelsCompleted++;
            return true;
        }
    }
}
