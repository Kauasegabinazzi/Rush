using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class DashMeterTests
    {
        [Test]
        public void StartsEmpty()
        {
            var meter = new DashMeter();

            Assert.AreEqual(0f, meter.Value);
            Assert.IsFalse(meter.IsFull);
        }

        [Test]
        public void Fill_NeverGoesAboveOne()
        {
            var meter = new DashMeter();

            meter.Fill(0.7f);
            meter.Fill(0.7f);

            Assert.AreEqual(1f, meter.Value);
        }

        [Test]
        public void Drain_NeverGoesBelowZero()
        {
            var meter = new DashMeter();
            meter.Fill(0.2f);

            meter.Drain(0.5f);

            Assert.AreEqual(0f, meter.Value);
        }

        [Test]
        public void ThreePerfectLandings_FillTheMeter()
        {
            var meter = new DashMeter();

            meter.Fill(0.34f);
            meter.Fill(0.34f);
            meter.Fill(0.34f);

            Assert.IsTrue(meter.IsFull);
        }

        [Test]
        public void TrySpend_NotFull_FailsAndKeepsTheEnergy()
        {
            var meter = new DashMeter();
            meter.Fill(0.5f);

            Assert.IsFalse(meter.TrySpend());
            Assert.AreEqual(0.5f, meter.Value);
        }

        [Test]
        public void TrySpend_Full_SucceedsOnceAndEmpties()
        {
            var meter = new DashMeter();
            meter.Fill(1f);

            Assert.IsTrue(meter.TrySpend());
            Assert.AreEqual(0f, meter.Value);
            Assert.IsFalse(meter.TrySpend());
        }

        [Test]
        public void Clear_EmptiesTheMeter()
        {
            var meter = new DashMeter();
            meter.Fill(0.8f);

            meter.Clear();

            Assert.AreEqual(0f, meter.Value);
        }
    }
}