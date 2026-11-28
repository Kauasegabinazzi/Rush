using System.Collections.Generic;

namespace Rush.Core
{
    [System.Serializable]
    public class GhostRecording
    {
        public float sampleInterval;
        public List<GhostSample> samples = new List<GhostSample>();

        public GhostRecording(float sampleInterval)
        {
            this.sampleInterval = sampleInterval;
        }

        public int Count => samples.Count;
        public float Duration => samples.Count == 0 ? 0f : samples[samples.Count - 1].time;

        public bool ShouldSample(float time)
        {
            if (samples.Count == 0)
                return true;

            return time - samples[samples.Count - 1].time >= sampleInterval - 0.0001f;
        }

        public void Add(GhostSample sample) => samples.Add(sample);
    }
}
