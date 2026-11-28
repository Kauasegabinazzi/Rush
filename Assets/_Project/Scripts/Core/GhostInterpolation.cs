using System.Collections.Generic;

namespace Rush.Core
{
    public static class GhostInterpolation
    {
        public static GhostSample Evaluate(GhostRecording recording, float time)
        {
            List<GhostSample> samples = recording.samples;

            if (samples.Count == 0)
                return default;

            if (time <= samples[0].time)
                return samples[0];
            if (time >= samples[samples.Count - 1].time)
                return samples[samples.Count - 1];

            int i = FindSegment(samples, time);
            GhostSample a = samples[i];
            GhostSample b = samples[i + 1];

            float t = (time - a.time) / (b.time - a.time);

            return new GhostSample
            {
                time = time,
                x = Lerp(a.x, b.x, t),
                y = Lerp(a.y, b.y, t),
                z = Lerp(a.z, b.z, t),
                yaw = LerpAngle(a.yaw, b.yaw, t),
                animState = a.animState,
                animSpeed = Lerp(a.animSpeed, b.animSpeed, t)
            };
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        public static int FindSegment(List<GhostSample> samples, float time)
        {
            int low = 0;
            int high = samples.Count - 2;

            while(low < high)
            {
                int mid = (low + high + 1) / 2;

                if (samples[mid].time <= time)
                    low = mid;
                else
                    high = mid - 1;
            }

            return low;
        }

        public static float LerpAngle(float a, float b, float t)
        {
            float delta = ((b - a) % 360f + 540f) % 360f - 180f;
            return a + delta * t;
        }
    }
}
