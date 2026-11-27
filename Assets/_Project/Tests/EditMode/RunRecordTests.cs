using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class RunRecordTests
    {
        [Test]
        public void FirstRun_IsAlwaysARecord()
        {
            var record = new RunRecord();

            Assert.IsTrue(record.Submit(30f, 5f));
            Assert.AreEqual(30f, record.bestTime);
            Assert.AreEqual(5f, record.bestMargin);
        }

        [Test]
        public void SlowerRun_KeepsTheOldTime()
        {
            var record = new RunRecord();
            record.Submit(30f, 5f);

            Assert.IsFalse(record.Submit(35f, 2f));
            Assert.AreEqual(30f, record.bestTime);
        }

        [Test]
        public void FasterRun_IsANewRecord()
        {
            var record = new RunRecord();
            record.Submit(30f, 5f);

            Assert.IsTrue(record.Submit(25f, 1f));
            Assert.AreEqual(25f, record.bestTime);
        }

        [Test]
        public void Margin_KeepsTheBiggest_EvenOnASlowerRun()
        {
            var record = new RunRecord();
            record.Submit(30f, 5f);

            record.Submit(40f, 12f);

            Assert.AreEqual(12f, record.bestMargin);
            Assert.AreEqual(30f, record.bestTime);
        }
    }
}