using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Rush.Movement;
using Rush.Race;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Rush.EditorTools
{
    public static class MeadowLevelBuilder
    {
        private const string SourceScene = "Assets/_Project/Scenes/Level1_Nature.unity";
        private const string TargetScene = "Assets/_Project/Scenes/Level1_Meadow.unity";
        private const string DataFolder = "Assets/_Project/Data/Meadow";
        private const string Ghibli = "GHIBLI";
        private const string Toon = "Toon Environments";
        private const string ParticlesUnlitGuid = "e823cd5b5d27c0f4b8256e7c12ee3e6d";

        private static readonly (float length, float slope, float turn)[] Course =
        {
            (25f, 0f, 0f),
            (30f, -10f, 0f),
            (12f, 12f, 10f),
            (20f, -14f, 0f),
            (15f, 6f, 0f),
            (15f, -8f, -20f),
            (15f, 8f, 0f),
            (10f, 16f, 0f),
            (25f, -16f, 15f),
            (12f, 10f, 0f),
            (15f, -12f, 15f),
            (12f, 8f, 0f),
            (12f, -8f, 0f),
            (30f, -12f, -15f),
            (12f, 8f, 0f),
            (15f, -6f, 0f),
            (20f, 6f, 0f),
            (25f, 0f, 0f),
        };

        [MenuItem("Rush/Levels/Build Level 1 - Meadow")]
        public static void Build()
        {
            if (!File.Exists(TargetScene) && !File.Exists(SourceScene))
            {
                EditorUtility.DisplayDialog("Meadow builder", $"Scene not found: {SourceScene}", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(TargetScene) &&
                !EditorUtility.DisplayDialog("Meadow builder", "Level1_Meadow already exists. Rebuild it?", "Rebuild", "Cancel"))
                return;

            if (!File.Exists(TargetScene))
                AssetDatabase.CopyAsset(SourceScene, TargetScene);

            EnsureFolder(DataFolder);
            MeadowLevelSettings settings = MeadowLevelSettings.LoadOrCreate();
            var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

            try
            {
                EditorUtility.DisplayProgressBar("Meadow builder", "Materials", 0.05f);
                ConvertToonMaterials();
                PrepareGhibliMaterials();

                EditorUtility.DisplayProgressBar("Meadow builder", "Course", 0.15f);
                Transform waypoints = BuildCourse();
                List<Vector3> path = ReadPath(waypoints);

                EditorUtility.DisplayProgressBar("Meadow builder", "Terrain", 0.3f);
                Terrain terrain = PrepareTerrain(path, settings);
                ShapeTerrain(terrain, settings);
                AddMounds(terrain, path, settings);
                ApplyEdgeFalloff(terrain, settings);
                PaintGround(terrain);

                EditorUtility.DisplayProgressBar("Meadow builder", "Grass and flowers", 0.5f);
                PlantDetails(terrain);

                EditorUtility.DisplayProgressBar("Meadow builder", "Trees and rocks", 0.65f);
                ScatterVegetation(terrain, waypoints, settings);
                BuildLandmarks(terrain, path);
                BuildClouds(path);

                EditorUtility.DisplayProgressBar("Meadow builder", "Light and sky", 0.85f);
                SetupLighting();
                SetupPostProcessing();
                SetupMagicMotes();
                PlacePlayer(terrain, path);

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log("Meadow builder: Level1_Meadow built and saved.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static void ConvertToonMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string guid in AssetDatabase.FindAssets("t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains(Toon))
                    continue;

                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null || material.shader.name != "Standard")
                    continue;

                Texture mainTexture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;

                material.shader = lit;
                material.SetTexture("_BaseMap", mainTexture);
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.05f);
                EditorUtility.SetDirty(material);
            }
        }

        private static readonly string[] WindProperties =
            { "_Wind_Strength", "_Wind_Strenght", "_Wind_Speed", "_Wind_Speed_1", "_Wind_Density" };

        private static void PrepareGhibliMaterials()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.Contains(Ghibli))
                    continue;

                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                    continue;

                material.enableInstancing = true;

                foreach (string property in WindProperties)
                {
                    if (material.HasProperty(property))
                        material.SetFloat(property, 0f);
                }

                string file = Path.GetFileNameWithoutExtension(path);
                bool smallPlant = file.StartsWith("Grass") || file.StartsWith("Flower") || file.StartsWith("Shrub");
                if (smallPlant)
                    material.SetShaderPassEnabled("ShadowCaster", false);

                EditorUtility.SetDirty(material);
            }
        }

        private static Transform BuildCourse()
        {
            var builder = Object.FindAnyObjectByType<TrackBuilder>();
            var so = new SerializedObject(builder);
            so.FindProperty("buildPieces").boolValue = false;

            SerializedProperty segments = so.FindProperty("segments");
            segments.ClearArray();
            foreach (var stretch in Course)
            {
                segments.InsertArrayElementAtIndex(segments.arraySize);
                SerializedProperty element = segments.GetArrayElementAtIndex(segments.arraySize - 1);
                element.FindPropertyRelative("length").floatValue = stretch.length;
                element.FindPropertyRelative("slope").floatValue = stretch.slope;
                element.FindPropertyRelative("turn").floatValue = stretch.turn;
                element.FindPropertyRelative("gapBefore").floatValue = 0f;
                element.FindPropertyRelative("width").floatValue = 8f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            Invoke(builder, "BuildTrack");
            return builder.transform.Find("Waypoints");
        }

        private static Terrain PrepareTerrain(List<Vector3> path, MeadowLevelSettings settings)
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            string source = AssetDatabase.GetAssetPath(terrain.terrainData);
            string target = $"{DataFolder}/Level1_Meadow_Terrain.asset";

            if (source != target)
            {
                if (!File.Exists(target))
                    AssetDatabase.CopyAsset(source, target);

                var data = AssetDatabase.LoadAssetAtPath<TerrainData>(target);
                terrain.terrainData = data;
                terrain.GetComponent<TerrainCollider>().terrainData = data;
            }

            Vector3 min = path[0];
            Vector3 max = path[0];
            foreach (Vector3 point in path)
            {
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            float margin = settings.worldMargin;
            terrain.terrainData.size = new Vector3(max.x - min.x + margin * 2f, 120f, max.z - min.z + margin * 2f);
            terrain.transform.position = new Vector3(min.x - margin, -50f, min.z - margin);
            terrain.detailObjectDistance = 70f;
            terrain.detailObjectDensity = 1f;
            terrain.heightmapPixelError = 4f;
            return terrain;
        }

        private static void ShapeTerrain(Terrain terrain, MeadowLevelSettings settings)
        {
            var shaper = terrain.GetComponent<TerrainShaper>();
            var so = new SerializedObject(shaper);
            so.FindProperty("laneHalfWidth").floatValue = settings.laneHalfWidth;
            so.FindProperty("laneBlend").floatValue = settings.laneBlend;
            so.FindProperty("rollingHeight").floatValue = settings.rollingHeight;
            so.FindProperty("rollingScale").floatValue = settings.rollingScale;
            so.FindProperty("hillHeight").floatValue = settings.hillHeight;
            so.FindProperty("hillScale").floatValue = settings.hillScale;
            so.FindProperty("seed").intValue = settings.terrainSeed;
            so.ApplyModifiedPropertiesWithoutUndo();

            Invoke(shaper, "ShapeTerrain");
        }

        private static void AddMounds(Terrain terrain, List<Vector3> path, MeadowLevelSettings settings)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            var random = new System.Random(settings.moundSeed);
            float start = 22f;
            float end = PathLength(path) - 28f;

            if (settings.moundCount > 0)
            {
                float spacing = (end - start) / settings.moundCount;
                for (int i = 0; i < settings.moundCount; i++)
                {
                    float along = start + spacing * (i + 0.5f) + ((float)random.NextDouble() - 0.5f) * spacing * 0.6f;
                    float side = ((float)random.NextDouble() * 2f - 1f) * settings.moundSideOffset;
                    StampMound(terrain, heights, OffsetFromPath(path, along, side), settings, random);
                }
            }

            for (int i = 0; i < settings.fieldMoundCount; i++)
            {
                float along = Mathf.Lerp(start, end, (float)random.NextDouble());
                float side = ((float)random.NextDouble() * 2f - 1f) * Mathf.Max(0f, Mathf.Min(settings.fieldMoundSpread, settings.worldMargin - settings.edgeFalloff));
                StampMound(terrain, heights, OffsetFromPath(path, along, side), settings, random);
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        private static void ApplyEdgeFalloff(Terrain terrain, MeadowLevelSettings settings)
        {
            if (settings.edgeFalloff <= 0f)
                return;

            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            Vector3 size = data.size;

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f);
                    float v = z / (resolution - 1f);
                    float toEdge = Mathf.Min(Mathf.Min(u, 1f - u) * size.x, Mathf.Min(v, 1f - v) * size.z);
                    heights[z, x] *= Mathf.SmoothStep(0f, 1f, toEdge / settings.edgeFalloff);
                }
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        private static void StampMound(Terrain terrain, float[,] heights, Vector3 center,
                                       MeadowLevelSettings settings, System.Random random)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;

            float radius = Mathf.Lerp(settings.moundRadiusMin, settings.moundRadiusMax, (float)random.NextDouble());
            float height = Mathf.Lerp(settings.moundHeightMin, settings.moundHeightMax, (float)random.NextDouble());
            height = Mathf.Min(height, radius * settings.moundMaxSteepness);

            int minX = Mathf.Clamp(Mathf.FloorToInt((center.x - radius - origin.x) / size.x * (resolution - 1)), 0, resolution - 1);
            int maxX = Mathf.Clamp(Mathf.CeilToInt((center.x + radius - origin.x) / size.x * (resolution - 1)), 0, resolution - 1);
            int minZ = Mathf.Clamp(Mathf.FloorToInt((center.z - radius - origin.z) / size.z * (resolution - 1)), 0, resolution - 1);
            int maxZ = Mathf.Clamp(Mathf.CeilToInt((center.z + radius - origin.z) / size.z * (resolution - 1)), 0, resolution - 1);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float worldX = origin.x + x / (resolution - 1f) * size.x;
                    float worldZ = origin.z + z / (resolution - 1f) * size.z;
                    float distance = Vector2.Distance(new Vector2(worldX, worldZ), new Vector2(center.x, center.z));
                    if (distance >= radius)
                        continue;

                    float bump = height * 0.5f * (1f + Mathf.Cos(Mathf.PI * distance / radius));
                    heights[z, x] = Mathf.Clamp01(heights[z, x] + bump / size.y);
                }
            }
        }

        private static void PaintGround(Terrain terrain)
        {
            TerrainData data = terrain.terrainData;
            data.terrainLayers = new[]
            {
                MakeLayer("Meadow_Grass", "Grass_ground_Base_Color", "Grass_ground_Normal", 10f),
                MakeLayer("Meadow_Moss", "Mossy_Base_Color", "Mossy_Normal", 8f),
            };

            int resolution = data.alphamapResolution;
            var alphas = new float[resolution, resolution, 2];
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;

            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f);
                    float v = z / (resolution - 1f);
                    float steepness = data.GetSteepness(u, v);
                    float moss = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 36f, steepness));

                    alphas[z, x, 0] = 1f - moss;
                    alphas[z, x, 1] = moss;
                }
            }

            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);
        }

        private static void PlantDetails(Terrain terrain)
        {
            string[] grassNames = { "Gras_01", "Gras_02", "Gras_03" };
            string[] flowerNames = { "Flower_01_1", "Flower_02_1", "Flower_03_1", "Flower_04_1", "Flower_05_1" };

            var prototypes = new List<DetailPrototype>();
            foreach (string name in grassNames)
                prototypes.Add(MakeDetail(Prefab(name, Ghibli), 0.9f, 1.3f, 0.6f));
            foreach (string name in flowerNames)
                prototypes.Add(MakeDetail(Prefab(name, Ghibli), 0.8f, 1.2f, 0.25f));

            TerrainData data = terrain.terrainData;
            data.SetDetailScatterMode(DetailScatterMode.CoverageMode);
            data.SetDetailResolution(1024, 32);
            data.detailPrototypes = prototypes.ToArray();

            int width = data.detailWidth;
            int height = data.detailHeight;
            Vector3 origin = terrain.transform.position;
            Vector3 size = data.size;
            var layers = new int[prototypes.Count][,];
            for (int i = 0; i < layers.Length; i++)
                layers[i] = new int[height, width];

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = x / (width - 1f);
                    float v = z / (height - 1f);
                    var world = new Vector2(origin.x + u * size.x, origin.z + v * size.z);

                    float open = 1f - Mathf.InverseLerp(30f, 40f, data.GetSteepness(u, v));
                    if (open <= 0.01f)
                        continue;

                    float mix = Mathf.PerlinNoise(world.x * 0.02f + 31f, world.y * 0.02f + 17f);
                    layers[0][z, x] = Coverage(open * (1f - Mathf.Abs(mix - 0.2f) * 1.6f));
                    layers[1][z, x] = Coverage(open * (1f - Mathf.Abs(mix - 0.5f) * 1.6f));
                    layers[2][z, x] = Coverage(open * (1f - Mathf.Abs(mix - 0.8f) * 1.6f));

                    for (int f = 0; f < flowerNames.Length; f++)
                    {
                        float patch = Mathf.PerlinNoise(world.x * 0.035f + f * 57f, world.y * 0.035f + f * 91f);
                        layers[3 + f][z, x] = Coverage(open * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.78f, patch)));
                    }
                }
            }

            for (int i = 0; i < layers.Length; i++)
                data.SetDetailLayer(0, 0, i, layers[i]);
            EditorUtility.SetDirty(data);
        }

        private static DetailPrototype MakeDetail(GameObject prefab, float min, float max, float density)
        {
            return new DetailPrototype
            {
                prototype = prefab,
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                minWidth = min,
                maxWidth = max,
                minHeight = min,
                maxHeight = max,
                density = density,
                alignToGround = 1f,
                noiseSpread = 0.2f,
                healthyColor = Color.white,
                dryColor = Color.white,
            };
        }

        private static int Coverage(float amount) => Mathf.RoundToInt(Mathf.Clamp01(amount) * 255f);

        private static void ScatterVegetation(Terrain terrain, Transform waypoints, MeadowLevelSettings settings)
        {
            var scatter = Object.FindAnyObjectByType<VegetationScatter>();
            var so = new SerializedObject(scatter);
            so.FindProperty("terrain").objectReferenceValue = terrain;
            so.FindProperty("pathRoot").objectReferenceValue = waypoints;
            so.FindProperty("seed").intValue = 33;
            so.FindProperty("maxPathDistance").floatValue = Mathf.Max(20f, settings.worldMargin - settings.edgeFalloff * 0.5f);
            so.FindProperty("maxSlope").floatValue = 32f;

            SerializedProperty entries = so.FindProperty("entries");
            entries.ClearArray();
            GameObject tree = Prefab("Tree", Toon);
            GameObject choppedTree = Prefab("Tree_Chopped", Toon);
            AddEntry(entries, tree, 90, 8f, 14f, 17f, false);
            AddEntry(entries, tree, 6, 18f, 24f, 30f, false);
            AddEntry(entries, choppedTree, 15, 1.2f, 2f, 10f, false);
            foreach (string rock in new[] { "Rock_01", "Rock_04", "Rock_05", "Rock_07" })
                AddEntry(entries, Prefab(rock, Ghibli), 10, 1.2f, 3.2f, 9f, false);
            foreach (string shrub in new[] { "Shrubs_01", "Shrubs_02", "Shrubs_03" })
                AddEntry(entries, Prefab(shrub, Ghibli), 30, 1f, 1.8f, 6f, true);
            so.ApplyModifiedPropertiesWithoutUndo();

            Invoke(scatter, "Scatter");
            FixToonTrees(terrain, scatter.transform.Find("Scattered"), tree, choppedTree);
        }

        private static void FixToonTrees(Terrain terrain, Transform root, params GameObject[] prefabs)
        {
            if (root == null)
                return;

            var targets = new HashSet<GameObject>(prefabs);
            foreach (Transform child in root)
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                if (source == null || !targets.Contains(source))
                    continue;

                Bounds bounds = PrefabBounds(source);
                float scale = child.localScale.y;
                Vector3 ground = OnTerrain(terrain, child.position);
                child.position = new Vector3(ground.x, ground.y - bounds.min.y * scale - 0.25f * scale, ground.z);

                if (child.GetComponentInChildren<Collider>() != null)
                    continue;

                Vector3 size = bounds.size;
                var capsule = child.gameObject.AddComponent<CapsuleCollider>();
                capsule.radius = Mathf.Max(0.15f, Mathf.Min(size.x, size.z) * 0.08f);
                capsule.height = size.y * 0.6f;
                capsule.center = new Vector3(bounds.center.x, bounds.min.y + size.y * 0.3f, bounds.center.z);
            }
        }

        private static void AddEntry(SerializedProperty entries, GameObject prefab, int count,
                                     float minHeight, float maxHeight, float minPathDistance, bool removeColliders)
        {
            if (prefab == null)
                return;

            float height = PrefabSize(prefab).y;
            entries.InsertArrayElementAtIndex(entries.arraySize);
            SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("count").intValue = count;
            entry.FindPropertyRelative("minScale").floatValue = minHeight / height;
            entry.FindPropertyRelative("maxScale").floatValue = maxHeight / height;
            entry.FindPropertyRelative("minPathDistance").floatValue = minPathDistance;
            entry.FindPropertyRelative("removeColliders").boolValue = removeColliders;
        }

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path)
        {
            Transform root = ResetRoot("Landmarks");
            var random = new System.Random(5);

            GameObject arch = Prefab("Arch", Ghibli);
            if (arch != null)
            {
                PlaceOnPath(terrain, path, arch, root, 8f, 0f, 7f, true);
                PlaceOnPath(terrain, path, arch, root, PathLength(path) - 4f, 0f, 7f, true);
            }

            GameObject altar = Prefab("Altar", Ghibli);
            if (altar != null)
                PlaceOnPath(terrain, path, altar, root, PathLength(path) - 2f, 9f, 2.5f, false);

            string[] rocks = { "Rock_01", "Rock_04", "Rock_05", "Rock_07", "Rock_09" };
            float length = PathLength(path);
            for (int i = 0; i < 6; i++)
            {
                float along = length * (0.12f + i * 0.15f);
                float side = (i % 2 == 0 ? 1f : -1f) * (26f + (float)random.NextDouble() * 12f);
                Vector3 basePoint = OnTerrain(terrain, OffsetFromPath(path, along, side));
                float y = basePoint.y - 0.5f;
                float[] heights = { 5f, 4f, 3f };

                for (int level = 0; level < heights.Length; level++)
                {
                    GameObject prefab = Prefab(rocks[random.Next(rocks.Length)], Ghibli);
                    if (prefab == null)
                        continue;

                    GameObject stone = Spawn(prefab, root);
                    float scale = heights[level] / PrefabSize(prefab).y;
                    stone.transform.localScale = Vector3.one * scale;
                    stone.transform.SetPositionAndRotation(new Vector3(basePoint.x, y, basePoint.z),
                        Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                    y += heights[level] * 0.85f;
                }
            }
        }

        private static void BuildClouds(List<Vector3> path)
        {
            Transform root = ResetRoot("Sky");
            GameObject[] clouds = { Prefab("Cloud_Long", Toon), Prefab("Cloud_Box", Toon) };
            var random = new System.Random(9);
            float length = PathLength(path);

            for (int i = 0; i < 26; i++)
            {
                GameObject prefab = clouds[random.Next(clouds.Length)];
                if (prefab == null)
                    continue;

                float along = (float)random.NextDouble() * length;
                float side = (random.Next(2) == 0 ? -1f : 1f) * (40f + (float)random.NextDouble() * 90f);
                Vector3 point = OffsetFromPath(path, along, side);
                point.y += 45f + (float)random.NextDouble() * 45f;

                GameObject cloud = Spawn(prefab, root);
                float width = 20f + (float)random.NextDouble() * 35f;
                cloud.transform.localScale = Vector3.one * (width / Mathf.Max(0.01f, PrefabSize(prefab).x));
                cloud.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                RemoveColliders(cloud);
            }
        }

        private static void SetupLighting()
        {
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type != LightType.Directional)
                    continue;

                light.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                light.color = new Color(1f, 0.96f, 0.9f);
                light.intensity = 1.5f;
                light.shadowStrength = 0.75f;
            }

            string skyPath = $"{DataFolder}/M_MeadowSky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.65f);
            sky.SetColor("_SkyTint", new Color(0.35f, 0.62f, 1f));
            sky.SetColor("_GroundColor", new Color(0.55f, 0.72f, 0.6f));
            sky.SetFloat("_Exposure", 1.35f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.74f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.38f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.66f, 0.83f, 1f);
            RenderSettings.fogDensity = 0.0045f;
            DynamicGI.UpdateEnvironment();
        }

        private static void SetupPostProcessing()
        {
            Volume volume = null;
            foreach (Volume candidate in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (candidate.isGlobal && candidate.name == "Global Volume")
                    volume = candidate;
            }
            if (volume == null || volume.sharedProfile == null)
                return;

            string target = $"{DataFolder}/Meadow_Volume.asset";
            string source = AssetDatabase.GetAssetPath(volume.sharedProfile);
            if (source != target && !File.Exists(target))
                AssetDatabase.CopyAsset(source, target);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(target);
            volume.sharedProfile = profile;

            if (!profile.TryGet(out ColorAdjustments color))
            {
                color = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(color, profile);
            }
            color.saturation.Override(22f);
            color.contrast.Override(8f);
            color.postExposure.Override(0.15f);

            if (profile.TryGet(out Bloom bloom))
            {
                bloom.threshold.Override(0.95f);
                bloom.intensity.Override(0.7f);
            }

            if (profile.TryGet(out Vignette vignette))
                vignette.intensity.Override(0.18f);

            EditorUtility.SetDirty(profile);
        }

        private static void SetupMagicMotes()
        {
            GameObject camera = GameObject.Find("Main Camera");
            if (camera == null)
                return;

            Transform existing = camera.transform.Find("MagicMotes");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var go = new GameObject("MagicMotes");
            go.transform.SetParent(camera.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, 15f);

            var system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.7f, 0.9f), new Color(0.8f, 1f, 0.85f, 0.9f));
            main.maxParticles = 500;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.02f;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 50f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 14f, 50f);

            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 0.25f;

            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = system.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = fade;

            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(ParticlesUnlitGuid));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        private static void PlacePlayer(Terrain terrain, List<Vector3> path)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;

            Vector3 start = OnTerrain(terrain, PointOnPath(path, 3f));
            player.transform.position = start + Vector3.up * 0.9f;

            Vector3 ahead = PointOnPath(path, 10f) - PointOnPath(path, 3f);
            ahead.y = 0f;
            if (ahead.sqrMagnitude > 0.001f)
                player.transform.rotation = Quaternion.LookRotation(ahead);
        }

        private static GameObject PlaceOnPath(Terrain terrain, List<Vector3> path, GameObject prefab, Transform root,
                                              float along, float side, float height, bool removeColliders)
        {
            Vector3 point = OnTerrain(terrain, OffsetFromPath(path, along, side));
            Vector3 forward = PointOnPath(path, along + 1f) - PointOnPath(path, along - 1f);
            forward.y = 0f;

            GameObject instance = Spawn(prefab, root);
            instance.transform.localScale = Vector3.one * (height / PrefabSize(prefab).y);
            instance.transform.SetPositionAndRotation(point, Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward));
            if (removeColliders)
                RemoveColliders(instance);
            return instance;
        }

        private static List<Vector3> ReadPath(Transform waypoints)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < waypoints.childCount; i++)
                points.Add(waypoints.GetChild(i).position);
            return points;
        }

        private static float PathLength(List<Vector3> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++)
                total += Vector3.Distance(path[i - 1], path[i]);
            return total;
        }

        private static Vector3 PointOnPath(List<Vector3> path, float along)
        {
            along = Mathf.Max(0f, along);
            for (int i = 1; i < path.Count; i++)
            {
                float segment = Vector3.Distance(path[i - 1], path[i]);
                if (along <= segment)
                    return Vector3.Lerp(path[i - 1], path[i], segment < 0.0001f ? 0f : along / segment);
                along -= segment;
            }
            return path[path.Count - 1];
        }

        private static Vector3 OffsetFromPath(List<Vector3> path, float along, float side)
        {
            Vector3 point = PointOnPath(path, along);
            Vector3 forward = PointOnPath(path, along + 1f) - PointOnPath(path, along - 1f);
            forward.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward);
            return point + right * side;
        }

        private static Vector3 OnTerrain(Terrain terrain, Vector3 point)
        {
            point.y = terrain.transform.position.y + terrain.SampleHeight(point);
            return point;
        }

        private static TerrainLayer MakeLayer(string name, string diffuse, string normal, float tile)
        {
            string path = $"{DataFolder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }

            layer.diffuseTexture = LoadTexture(diffuse);
            layer.normalMapTexture = LoadTexture(normal);
            layer.tileSize = new Vector2(tile, tile);
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static Texture2D LoadTexture(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Texture2D"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains(Ghibli) && Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            Debug.LogWarning($"Meadow builder: texture '{name}' not found.");
            return null;
        }

        private static GameObject Prefab(string name, string pack)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains(pack) && Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            Debug.LogWarning($"Meadow builder: prefab '{name}' not found in '{pack}'.");
            return null;
        }

        private static readonly Dictionary<GameObject, Bounds> BoundsCache = new Dictionary<GameObject, Bounds>();

        private static Vector3 PrefabSize(GameObject prefab) => Vector3.Max(PrefabBounds(prefab).size, Vector3.one * 0.01f);

        private static Bounds PrefabBounds(GameObject prefab)
        {
            if (BoundsCache.TryGetValue(prefab, out Bounds cached))
                return cached;

            var temp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            temp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            temp.transform.localScale = Vector3.one;

            var bounds = new Bounds(Vector3.zero, Vector3.one);
            Renderer[] renderers = temp.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers)
                    bounds.Encapsulate(renderer.bounds);
            }

            Object.DestroyImmediate(temp);
            BoundsCache[prefab] = bounds;
            return bounds;
        }

        private static GameObject Spawn(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return instance != null ? instance : Object.Instantiate(prefab, parent);
        }

        private static void RemoveColliders(GameObject instance)
        {
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
        }

        private static Transform ResetRoot(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
                Object.DestroyImmediate(existing);
            return new GameObject(name).transform;
        }

        private static void Invoke(Object target, string method)
        {
            target.GetType()
                  .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                  ?.Invoke(target, null);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
