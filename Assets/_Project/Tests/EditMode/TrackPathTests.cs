using NUnit.Framework;
using Rush.Race;
using UnityEngine;

namespace Rush.Tests
{
    [TestFixture]
    public class TrackPathTests
    {
        private TrackPath path;

        // C#: [SetUp] runs before EACH test, so every test gets a fresh path.
        [SetUp]
        public void CreatePath()
        {
            path = new TrackPath(new[]
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(10f, 0f, 0f),
                new Vector3(10f, 0f, 10f)
            });
        }

        [Test]
        public void Length_IsSumOfSegments()
        {
            Assert.AreEqual(20f, path.Length, 0.001f);
        }

        [Test]
        public void ProgressOf_PointBesideFirstSegment()
        {
            Assert.AreEqual(5f, path.ProgressOf(new Vector3(5f, 0f, 2f)), 0.001f);
        }

        [Test]
        public void ProgressOf_PointBesideSecondSegment()
        {
            Assert.AreEqual(16f, path.ProgressOf(new Vector3(12f, 0f, 6f)), 0.001f);
        }

        [Test]
        public void ProgressOf_BeforeStart_IsZero()
        {
            Assert.AreEqual(0f, path.ProgressOf(new Vector3(-5f, 0f, 0f)), 0.001f);
        }

        [Test]
        public void ProgressOf_PastEnd_IsLength()
        {
            Assert.AreEqual(20f, path.ProgressOf(new Vector3(10f, 0f, 15f)), 0.001f);
        }

        [Test]
        public void PointAt_InsideSecondSegment()
        {
            Vector3 point = path.PointAt(15f);

            Assert.AreEqual(10f, point.x, 0.001f);
            Assert.AreEqual(5f, point.z, 0.001f);
        }
    }
}