using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class CollapseWaveTests
    {
        [Test]
        public void Starts_AtGivenPositionAndSpeed()
        {
            var wave = new CollapseWave(-15f, 6f, 0.4f, 14f);

            Assert.AreEqual(-15f, wave.Position);
            Assert.AreEqual(6f, wave.Speed);
        }

        [Test]
        public void Tick_WithoutAcceleration_MovesSpeedTimesTime()
        {
            var wave = new CollapseWave(0f, 5f, 0f, 10f);

            wave.Tick(2f);

            Assert.AreEqual(10f, wave.Position, 0.001f);
        }

        [Test]
        public void Speed_GrowsButNeverPassesMax()
        {
            var wave = new CollapseWave(0f, 5f, 10f, 8f);

            wave.Tick(1f);

            Assert.AreEqual(8f, wave.Speed, 0.001f);
        }

        [Test]
        public void HasCaught_OnlyWhenReachingThePlayer()
        {
            var wave = new CollapseWave(0f, 5f, 0f, 5f);

            Assert.IsFalse(wave.HasCaught(10f));

            wave.Tick(2f);

            Assert.IsTrue(wave.HasCaught(10f));
        }
    }
}