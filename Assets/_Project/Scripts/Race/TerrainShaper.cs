using System.Collections.Generic;
using UnityEngine;

namespace Rush.Race
{
    [RequireComponent(typeof(Terrain))]
    public class TerrainShaper : MonoBehaviour
    {
        [SerializeField] private Transform pathRoot;

        [Header("Corridor (where the player runs)")]
        [SerializeField, Min(1f)] private float laneHalfWidth = 18f;
        [SerializeField, Min(0.1f)] private float laneBlend = 35f;
        [SerializeField, Min(0f)] private float rollingHeight = 1.5f;
        [SerializeField, Min(0.0001f)] private float rollingScale = 0.05f;

        [Header("Hills (around the corridor)")]
        [SerializeField, Min(0f)] private float hillHeight = 25f;
        [SerializeField, Min(0.0001f)] private float hillScale = 0.008f;
        [SerializeField] private int seed = 7;

        [Header("Painting")]
        [SerializeField] private int grassLayer = 0;
        [SerializeField] private int dirtLayer = 1;
        [SerializeField, Range(0f, 90f)] private float dirtSlopeStart = 22f;
        [SerializeField, Range(0f, 90f)] private float dirtSlopeFull = 38f;

        [Header("Grass (Terrain Details)")]
        [SerializeField] private int grassDetailLayer = 0;

        [SerializeField, Range(0, 255)] private int grassDensity = 255;

        [SerializeField, Range(0f, 90f)] private float grassMaxSlope = 30f;

        [ContextMenu("Shape Terrain")]
        private void ShapeTerrain()
        {
            Terrain terrain = GetComponent<Terrain>();
            TerrainData data = terrain.terrainData;

            List<Vector3> path = GetPath();
            if(path.Count < 2)
            {
                Debug.LogWarning("TerrainShaper: Path Root needs at least 2 waypoints.");
                return;
            }

            RecordUndo(data, "Shape Terrain");

            int resolution = data.heightmapResolution;
            Vector3 size = data.size;
            Vector3 origin = terrain.transform.position;
            float offset = seed * 137.13f;
            var heights = new float[resolution, resolution];

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float worldX = origin.x + x / (resolution - 1f) * size.x;
                    float worldZ = origin.z + z / (resolution - 1f) * size.z;

                    ClosestOnPath(new Vector2(worldX, worldZ), path, out float distance, out float pathY);

                    float laneHeight = pathY - origin.y;

                    float rolling = (Mathf.PerlinNoise((worldX + offset) * rollingScale, (worldZ + offset) * rollingScale) - 0.5f) * 2f * rollingHeight;

                    float hills = (Mathf.PerlinNoise((worldX + offset) * hillScale, (worldZ + offset) * hillScale) * 0.7f + Mathf.PerlinNoise((worldX - offset) * hillScale * 3f, (worldZ - offset) * hillScale * 3f) * 0.3f) * hillHeight;

                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(laneHalfWidth, laneHalfWidth + laneBlend, distance));

                    float height = laneHeight + rolling + hills * t;

                    heights[z, x] = Mathf.Clamp01(height / size.y);
                }
            }

            data.SetHeights(0, 0, heights);
            MarkDirty(data);
        }

        [ContextMenu("Paint By Slope")]
        private void PaintBySlope()
        {
            TerrainData data = GetComponent<Terrain>().terrainData;
            int layers = data.alphamapLayers;
            if (layers <= Mathf.Max(grassLayer, dirtLayer))
            {
                Debug.LogWarning("TerrainShaper: add the grass and dirt Terrain Layers first");
                return;
            }

            RecordUndo(data, "Paint By Slope");

            int resolution = data.alphamapResolution;
            var alphas = new float[resolution, resolution, layers];

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float steepness = data.GetSteepness(x / (resolution - 1f), z / (resolution - 1f));
                    float dirt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dirtSlopeStart, dirtSlopeFull, steepness));

                    alphas[z, x, grassLayer] = 1f - dirt;
                    alphas[z, x, dirtLayer] = dirt;
                }
            }

            data.SetAlphamaps(0, 0, alphas);
            MarkDirty(data);
        }

        [ContextMenu("Fill Grass")]
        private void FillGrass()
        {
            TerrainData data = GetComponent<Terrain>().terrainData;
            if (data.detailPrototypes.Length <= grassDetailLayer)
            {
                Debug.LogWarning("TerrainShaper: add the grass in Paint Details > Edit Details first.");
                return;
            }

            RecordUndo(data, "Fill Grass");

            int width = data.detailWidth;
            int height = data.detailHeight;
            var density = new int[height, width];

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float steepness = data.GetSteepness(x / (width - 1f), z / (height - 1f));
                    density[z, x] = steepness <= grassMaxSlope ? grassDensity : 0;
                }
            }

            data.SetDetailLayer(0, 0, grassDetailLayer, density);
            MarkDirty(data);
        }

        private List<Vector3> GetPath()
        {
            var points = new List<Vector3>();
            if (pathRoot == null)
                return points;

            for (int i = 0; i < pathRoot.childCount; i++)
            {
                points.Add(pathRoot.GetChild(i).position);
            }
            return points;
        }

        internal static void ClosestOnPath(Vector2 point, List<Vector3> path, out float distance, out float height)
        {
            distance = float.PositiveInfinity;
            height = path[0].y;

            for(int i = 0; i < path.Count - 1; i++)
            {
                Vector2 a = new Vector2(path[i].x, path[i].z);
                Vector2 b = new Vector2(path[i + 1].x, path[i + 1].z);
                Vector2 segment = b - a;
                float legthSqr = segment.sqrMagnitude;
                float t  = legthSqr < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, segment) / legthSqr);

                float d = Vector2.Distance(point, a + segment * t);
                if(d < distance)
                {
                    distance = d;
                    height = Mathf.Lerp(path[i].y, path[i + 1].y, t);
                }
            }
        }

        private static void RecordUndo(TerrainData data, string label)
        {
        #if UNITY_EDITOR 
            UnityEditor.Undo.RegisterCompleteObjectUndo(data, label);
        #endif
        }

        private static void MarkDirty(TerrainData data)
        {
        #if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(data);
        #endif
        }
    }
}
