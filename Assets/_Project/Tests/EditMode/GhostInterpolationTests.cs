using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class GhostInterpolationTests
    {
        private GhostRecording recording;

        // Game: 3 samples: start, 10 m along X (turning 350° → 10°), then 10 m along Z.
        [SetUp]
        public void CreateRecording()
        {
            recording = new GhostRecording(1f);
            recording.Add(new GhostSample { time = 0f, x = 0f, yaw = 350f, animState = 1, animSpeed = 0f });
            recording.Add(new GhostSample { time = 1f, x = 10f, yaw = 10f, animState = 2, animSpeed = 10f });
            recording.Add(new GhostSample { time = 2f, x = 10f, z = 10f, yaw = 90f, animState = 3, animSpeed = 10f });
        }

        [Test]
        public void BeforeStart_StaysOnFirstSample()
        {
            GhostSample s = GhostInterpolation.Evaluate(recording, -1f);

            Assert.AreEqual(0f, s.x, 0.001f);
        }

        [Test]
        public void AfterEnd_StaysOnLastSample()
        {
            GhostSample s = GhostInterpolation.Evaluate(recording, 5f);

            Assert.AreEqual(10f, s.z, 0.001f);
        }

        [Test]
        public void Halfway_BlendsPositionAndSpeed_KeepsEarlierAnim()
        {
            GhostSample s = GhostInterpolation.Evaluate(recording, 0.5f);

            Assert.AreEqual(5f, s.x, 0.001f);
            Assert.AreEqual(5f, s.animSpeed, 0.001f);
            Assert.AreEqual(1, s.animState);
        }

        [Test]
        public void SecondSegment_IsFoundCorrectly()
        {
            GhostSample s = GhostInterpolation.Evaluate(recording, 1.5f);

            Assert.AreEqual(10f, s.x, 0.001f);
            Assert.AreEqual(5f, s.z, 0.001f);
        }

        [Test]
        public void Yaw_TakesTheShortWayAround()
        {
            GhostSample s = GhostInterpolation.Evaluate(recording, 0.5f);

            // Game: halfway between 350° and 10° is 0° (= 360°), never 180°.
            float wrapped = (s.yaw % 360f + 360f) % 360f;
            Assert.AreEqual(0f, wrapped, 0.001f);
        }

        [Test]
        public void FindSegment_OnALongRecording()
        {
            var longRecording = new GhostRecording(0.02f);
            for (int i = 0; i < 3000; i++)
                longRecording.Add(new GhostSample { time = i * 0.02f });

            // Game: 1.234 s lies between sample 61 (1.22 s) and sample 62 (1.24 s).
            Assert.AreEqual(61, GhostInterpolation.FindSegment(longRecording.samples, 1.234f));
        }
    }
}