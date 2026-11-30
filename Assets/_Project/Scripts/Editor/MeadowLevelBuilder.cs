using System.Collections.Generic;
using System.IO;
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
        private const string Title = "Meadow builder";
        private const float TrailHalf = 3.5f;

        private const int Logs = 2;
        private const int Lookout = 3;
        private const int Oak = 6;

        private static readonly Stretch[] Course =
        {
            Stretch.Straight(25f, 0f, 16f),
            Stretch.Arc(30f, 76f, -10f, 12f),
            Stretch.Straight(45f, 2f, 6f, Side.Wall, Side.Wall),
            Stretch.Straight(30f, 12f, 10f),
            Stretch.Straight(30f, -14f, 24f),
            Stretch.Arc(-80f, 32f, -10f, 24f),
            Stretch.Arc(110f, 50f, 0f, 12f),
            Stretch.Straight(20f, -4f, 22f),
            Stretch.Straight(15f, 0f, 24f),
        };

        [MenuItem("Rush/Levels/Build Level 1 - Meadow")]
        public static void Build()
        {
            if (!File.Exists(TargetScene) && !File.Exists(SourceScene))
            {
                EditorUtility.DisplayDialog(Title, $"Scene not found: {SourceScene}", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(TargetScene) &&
                !EditorUtility.DisplayDialog(Title, "Level1_Meadow already exists. Rebuild it?", "Rebuild", "Cancel"))
                return;

            if (!File.Exists(TargetScene))
                AssetDatabase.CopyAsset(SourceScene, TargetScene);

            LevelKit.EnsureFolder(DataFolder);
            MeadowLevelSettings settings = MeadowLevelSettings.LoadOrCreate();
            EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

            try
            {
                var corridor = new Corridor(Course);

                EditorUtility.DisplayProgressBar(Title, "Materials", 0.05f);
                ConvertToonMaterials();
                PrepareGhibliMaterials();

                EditorUtility.DisplayProgressBar(Title, "Course", 0.1f);
                Transform waypoints = LevelKit.BuildCourse(corridor.Segments());
                List<Vector3> path = LevelKit.ReadPath(waypoints);
                var probe = new PathProbe(path);

                EditorUtility.DisplayProgressBar(Title, "Terrain", 0.2f);
                Terrain terrain = LevelKit.PrepareTerrain(path, settings.worldMargin, $"{DataFolder}/Level1_Meadow_Terrain.asset");
                terrain.detailObjectDensity = 1f;
                CorridorKit.Sculpt(terrain, probe, corridor, new TerrainStyle
                {
                    shoulder = 6f,
                    openBlend = settings.laneBlend,
                    rollingHeight = settings.rollingHeight,
                    rollingScale = settings.rollingScale,
                    hillHeight = settings.hillHeight,
                    hillScale = settings.hillScale,
                    seed = settings.terrainSeed,
                    wallHeight = 4f,
                    wallRun = 7f,
                    dropFloor = LevelKit.MinPathHeight(path) - 10f,
                    dropReach = 45f
                });
                CorridorKit.RaiseEdges(terrain, 35f, path[0].y + 15f, 18f, settings.terrainSeed);

                Bridge oakRoute = MakeOakRoute(path, corridor);
                CorridorKit.BuildRoute(terrain, oakRoute, HillRise);

                EditorUtility.DisplayProgressBar(Title, "Paint", 0.35f);
                CorridorKit.Paint(terrain, probe, corridor, oakRoute,
                    MakeLayer("Meadow_Grass", "Grass_ground_Base_Color", "Grass_ground_Normal", 10f),
                    MakeLayer("Meadow_Moss", "Mossy_Base_Color", "Mossy_Normal", 8f),
                    MakeLayer("Meadow_Trail", "Road_Base_Color", "Road_Normal", 5f),
                    24f, 36f, TrailHalf);

                EditorUtility.DisplayProgressBar(Title, "Grass and flowers", 0.5f);
                PlantDetails(terrain, probe, corridor, oakRoute);

                EditorUtility.DisplayProgressBar(Title, "Trees and rocks", 0.65f);
                var scatter = Object.FindAnyObjectByType<Rush.Race.VegetationScatter>();
                if (scatter != null)
                    LevelKit.InvokePrivate(scatter, "ClearScatter");
                Transform scenery = LevelKit.ResetRoot("Scenery");
                var trunks = new List<GameObject>();
                var solids = new List<GameObject>();
                int placed = CorridorKit.Frame(terrain, probe, corridor, oakRoute, terrain.transform.position.y, 33, scenery, SceneryRules(trunks, solids));
                LevelKit.AddColliders(scenery, trunks, solids);

                BuildLogs(terrain, path, corridor);
                BuildLandmarks(terrain, path, corridor, oakRoute);
                BuildClouds(path);

                EditorUtility.DisplayProgressBar(Title, "Light and sky", 0.85f);
                SetupLighting();
                SetupPostProcessing();
                LevelKit.SetupMotes(new Color(1f, 0.95f, 0.7f, 0.9f), new Color(0.8f, 1f, 0.85f, 0.9f), -0.02f, 50f, 0.06f, 0.16f);
                CorridorKit.SetGooWidth(60f);
                LevelKit.PlacePlayer(terrain, path);

                LevelKit.SaveScene();
                Debug.Log($"Meadow builder: Level1_Meadow built and saved ({corridor.Length:0} m, {placed} scenery props).");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private static Bridge MakeOakRoute(List<Vector3> path, Corridor corridor)
        {
            return new Bridge
            {
                start = LevelKit.PointOnPath(path, corridor.StartOf(Oak)),
                end = LevelKit.PointOnPath(path, corridor.EndOf(Oak)),
                halfTop = 3f,
                slopeRun = 7f
            };
        }

        private static float HillRise(float t)
        {
            const float peak = 6.5f;
            if (t < 0.12f || t > 0.9f)
                return 0f;
            if (t < 0.45f)
                return peak * Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.33f);
            return peak * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.45f));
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

        private static void PlantDetails(Terrain terrain, PathProbe probe, Corridor corridor, Bridge oakRoute)
        {
            string[] grassNames = { "Gras_01", "Gras_02", "Gras_03" };
            string[] flowerNames = { "Flower_01_1", "Flower_02_1", "Flower_03_1", "Flower_04_1", "Flower_05_1" };

            var prototypes = new List<DetailPrototype>();
            foreach (string name in grassNames)
                prototypes.Add(MakeDetail(LevelKit.Prefab(name, Ghibli), 0.9f, 1.3f, 0.6f));
            foreach (string name in flowerNames)
                prototypes.Add(MakeDetail(LevelKit.Prefab(name, Ghibli), 0.8f, 1.2f, 0.25f));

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

                    open *= 1f - CorridorKit.TrailWeight(world, probe, corridor, oakRoute, TrailHalf + 0.8f);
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

        private static List<FrameSpec> SceneryRules(List<GameObject> trunks, List<GameObject> solids)
        {
            var rules = new List<FrameSpec>();

            foreach (string name in new[] { "Rock_02", "Rock_03" })
            {
                GameObject rock = Prefab(name);
                solids.Add(rock);
                rules.Add(new FrameSpec(rock, 2f, 4f, 1f, 7f, 4f, 0f, 20, wallsOnly: true, removeColliders: false));
            }

            foreach (string name in new[] { "Shrubs_01", "Shrubs_02", "Shrubs_03" })
                rules.Add(new FrameSpec(Prefab(name), 1f, 1.8f, 1f, 8f, 5f, 0.45f, 25));

            foreach (string name in new[] { "Rock_01", "Rock_04", "Rock_05", "Rock_07" })
            {
                GameObject rock = Prefab(name);
                solids.Add(rock);
                rules.Add(new FrameSpec(rock, 1.2f, 3.2f, 2f, 14f, 9f, 0.5f, 10, removeColliders: false));
            }

            for (int i = 1; i <= 5; i++)
            {
                GameObject tree = Prefab($"Tree_0{i}");
                trunks.Add(tree);
                rules.Add(new FrameSpec(tree, 8f, 14f, 10f, 45f, 11f, 0.42f, 18, removeColliders: false));
            }

            foreach (string name in new[] { "Tree_01", "Tree_03" })
                rules.Add(new FrameSpec(Prefab(name), 16f, 22f, 40f, 70f, 25f, 0.4f, 4, removeColliders: false));

            return rules;
        }

        private static GameObject Prefab(string name) => LevelKit.Prefab(name, Ghibli);

        private static void BuildLogs(Terrain terrain, List<Vector3> path, Corridor corridor)
        {
            Transform root = LevelKit.ResetRoot("Logs");
            Material material = LogMaterial();
            float start = corridor.StartOf(Logs);

            foreach (float along in new[] { start + 13f, start + 33f })
            {
                Vector3 forward = LevelKit.PointOnPath(path, along + 1f) - LevelKit.PointOnPath(path, along - 1f);
                forward.y = 0f;
                float length = corridor.Sample(along).halfWidth * 2f + 3f;
                const float diameter = 0.8f;

                GameObject log = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                log.name = "Log";
                log.transform.SetParent(root, false);
                log.transform.localScale = new Vector3(diameter, length * 0.5f, diameter);
                log.transform.SetPositionAndRotation(
                    LevelKit.OnTerrain(terrain, LevelKit.PointOnPath(path, along)) + Vector3.up * (diameter * 0.45f),
                    Quaternion.LookRotation(forward.normalized) * Quaternion.Euler(0f, 0f, 90f));
                if (material != null)
                    log.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        private static Material LogMaterial()
        {
            string path = $"{DataFolder}/M_Log.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", LoadTexture("Wood_1_Base_Color"));
            Texture2D normal = LoadTexture("Wood_1_N");
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }
            material.SetFloat("_Smoothness", 0.1f);
            material.mainTextureScale = new Vector2(1f, 3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path, Corridor corridor, Bridge oakRoute)
        {
            Transform root = LevelKit.ResetRoot("Landmarks");
            float length = LevelKit.PathLength(path);

            GameObject arch = Prefab("Arch");
            LevelKit.PlaceOnPath(terrain, path, arch, root, 8f, 0f, 7f, true);
            LevelKit.PlaceOnPath(terrain, path, arch, root, length - 4f, 0f, 7f, true);
            LevelKit.PlaceOnPath(terrain, path, Prefab("Altar"), root, length - 2f, 9f, 2.5f, false);

            float crest = corridor.EndOf(Lookout);
            float lampSide = corridor.Sample(crest - 3f).halfWidth + 1.5f;
            GameObject lamp = Prefab("Street_Lamp");
            LevelKit.PlaceOnPath(terrain, path, lamp, root, crest - 3f, -lampSide, 4f, true);
            LevelKit.PlaceOnPath(terrain, path, lamp, root, crest - 3f, lampSide, 4f, true);

            float fork = corridor.StartOf(Oak);
            LevelKit.PlaceOnPath(terrain, path, Prefab("Sign"), root, fork - 5f, corridor.Sample(fork - 5f).halfWidth + 1.5f, 2.5f, true);

            Vector3 chordMiddle = (oakRoute.start + oakRoute.end) * 0.5f;
            Vector3 arcMiddle = LevelKit.PointOnPath(path, (corridor.StartOf(Oak) + corridor.EndOf(Oak)) * 0.5f);
            Vector3 inward = chordMiddle - arcMiddle;
            inward.y = 0f;
            PlaceAt(terrain, Prefab("Big Tree"), root, chordMiddle + inward.normalized * 13f, 30f, Vector3.forward, false);

            Vector3 end = LevelKit.PointOnPath(path, length);
            Vector3 endForward = end - LevelKit.PointOnPath(path, length - 10f);
            endForward.y = 0f;
            Vector3 cairn = end + endForward.normalized * 35f;
            float y = LevelKit.OnTerrain(terrain, cairn).y - 1f;
            string[] stones = { "Rock_09", "Rock_05", "Rock_01" };
            float[] heights = { 12f, 9f, 7f };
            for (int i = 0; i < stones.Length; i++)
            {
                GameObject prefab = Prefab(stones[i]);
                if (prefab == null)
                    continue;

                GameObject stone = LevelKit.Spawn(prefab, root);
                Bounds bounds = LevelKit.PrefabBounds(prefab);
                float scale = heights[i] / Mathf.Max(0.01f, bounds.size.y);
                stone.transform.localScale = Vector3.one * scale;
                stone.transform.SetPositionAndRotation(new Vector3(cairn.x, y - bounds.min.y * scale, cairn.z), Quaternion.Euler(0f, i * 70f, 0f));
                y += heights[i] * 0.85f;
            }
        }

        private static void PlaceAt(Terrain terrain, GameObject prefab, Transform root, Vector3 point, float height, Vector3 facing, bool removeColliders)
        {
            if (prefab == null)
                return;

            Vector3 ground = LevelKit.OnTerrain(terrain, point);
            Bounds bounds = LevelKit.PrefabBounds(prefab);
            float scale = height / Mathf.Max(0.01f, bounds.size.y);
            facing.y = 0f;

            GameObject instance = LevelKit.Spawn(prefab, root);
            instance.transform.localScale = Vector3.one * scale;
            instance.transform.SetPositionAndRotation(ground - Vector3.up * (bounds.min.y * scale + 0.3f),
                Quaternion.LookRotation(facing.sqrMagnitude > 0.001f ? facing.normalized : Vector3.forward));
            if (removeColliders)
                LevelKit.RemoveColliders(instance);
        }

        private static void BuildClouds(List<Vector3> path)
        {
            Transform root = LevelKit.ResetRoot("Sky");
            GameObject[] clouds = { LevelKit.Prefab("Cloud_Long", Toon), LevelKit.Prefab("Cloud_Box", Toon) };
            var random = new System.Random(9);
            float length = LevelKit.PathLength(path);

            for (int i = 0; i < 26; i++)
            {
                GameObject prefab = clouds[random.Next(clouds.Length)];
                if (prefab == null)
                    continue;

                float along = (float)random.NextDouble() * length;
                float side = (random.Next(2) == 0 ? -1f : 1f) * (40f + (float)random.NextDouble() * 90f);
                Vector3 point = LevelKit.OffsetFromPath(path, along, side);
                point.y += 45f + (float)random.NextDouble() * 45f;

                GameObject cloud = LevelKit.Spawn(prefab, root);
                float width = 20f + (float)random.NextDouble() * 35f;
                cloud.transform.localScale = Vector3.one * (width / Mathf.Max(0.01f, LevelKit.PrefabSize(prefab).x));
                cloud.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                LevelKit.RemoveColliders(cloud);
            }
        }

        private static void SetupLighting()
        {
            LevelKit.SetupSun(new Vector3(32f, -35f, 0f), new Color(1f, 0.93f, 0.82f), 1.45f);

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

            LevelKit.SetupAtmosphere(sky,
                new Color(0.62f, 0.76f, 1f), new Color(0.58f, 0.74f, 0.55f), new Color(0.32f, 0.38f, 0.28f),
                new Color(0.66f, 0.83f, 1f), 0.0032f);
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
    }
}
