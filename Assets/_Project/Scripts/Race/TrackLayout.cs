using UnityEngine;
using System.Collections.Generic;

namespace Rush.Race
{
    public struct TrackPiece
    {
        public Vector3 Center;
        public Quaternion Rotation;
        public Vector3 Size;
    }

    public static class TrackLayout
    {
        public static void Build(IReadOnlyList<TrackSegment> segments, float chunckLength, float thickness, float overlap, List<TrackPiece> pieces, List<Vector3> pathPoints)
        {
            Vector3 position = Vector3.zero;
            float yaw = 0f;
            pathPoints.Add(position);

            foreach(TrackSegment segment in segments)
            {
                yaw += segment.turn;

                if(segment.gapBefore > 0f)
                {
                    position += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * segment.gapBefore;
                    pathPoints.Add(position);
                }

                Quaternion rotation = Quaternion.Euler(-segment.slope, yaw, 0f);
                Vector3 forward = rotation * Vector3.forward;
                Vector3 up = rotation * Vector3.up;

                int chunks = Mathf.Max(1, Mathf.CeilToInt(segment.length / chunckLength));
                float chunk = segment.length / chunks;

                for (int i = 0; i < chunks; i++)
                {
                    Vector3 topCenter = position + forward * (chunk * (i + 0.5f));
                    pieces.Add(new TrackPiece
                    {
                        Center = topCenter - up * (thickness * 0.5f),
                        Rotation = rotation,
                        Size = new Vector3(segment.width, thickness, chunk + overlap)
                    });
                }

                position += forward * segment.length;
                pathPoints.Add(position);
            }
        }
    }
}
