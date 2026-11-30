using UnityEngine;
using System.Collections.Generic;

namespace Rush.Race
{
    [System.Serializable]
    public class ScatterEntry
    {
        public GameObject prefab;
        public int count = 50;
        public float minScale = 0.8f;
        public float maxScale = 1.3f;
        public float minPathDistance = 12f;
        public bool removeColliders = false;
    }

    public class VegetationScatter : MonoBehaviour
    {
        [SerializeField] private Terrain terrain;
        [SerializeField] private Transform pathRoot;
        [SerializeField] private List<ScatterEntry> entries = new List<ScatterEntry>();
        [SerializeField] private int seed = 11;
        [SerializeField, Min(1f)] private float maxPathDistance = 120f;
        [SerializeField, Range(0f, 90f)] private float maxSlope = 35f;

        [ContextMenu("Scatter")]
        private void Scatter()
        {
            ClearScatter();

            List<Vector3> path = GetPath();
            if(terrain == null || path.Count < 2)
            {
                Debug.LogWarning("VegetationScatter: set the Terrain and a Path Root with at least 2 waypoints.");
                return;
            }

            Transform root = GetOrCreateRoot();
            TerrainData data = terrain.terrainData;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;

            var random = new System.Random(seed);

            foreach(ScatterEntry entry in entries)
            {
                if (entry.prefab == null)
                    continue;

                int placed = 0;
                int attempts = 0;

                while (placed < entry.count && attempts < entry.count * 30)
                {
                    attempts++;

                    float u = (float)random.NextDouble();
                    float v = (float)random.NextDouble();
                    float worldX = origin.x + u * size.x;
                    float worldZ = origin.z + v * size.z;

                    TerrainShaper.ClosestOnPath(new Vector2(worldX, worldZ), path, out float distance, out _);
                    if (distance < entry.minPathDistance || distance > maxPathDistance)
                        continue;

                    if (data.GetSteepness(u, v) > maxSlope)
                        continue;

                    float worldY = origin.y + terrain.SampleHeight(new Vector3(worldX, 0f, worldZ));

                    GameObject instance = CreateInstance(entry.prefab, root);
                    instance.transform.position = new Vector3(worldX, worldY, worldZ);
                    instance.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
                    float scale = Mathf.Lerp(entry.minScale, entry.maxScale, (float)random.NextDouble());
                    instance.transform.localScale = Vector3.one * scale;

                    if (entry.removeColliders)
                    {
                        foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                            DestroyImmediate(collider);
                    }

                    placed++;
                }
            }

            MarkSceneDirty();
        }

        [ContextMenu("Clear Scatter")]
        private void ClearScatter()
        {
            Transform root = transform.Find("Scattered");

            if(root != null)
            {
                for (int i = root.childCount - 1; i >= 0; i--)
                    DestroyImmediate(root.GetChild(i).gameObject);
            }

            MarkSceneDirty();
        }

        private static GameObject CreateInstance(GameObject prefab, Transform parent)
        {
#if UNITY_EDITOR
            var linked = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
            if (linked != null)
                return linked;
#endif
            return Instantiate(prefab, parent);
        }

        private Transform GetOrCreateRoot()
        {
            Transform existing = transform.Find("Scattered");
            if (existing != null)
                return existing;

            var root = new GameObject("Scattered");
            root.transform.SetParent(transform, false);
            return root.transform;
        }

        private List<Vector3> GetPath()
        {
            var points = new List<Vector3>();
            if (pathRoot == null)
                return points;

            for (int i = 0; i < pathRoot.childCount; i++)
                points.Add(pathRoot.GetChild(i).position);

            return points;
        }

        private void MarkSceneDirty()
        {
        #if UNITY_EDITOR

            if(!Application.isPlaying)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);

        #endif
        }
    }
}
