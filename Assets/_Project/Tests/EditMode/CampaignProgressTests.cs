using NUnit.Framework;
using Rush.Core;

namespace Rush.Tests
{
    [TestFixture]
    public class CampaignProgressTests
    {
        private const int Levels = 3;

        [Test]
        public void NewGame_OnlyFirstLevelIsOpen()
        {
            var progress = new CampaignProgress();

            Assert.IsTrue(progress.IsUnlocked(0));
            Assert.IsFalse(progress.IsUnlocked(1));
            Assert.AreEqual(0, progress.NextLevel(Levels));
        }

        [Test]
        public void FinishingFirst_OpensSecond()
        {
            var progress = new CampaignProgress();

            Assert.IsTrue(progress.Complete(0));
            Assert.IsTrue(progress.IsUnlocked(1));
            Assert.AreEqual(1, progress.NextLevel(Levels));
        }

        [Test]
        public void SkippingAhead_DoesNothing()
        {
            var progress = new CampaignProgress();

            Assert.IsFalse(progress.Complete(2));
            Assert.AreEqual(0, progress.levelsCompleted);
        }

        [Test]
        public void ReplayingAnOldLevel_DoesNothing()
        {
            var progress = new CampaignProgress();
            progress.Complete(0);
            progress.Complete(1);

            Assert.IsFalse(progress.Complete(0));
            Assert.AreEqual(2, progress.levelsCompleted);
        }

        [Test]
        public void FinishingAllThree_CompletesTheCampaign()
        {
            var progress = new CampaignProgress();
            progress.Complete(0);
            progress.Complete(1);

            Assert.IsFalse(progress.AllCompleted(Levels));
            progress.Complete(2);
            Assert.IsTrue(progress.AllCompleted(Levels));
        }

        [Test]
        public void AfterEverything_PlayStartsFromTheFirstLevel()
        {
            var progress = new CampaignProgress { levelsCompleted = Levels };

            Assert.AreEqual(0, progress.NextLevel(Levels));
        }
    }
}