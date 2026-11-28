using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class GhostRecordingTests
    {
        private const float Interval = 0.02f;

        [Test]
        public void Empty_AlwaysWantsTheFirstSample()
        {
            var recording = new GhostRecording(Interval);

            Assert.IsTrue(recording.ShouldSample(0f));
            Assert.AreEqual(0f, recording.Duration);
        }

        [Test]
        public void TooSoon_DoesNotSampleAgain()
        {
            var recording = new GhostRecording(Interval);
            recording.Add(new GhostSample { time = 1f });

            Assert.IsFalse(recording.ShouldSample(1.01f));
        }

        [Test]
        public void AfterTheInterval_SamplesAgain()
        {
            var recording = new GhostRecording(Interval);
            recording.Add(new GhostSample { time = 1f });

            Assert.IsTrue(recording.ShouldSample(1.02f));
        }

        [Test]
        public void Duration_IsTheLastSampleTime()
        {
            var recording = new GhostRecording(Interval);
            recording.Add(new GhostSample { time = 0f });
            recording.Add(new GhostSample { time = 0.02f });
            recording.Add(new GhostSample { time = 0.04f });

            Assert.AreEqual(3, recording.Count);
            Assert.AreEqual(0.04f, recording.Duration, 0.0001f);
        }
    }
}