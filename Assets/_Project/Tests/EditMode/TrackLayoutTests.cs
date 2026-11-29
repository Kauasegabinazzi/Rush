using System.Collections.Generic;
using NUnit.Framework;
using Rush.Race;
using UnityEngine;

namespace Rush.Tests
{
    [TestFixture]
    public class TrackLayoutTests
    {
        private List<TrackPiece> pieces;
        private List<Vector3> points;

        [SetUp]
        public void CreateLists()
        {
            pieces = new List<TrackPiece>();
            points = new List<Vector3>();
        }

        private void Build(params TrackSegment[] segments) =>
            TrackLayout.Build(segments, 6f, 1f, 0f, pieces, points);

        [Test]
        public void FlatSegment_EndsStraightAhead_InChunks()
        {
            Build(new TrackSegment { length = 20f });

            AssertClose(new Vector3(0f, 0f, 20f), points[^1]);
            Assert.AreEqual(4, pieces.Count);
        }

        [Test]
        public void Slope30_ClimbsHalfItsLength()
        {
            Build(new TrackSegment { length = 10f, slope = 30f });

            Assert.AreEqual(5f, points[^1].y, 0.001f);
            Assert.AreEqual(8.66f, points[^1].z, 0.01f);
        }

        [Test]
        public void Turn90_GoesToTheRight()
        {
            Build(new TrackSegment { length = 10f, turn = 90f });

            AssertClose(new Vector3(10f, 0f, 0f), points[^1]);
        }

        [Test]
        public void Gap_AddsDistanceAndAPathPoint()
        {
            Build(new TrackSegment { length = 10f, gapBefore = 5f });

            Assert.AreEqual(3, points.Count);
            AssertClose(new Vector3(0f, 0f, 15f), points[^1]);
        }

        [Test]
        public void Piece_HangsBelowTheSurface()
        {
            Build(new TrackSegment { length = 6f });

            AssertClose(new Vector3(0f, -0.5f, 3f), pieces[0].Center);
        }

        private static void AssertClose(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 0.001f);
            Assert.AreEqual(expected.y, actual.y, 0.001f);
            Assert.AreEqual(expected.z, actual.z, 0.001f);
        }
    }
}