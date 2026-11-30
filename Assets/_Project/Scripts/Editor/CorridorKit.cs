using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Rush.EditorTools
{
    public struct TerrainStyle
    {
        public float shoulder;
        public float openBlend;
        public float rollingHeight;
        public float rollingScale;
        public float hillHeight;
        public float hillScale;
        public int seed;
        public float wallHeight;
        public float wallRun;
        public float dropFloor;
        public float dropReach;
    }

    public struct Bridge
    {
        public Vector3 start;
        public Vector3 end;
        public float halfTop;
        public float slopeRun;
        public (float at, float width)[] gaps;

        public bool Exists => halfTop > 0f;

        public float Length => Vector2.Distance(Flat(start), Flat(end));

        public float Distance(Vector2 point, out float t)
        {
            t = 0f;
            if (!Exists)
                return float.PositiveInfinity;

            Vector2 a = Flat(start);
            Vector2 b = Flat(end);
            Vector2 segment = b - a;
            float lengthSqr = segment.sqrMagnitude;
            t = lengthSqr < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSqr);
            return Vector2.Distance(point, a + segment * t);
        }

        public bool InGap(float t)
        {
            if (gaps == null)
                return false;

            float along = t * Length;
            foreach (var gap in gaps)
            {
                if (Mathf.Abs(along - gap.at * Length) < gap.width * 0.5f)
                    return true;
            }
            return false;
        }

        public Vector3 PointAt(float t) => Vector3.Lerp(start, end, t);

        private static Vector2 Flat(Vector3 point) => new Vector2(point.x, point.z);
    }

    public struct FrameSpec
    {
        public GameObject prefab;
        public float minHeight;
        public float maxHeight;
        public float minEdge;
        public float maxEdge;
        public float spacing;
        public float keep;
        public int maxCount;
        public bool wallsOnly;
        public bool removeColliders;

        public FrameSpec(GameObject prefab, float minHeight, float maxHeight, float minEdge, float maxEdge,
                         float spacing, float keep, int maxCount, bool wallsOnly = false, bool removeColliders = true)
        {
            this.prefab = prefab;
            this.minHeight = minHeight;
            this.maxHeight = maxHeight;
            this.minEdge = minEdge;
            this.maxEdge = maxEdge;
            this.spacing = spacing;
            this.keep = keep;
            this.maxCount = maxCount;
            this.wallsOnly = wallsOnly;
            this.removeColliders = removeColliders;
        }
    }

    public static class CorridorKit
    {
        public static void Sculpt(Terrain terrain, PathProbe probe, Corridor corridor, TerrainStyle style)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            Vector3 size = data.size;
            Vector3 origin = terrain.transform.position;
            float offset = style.seed * 137.13f;
            var heights = new float[resolution, resolution];

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float worldX = origin.x + x / (resolution - 1f) * size.x;
                    float worldZ = origin.z + z / (resolution - 1f) * size.z;
                    probe.Closest(new Vector2(worldX, worldZ), out float distance, out float along, out float pathY, out float side);
                    CorridorSample sample = corridor.Sample(along);
                    SideMix mix = side < 0f ? sample.left : sample.right;

                    float rolling = (Mathf.PerlinNoise((worldX + offset) * style.rollingScale, (worldZ + offset) * style.rollingScale) - 0.5f) * 2f * style.rollingHeight;
                    float hills = (Mathf.PerlinNoise((worldX + offset) * style.hillScale, (worldZ + offset) * style.hillScale) * 0.7f
                                 + Mathf.PerlinNoise((worldX - offset) * style.hillScale * 3f, (worldZ - offset) * style.hillScale * 3f) * 0.3f) * style.hillHeight;
                    float rock = Mathf.PerlinNoise((worldX - offset) * 0.06f, (worldZ + offset) * 0.06f);
                    float half = sample.halfWidth;

                    float height = 0f;
                    if (mix.open > 0f)
                        height += mix.open * OpenHeight(distance, half, pathY, rolling, hills, style);
                    if (mix.wall > 0f)
                        height += mix.wall * WallHeight(distance, half, pathY, rolling, hills, rock, style);
                    if (mix.drop > 0f)
                        height += mix.drop * DropHeight(distance, half, pathY, rolling, hills, style);

                    heights[z, x] = Mathf.Clamp01((height - origin.y) / size.y);
                }
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        private static float OpenHeight(float distance, float half, float pathY, float rolling, float hills, TerrainStyle style)
        {
            float edge = half + style.shoulder;
            float shoulder = Ramp(half, edge, distance);
            float outer = Ramp(edge, edge + style.openBlend, distance);
            return pathY + rolling * (0.25f * shoulder + 0.75f * outer) + hills * outer;
        }

        private static float WallHeight(float distance, float half, float pathY, float rolling, float hills, float rock, TerrainStyle style)
        {
            float foot = half + 0.5f;
            float top = foot + style.wallRun;
            float rise = style.wallHeight * (0.7f + 0.6f * rock) * Ramp(foot, top, distance);
            float outer = Ramp(top, top + style.openBlend, distance);
            return pathY + rise + (hills + rolling) * outer;
        }

        private static float DropHeight(float distance, float half, float pathY, float rolling, float hills, TerrainStyle style)
        {
            float drop = Ramp(half + 0.3f, half + 3f, distance);
            float height = Mathf.Lerp(pathY, style.dropFloor, drop);
            float back = Ramp(half + style.dropReach, half + style.dropReach + style.openBlend, distance);
            return Mathf.Lerp(height, pathY + hills + rolling, back);
        }

        public static void RaiseEdges(Terrain terrain, float zone, float ridgeY, float ridgeNoise, int seed)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            Vector3 size = data.size;
            Vector3 origin = terrain.transform.position;
            float offset = seed * 91.7f;

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f);
                    float v = z / (resolution - 1f);
                    float toEdge = Mathf.Min(Mathf.Min(u, 1f - u) * size.x, Mathf.Min(v, 1f - v) * size.z);
                    float edge = 1f - Ramp(0f, zone, toEdge);
                    if (edge <= 0f)
                        continue;

                    float worldX = origin.x + u * size.x;
                    float worldZ = origin.z + v * size.z;
                    float target = ridgeY + Mathf.PerlinNoise((worldX + offset) * 0.025f, (worldZ - offset) * 0.025f) * ridgeNoise;
                    float current = origin.y + heights[z, x] * size.y;
                    float raised = Mathf.Max(current, Mathf.Lerp(current, target, edge));
                    heights[z, x] = Mathf.Clamp01((raised - origin.y) / size.y);
                }
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        public static void Cone(Terrain terrain, Vector3 center, float radius, float peakY, float baseY, float craterRadius, float craterDepth)
        {
            ModifyHeights(terrain, center, radius, (world, current) =>
            {
                float distance = Vector2.Distance(world, new Vector2(center.x, center.z));
                if (distance >= radius)
                    return current;

                float cone = Mathf.Lerp(peakY, baseY, Mathf.Pow(distance / radius, 0.75f));
                if (distance < craterRadius)
                    cone = peakY - craterDepth * (1f - Mathf.Pow(distance / craterRadius, 2f));
                return Mathf.Max(current, cone);
            });
        }

        public static void BuildBridge(Terrain terrain, Bridge bridge)
        {
            if (!bridge.Exists)
                return;

            Vector3 middle = (bridge.start + bridge.end) * 0.5f;
            float reach = bridge.Length * 0.5f + bridge.halfTop + bridge.slopeRun + 2f;
            ModifyHeights(terrain, middle, reach, (world, current) =>
            {
                float distance = bridge.Distance(world, out float t);
                if (distance > bridge.halfTop + bridge.slopeRun || bridge.InGap(t))
                    return current;

                float top = bridge.PointAt(t).y;
                if (top <= current)
                    return current;

                float weight = Ramp(bridge.halfTop + bridge.slopeRun, bridge.halfTop, distance);
                return Mathf.Lerp(current, top, weight);
            });
        }

        public static void BuildRoute(Terrain terrain, Bridge route, System.Func<float, float> rise)
        {
            if (!route.Exists)
                return;

            Vector3 middle = (route.start + route.end) * 0.5f;
            float reach = route.Length * 0.5f + route.halfTop + route.slopeRun + 2f;
            ModifyHeights(terrain, middle, reach, (world, current) =>
            {
                float distance = route.Distance(world, out float t);
                if (distance > route.halfTop + route.slopeRun)
                    return current;

                float top = route.PointAt(t).y + rise(t);
                float weight = Ramp(route.halfTop + route.slopeRun, route.halfTop, distance);
                return Mathf.Lerp(current, top, weight);
            });
        }

        public static float TrailWeight(Vector2 world, PathProbe probe, Corridor corridor, Bridge bridge, float maxTrailHalf)
        {
            probe.Closest(world, out float distance, out float along, out _, out _);
            float half = Mathf.Min(corridor.Sample(along).halfWidth, maxTrailHalf);
            float wobble = (Mathf.PerlinNoise(world.x * 0.18f, world.y * 0.18f) - 0.5f) * 1.6f;
            float path = Ramp(half + 0.6f + wobble, half - 0.8f + wobble, distance);

            float onBridge = bridge.Distance(world, out float t);
            if (!bridge.InGap(t))
                path = Mathf.Max(path, Ramp(bridge.halfTop + 0.4f, bridge.halfTop - 1f, onBridge));
            return path;
        }

        private delegate float HeightRule(Vector2 world, float current);

        private static void ModifyHeights(Terrain terrain, Vector3 center, float radius, HeightRule rule)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;

            int minX = Mathf.Clamp(Mathf.FloorToInt((center.x - radius - origin.x) / size.x * (resolution - 1)), 0, resolution - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((center.x + radius - origin.x) / size.x * (resolution - 1)), 0, resolution - 1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt((center.z - radius - origin.z) / size.z * (resolution - 1)), 0, resolution - 1);
            int maxZ = Mathf.Clamp(Mathf.CeilToInt((center.z + radius - origin.z) / size.z * (resolution - 1)), 0, resolution - 1);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var world = new Vector2(origin.x + x / (resolution - 1f) * size.x, origin.z + z / (resolution - 1f) * size.z);
                    float current = origin.y + heights[z, x] * size.y;
                    float next = rule(world, current);
                    heights[z, x] = Mathf.Clamp01((next - origin.y) / size.y);
                }
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        public static void Paint(Terrain terrain, PathProbe probe, Corridor corridor, Bridge bridge,
                                 TerrainLayer ground, TerrainLayer steep, TerrainLayer trail, float steepStart, float steepFull,
                                 float maxTrailHalf = float.MaxValue)
        {
            TerrainData data = terrain.terrainData;
            data.terrainLayers = new[] { ground, steep, trail };

            int resolution = data.alphamapResolution;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            var alphas = new float[resolution, resolution, 3];

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f);
                    float v = z / (resolution - 1f);
                    var world = new Vector2(origin.x + u * size.x, origin.z + v * size.z);

                    float path = TrailWeight(world, probe, corridor, bridge, maxTrailHalf);
                    float rock = Ramp(steepStart, steepFull, data.GetSteepness(u, v));
                    float trailWeight = path * (1f - rock);
                    alphas[z, x, 0] = Mathf.Max(0f, 1f - trailWeight - rock);
                    alphas[z, x, 1] = rock;
                    alphas[z, x, 2] = trailWeight;
                }
            }

            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);
        }

        public static int Frame(Terrain terrain, PathProbe probe, Corridor corridor, Bridge bridge, float floorLevel,
                                int seed, Transform root, List<FrameSpec> specs)
        {
            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            var random = new System.Random(seed);
            int total = 0;

            foreach (FrameSpec spec in specs)
            {
                if (spec.prefab == null)
                    continue;

                Bounds bounds = LevelKit.PrefabBounds(spec.prefab);
                float clusterOffset = (float)random.NextDouble() * 500f;
                float footprint = Mathf.Max(bounds.extents.x, bounds.extents.z) / Mathf.Max(0.01f, bounds.size.y) * 0.7f;
                var candidates = new List<(Vector3 ground, float height, float yaw)>();

                for (float gz = 0f; gz < size.z; gz += spec.spacing)
                {
                    for (float gx = 0f; gx < size.x; gx += spec.spacing)
                    {
                        float worldX = origin.x + gx + (float)random.NextDouble() * spec.spacing;
                        float worldZ = origin.z + gz + (float)random.NextDouble() * spec.spacing;
                        float scaleRoll = (float)random.NextDouble();
                        float yaw = (float)random.NextDouble() * 360f;

                        if (Mathf.PerlinNoise(worldX * 0.035f + clusterOffset, worldZ * 0.035f - clusterOffset) < spec.keep)
                            continue;

                        var world = new Vector2(worldX, worldZ);
                        probe.Closest(world, out float distance, out float along, out _, out float side);
                        CorridorSample sample = corridor.Sample(along);
                        float height = Mathf.Lerp(spec.minHeight, spec.maxHeight, scaleRoll);
                        float edge = distance - sample.halfWidth;
                        if (edge - footprint * height < spec.minEdge || edge > spec.maxEdge)
                            continue;

                        SideMix mix = side < 0f ? sample.left : sample.right;
                        if (spec.wallsOnly ? mix.wall < 0.6f : mix.wall > 0.6f && edge < 12f)
                            continue;

                        if (bridge.Distance(world, out _) < bridge.halfTop + bridge.slopeRun + 2f)
                            continue;

                        Vector3 ground = LevelKit.OnTerrain(terrain, new Vector3(worldX, 0f, worldZ));
                        if (ground.y < floorLevel + 1f)
                            continue;

                        float u = (worldX - origin.x) / size.x;
                        float v = (worldZ - origin.z) / size.z;
                        if (!spec.wallsOnly && data.GetSteepness(u, v) > 38f)
                            continue;

                        candidates.Add((ground, height, yaw));
                    }
                }

                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                }

                int count = Mathf.Min(spec.maxCount, candidates.Count);
                for (int i = 0; i < count; i++)
                {
                    var (ground, height, yaw) = candidates[i];
                    float scale = height / Mathf.Max(0.01f, bounds.size.y);
                    GameObject instance = LevelKit.Spawn(spec.prefab, root);
                    instance.transform.localScale = Vector3.one * scale;
                    float sink = spec.wallsOnly ? 0.2f : 0.12f;
                    instance.transform.SetPositionAndRotation(
                        ground - Vector3.up * (bounds.min.y * scale + sink * height),
                        Quaternion.Euler(0f, yaw, 0f));
                    if (spec.removeColliders)
                        LevelKit.RemoveColliders(instance);
                }

                total += count;
            }

            return total;
        }

        public static void SetGooWidth(float width)
        {
            var goo = Object.FindAnyObjectByType<Rush.Presentation.GooWave>();
            if (goo == null)
                return;

            var so = new SerializedObject(goo);
            so.FindProperty("width").floatValue = width;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static float Ramp(float from, float to, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
        }
    }
}
