namespace Rush.Core
{
    [System.Serializable]
    public class RunRecord
    {
        public bool hasRecord;
        public float bestTime;
        public float bestMargin;

        public bool Submit(float time, float margin)
        {
            bool newBestTime = !hasRecord || time < bestTime;

            if (newBestTime)
                bestTime = time;

            if (!hasRecord || margin > bestMargin)
                bestMargin = margin;

            hasRecord = true;
            return newBestTime;
        }
    }
}
