using UnityEngine;
using System.Collections.Generic;

namespace Rush.Race
{
    public class TrackPath
    {
        private readonly Vector3[] points;
        private readonly float[] distanceAt;
        public float Length { get; }

        public TrackPath(IReadOnlyList<Vector3> pathPoints)
        {
            points = new Vector3[pathPoints.Count];
            distanceAt = new float[pathPoints.Count];

            for (int i = 0; i < points.Length; i++)
            {
                points[i] = pathPoints[i];
                if (i > 0)
                    distanceAt[i] = distanceAt[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            }

            Length = distanceAt[^1];
        }

        public float ProgressOf(Vector3 position)
        {
            float bestSqrDistance = float.PositiveInfinity;
            float bestProgress = 0f;

            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 segment = points[i + 1] - a;
                float segmentLength = segment.magnitude;

                if (segmentLength < 0.0001f)
                    continue;

                float t = Vector3.Dot(position - a, segment) / (segmentLength * segmentLength);
                t = Mathf.Clamp01(t);

                Vector3 closest = a + segment * t;
                float sqrDistance = (position - closest).sqrMagnitude;

                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestProgress = distanceAt[i] + segmentLength * t;
                }
            }

            return bestProgress;
        }

        public Vector3 PointAt(float distance)
        {
            if (distance <= 0f)
                return points[0];

            for (int i = 0; i < points.Length - 1; i++)
            {
                if (distance <= distanceAt[i + 1])
                {
                    float segmentLength = distanceAt[i + 1] - distanceAt[i];
                    float t = (distance - distanceAt[i]) / segmentLength;
                    return Vector3.Lerp(points[i], points[i + 1], t);
                }
            }

            return points[^1];
        }
    }
}
