using System.Collections.Generic;
using UnityEngine;

namespace Rush.EditorTools
{
    public enum Side
    {
        Open,
        Wall,
        Drop
    }

    public struct Stretch
    {
        public float length;
        public float slope;
        public float turn;
        public float width;
        public Side left;
        public Side right;
        public int pieces;

        public static Stretch Straight(float length, float slope, float width, Side left = Side.Open, Side right = Side.Open)
        {
            return new Stretch { length = length, slope = slope, turn = 0f, width = width, left = left, right = right, pieces = 1 };
        }

        public static Stretch Arc(float degrees, float radius, float slope, float width, Side left = Side.Open, Side right = Side.Open)
        {
            int pieces = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(degrees) / 15f - 0.001f));
            float length = radius * Mathf.Abs(degrees) * Mathf.Deg2Rad;
            return new Stretch { length = length, slope = slope, turn = degrees, width = width, left = left, right = right, pieces = pieces };
        }
    }

    public struct SideMix
    {
        public float open;
        public float wall;
        public float drop;

        public static SideMix Of(Side side)
        {
            return new SideMix
            {
                open = side == Side.Open ? 1f : 0f,
                wall = side == Side.Wall ? 1f : 0f,
                drop = side == Side.Drop ? 1f : 0f
            };
        }

        public static SideMix Lerp(SideMix a, SideMix b, float t)
        {
            return new SideMix
            {
                open = Mathf.Lerp(a.open, b.open, t),
                wall = Mathf.Lerp(a.wall, b.wall, t),
                drop = Mathf.Lerp(a.drop, b.drop, t)
            };
        }
    }

    public struct CorridorSample
    {
        public float halfWidth;
        public SideMix left;
        public SideMix right;
    }

    public class Corridor
    {
        private const float Blend = 10f;

        private readonly Stretch[] stretches;
        private readonly float[] starts;

        public Corridor(Stretch[] stretches)
        {
            this.stretches = stretches;
            starts = new float[stretches.Length];
            float along = 0f;
            for (int i = 0; i < stretches.Length; i++)
            {
                starts[i] = along;
                along += stretches[i].length;
            }
            Length = along;
        }

        public float Length { get; }

        public float StartOf(int index) => starts[index];

        public float EndOf(int index) => starts[index] + stretches[index].length;

        public List<(float length, float slope, float turn, float width)> Segments()
        {
            var segments = new List<(float length, float slope, float turn, float width)>();
            foreach (Stretch stretch in stretches)
            {
                for (int i = 0; i < stretch.pieces; i++)
                    segments.Add((stretch.length / stretch.pieces, stretch.slope, stretch.turn / stretch.pieces, stretch.width));
            }
            return segments;
        }

        public CorridorSample Sample(float along)
        {
            int index = IndexAt(along);
            CorridorSample here = Pure(index);
            float fromStart = along - starts[index];
            float toEnd = EndOf(index) - along;

            if (index > 0 && fromStart < Blend * 0.5f)
                return Mix(Pure(index - 1), here, 0.5f + fromStart / Blend);
            if (index < stretches.Length - 1 && toEnd < Blend * 0.5f)
                return Mix(here, Pure(index + 1), 0.5f - toEnd / Blend);
            return here;
        }

        private int IndexAt(float along)
        {
            for (int i = stretches.Length - 1; i > 0; i--)
            {
                if (along >= starts[i])
                    return i;
            }
            return 0;
        }

        private CorridorSample Pure(int index)
        {
            Stretch stretch = stretches[index];
            return new CorridorSample
            {
                halfWidth = stretch.width * 0.5f,
                left = SideMix.Of(stretch.left),
                right = SideMix.Of(stretch.right)
            };
        }

        private static CorridorSample Mix(CorridorSample a, CorridorSample b, float t)
        {
            t = Mathf.SmoothStep(0f, 1f, t);
            return new CorridorSample
            {
                halfWidth = Mathf.Lerp(a.halfWidth, b.halfWidth, t),
                left = SideMix.Lerp(a.left, b.left, t),
                right = SideMix.Lerp(a.right, b.right, t)
            };
        }
    }

    public class PathProbe
    {
        private readonly Vector3[] points;
        private readonly float[] cumulative;

        public PathProbe(List<Vector3> path)
        {
            points = path.ToArray();
            cumulative = new float[points.Length];
            for (int i = 1; i < points.Length; i++)
                cumulative[i] = cumulative[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }

        public float Length => cumulative[cumulative.Length - 1];

        public void Closest(Vector2 point, out float distance, out float along, out float height, out float side)
        {
            distance = float.PositiveInfinity;
            along = 0f;
            height = points[0].y;
            side = 1f;

            for (int i = 0; i < points.Length - 1; i++)
            {
                var a = new Vector2(points[i].x, points[i].z);
                var b = new Vector2(points[i + 1].x, points[i + 1].z);
                Vector2 segment = b - a;
                float lengthSqr = segment.sqrMagnitude;
                float t = lengthSqr < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSqr);
                Vector2 nearest = a + segment * t;
                float d = Vector2.Distance(point, nearest);
                if (d >= distance)
                    continue;

                distance = d;
                along = Mathf.Lerp(cumulative[i], cumulative[i + 1], t);
                height = Mathf.Lerp(points[i].y, points[i + 1].y, t);
                var right = new Vector2(segment.y, -segment.x);
                side = Vector2.Dot(point - nearest, right) >= 0f ? 1f : -1f;
            }
        }
    }
}
