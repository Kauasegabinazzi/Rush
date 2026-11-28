using NUnit.Framework;
using Rush.Core;
using Rush.Replay;

namespace Rush.Tests
{
    [TestFixture]
    public class GhostStorageTests
    {
        [Test]
        public void RoundTrip_KeepsEverySample()
        {
            var original = new GhostRecording(0.02f);
            original.Add(new GhostSample { time = 0f, x = 1f, y = 2f, z = 3f, yaw = 90f, animState = 42, animSpeed = 7f });
            original.Add(new GhostSample { time = 0.02f, x = 4f });

            GhostRecording copy = GhostStorage.FromJson(GhostStorage.ToJson(original));

            Assert.IsNotNull(copy);
            Assert.AreEqual(2, copy.Count);
            Assert.AreEqual(0.02f, copy.sampleInterval, 0.0001f);
            Assert.AreEqual(3f, copy.samples[0].z);
            Assert.AreEqual(42, copy.samples[0].animState);
            Assert.AreEqual(4f, copy.samples[1].x);
        }

        [Test]
        public void BrokenJson_ReturnsNull()
        {
            Assert.IsNull(GhostStorage.FromJson("this is not json"));
        }
    }
}