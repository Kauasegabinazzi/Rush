using System.Collections.Generic;
using Rush.Movement;
using UnityEditor;
using UnityEngine;

namespace Rush.EditorTools
{
    public static class AlienLevelBuilder
    {
        private const string TargetScene = "Assets/_Project/Scenes/Level3_Alien.unity";
        private const string DataFolder = "Assets/_Project/Data/Alien";
        private const string SettingsPath = DataFolder + "/AlienSettings.asset";
        private const string MovementPath = DataFolder + "/AlienMovement.asset";
        private const string SpaceDemo = "Space Alien Worlds";
        private const string AlienWorld = "ALIEN WORLD";
        private const string Title = "Alien builder";

        private static readonly (float length, float slope, float turn)[] Course =
        {
            (25f, 0f, 0f),
            (35f, -12f, 0f),
            (14f, 18f, 10f),
            (30f, -16f, 10f),
            (20f, 0f, -15f),
            (14f, 18f, -15f),
            (30f, -14f, 0f),
            (25f, 6f, 20f),
            (12f, 18f, 0f),
            (30f, -16f, 10f),
            (30f, -8f, -10f),
            (14f, 18f, 0f),
            (30f, -14f, 0f),
            (25f, 0f, 0f),
        };

        [MenuItem("Rush/Levels/Build Level 3 - Alien")]
        public static void Build()
        {
            LevelKit.EnsureFolder(DataFolder);
            LevelSettings settings = LoadSettings();
            MovementSettings movement = LoadMovement();
            if (!LevelKit.OpenCopyOfBase(TargetScene, Title))
                return;

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Course", 0.1f);
                Transform waypoints = LevelKit.BuildCourse(Course);
                List<Vector3> path = LevelKit.ReadPath(waypoints);

                EditorUtility.DisplayProgressBar(Title, "Terrain", 0.25f);
                Terrain terrain = LevelKit.PrepareTerrain(path, settings, $"{DataFolder}/Level3_Alien_Terrain.asset");
                LevelKit.ShapeTerrain(terrain, settings);
                LevelKit.AddMounds(terrain, path, settings);
                List<float> chasms = LevelKit.CrestDistances(Course, 15f);
                for (int i = 0; i < chasms.Count; i++)
                    chasms[i] += settings.gapWidth * 0.8f;
                LevelKit.CarveGaps(terrain, path, chasms, settings.laneHalfWidth + settings.laneBlend * 0.6f,
                                   settings.gapWidth, terrain.transform.position.y);
                LevelKit.ApplyEdgeFalloff(terrain, settings);
                LevelKit.ClearDetails(terrain);
                LevelKit.SetKillHeight(LevelKit.MinPathHeight(path) - 15f);

                LevelKit.PaintBySlope(terrain,
                    LevelKit.MakeColorLayer(DataFolder, "Alien_Moss", new Color(0.3f, 0.18f, 0.46f), new Color(0.42f, 0.26f, 0.6f), 14f, 7),
                    LevelKit.MakeColorLayer(DataFolder, "Alien_Rock", new Color(0.1f, 0.38f, 0.42f), new Color(0.18f, 0.55f, 0.55f), 10f, 8),
                    22f, 36f);

                EditorUtility.DisplayProgressBar(Title, "Plants and crystals", 0.55f);
                var trunks = new List<GameObject>();
                var solids = new List<GameObject>();
                var specs = new List<ScatterSpec>();
                for (int i = 1; i <= 4; i++)
                {
                    GameObject tree = LevelKit.Prefab($"SP_Tree0{i}", SpaceDemo);
                    trunks.Add(tree);
                    specs.Add(new ScatterSpec(tree, 22, 8f, 15f, 17f, false));
                }
                foreach (int i in new[] { 1, 3, 5, 7 })
                    specs.Add(new ScatterSpec(LevelKit.Prefab($"a_tree_{i}", AlienWorld), 12, 7f, 13f, 17f, false));
                for (int i = 1; i <= 2; i++)
                {
                    GameObject crystal = LevelKit.Prefab($"SP_Crystal0{i}", SpaceDemo);
                    solids.Add(crystal);
                    specs.Add(new ScatterSpec(crystal, 18, 2f, 5f, 9f, false));
                }
                foreach (int i in new[] { 1, 3, 5, 7 })
                {
                    GameObject rock = LevelKit.Prefab($"SP_Rock0{i}", SpaceDemo);
                    solids.Add(rock);
                    specs.Add(new ScatterSpec(rock, 10, 1.5f, 4f, 9f, false));
                }
                for (int i = 1; i <= 9; i++)
                    specs.Add(new ScatterSpec(LevelKit.Prefab($"SP_Plant0{i}", SpaceDemo), 25, 0.8f, 2.2f, 3f, true));

                LevelKit.Scatter(terrain, waypoints, settings, 71, 34f, specs);
                LevelKit.AddColliders(GameObject.Find("Vegetation")?.transform.Find("Scattered"), trunks, solids);

                BuildLandmarks(terrain, path);
                BuildSky(path);

                EditorUtility.DisplayProgressBar(Title, "Light and sky", 0.85f);
                LevelKit.SetupSun(new Vector3(38f, 30f, 0f), new Color(0.85f, 0.9f, 1f), 1.2f);
                LevelKit.SetupAtmosphere(
                    LevelKit.ProceduralSky($"{DataFolder}/M_AlienSky.mat", new Color(0.55f, 0.3f, 0.9f), new Color(0.2f, 0.1f, 0.3f), 0.95f, 1.6f),
                    new Color(0.55f, 0.45f, 0.9f), new Color(0.3f, 0.5f, 0.6f), new Color(0.12f, 0.08f, 0.18f),
                    new Color(0.42f, 0.32f, 0.62f), 0.005f);
                LevelKit.SetupVolume($"{DataFolder}/Alien_Volume.asset", 25f, 10f, 0.1f, new Color(0.95f, 0.92f, 1f), 1f);
                LevelKit.SetupMotes(new Color(0.4f, 1f, 0.95f, 0.9f), new Color(1f, 0.5f, 0.9f, 0.9f), -0.01f, 60f, 0.06f, 0.2f);
                LevelKit.SetMovement(movement);
                LevelKit.PlacePlayer(terrain, path);

                LevelKit.SaveScene();
                Debug.Log("Alien builder: Level3_Alien built and saved.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Rush/Levels/Alien Settings")]
        private static void SelectSettings()
        {
            LevelKit.EnsureFolder(DataFolder);
            Selection.activeObject = LoadSettings();
        }

        private static LevelSettings LoadSettings()
        {
            return LevelSettings.LoadOrCreate(SettingsPath, LevelKind.Alien, s =>
            {
                s.moundCount = 18;
                s.moundRadiusMin = 20f;
                s.moundRadiusMax = 34f;
                s.moundHeightMin = 5f;
                s.moundHeightMax = 12f;
                s.moundMaxSteepness = 0.4f;
                s.moundSideOffset = 15f;
                s.fieldMoundCount = 25;
                s.fieldMoundSpread = 55f;
                s.worldMargin = 80f;
                s.edgeFalloff = 35f;
                s.laneHalfWidth = 26f;
                s.laneBlend = 50f;
                s.rollingHeight = 2.5f;
                s.hillHeight = 40f;
                s.hillScale = 0.008f;
                s.gapWidth = 9f;
                s.moundSeed = 19;
                s.terrainSeed = 31;
            });
        }

        private static MovementSettings LoadMovement()
        {
            var movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementPath);
            if (movement == null)
            {
                AssetDatabase.CopyAsset("Assets/_Project/Data/PlayerMovement.asset", MovementPath);
                movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MovementPath);
                if (movement == null)
                    return null;

                var so = new SerializedObject(movement);
                so.FindProperty("gravity").floatValue = -14f;
                so.FindProperty("jumpHeight").floatValue = 3f;
                so.FindProperty("fallGravityMultiplier").floatValue = 1.3f;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            return movement;
        }

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path)
        {
            Transform root = LevelKit.ResetRoot("Landmarks");
            float length = LevelKit.PathLength(path);

            GameObject antenna = LevelKit.Prefab("SP_Sci-fi_Antenna", SpaceDemo);
            LevelKit.PlaceOnPath(terrain, path, antenna, root, 8f, -7f, 8f, false);
            LevelKit.PlaceOnPath(terrain, path, antenna, root, length - 6f, 7f, 8f, false);
            LevelKit.PlaceOnPath(terrain, path, LevelKit.Prefab("spaceship", AlienWorld), root, length - 4f, -14f, 5f, true);

            GameObject[] mountains =
            {
                LevelKit.Prefab("SP_Mountain01", SpaceDemo),
                LevelKit.Prefab("SP_Mountain02", SpaceDemo),
                LevelKit.Prefab("SP_Mountain03", SpaceDemo),
            };
            var random = new System.Random(23);
            for (int i = 0; i < 9; i++)
            {
                float along = length * (0.05f + i * 0.11f);
                float side = (i % 2 == 0 ? 1f : -1f) * (MountainDistance + (float)random.NextDouble() * 25f);
                LevelKit.PlaceOnPath(terrain, path, mountains[i % mountains.Length], root, along, side, 25f + (float)random.NextDouble() * 20f, true);
            }
        }

        private const float MountainDistance = 55f;

        private static void BuildSky(List<Vector3> path)
        {
            Transform root = LevelKit.ResetRoot("Sky");
            float length = LevelKit.PathLength(path);
            var random = new System.Random(29);

            GameObject planet = LevelKit.Prefab("SP_Planet", SpaceDemo);
            if (planet != null)
            {
                GameObject instance = LevelKit.Spawn(planet, root);
                Vector3 point = LevelKit.OffsetFromPath(path, length * 0.7f, -150f);
                instance.transform.position = point + Vector3.up * 120f;
                instance.transform.localScale = Vector3.one * (90f / LevelKit.PrefabSize(planet).y);
            }

            GameObject[] rocks =
            {
                LevelKit.Prefab("SP_Rock02", SpaceDemo),
                LevelKit.Prefab("SP_Rock04", SpaceDemo),
                LevelKit.Prefab("SP_Rock06", SpaceDemo),
                LevelKit.Prefab("SP_Rock08", SpaceDemo),
            };
            for (int i = 0; i < 24; i++)
            {
                GameObject prefab = rocks[random.Next(rocks.Length)];
                if (prefab == null)
                    continue;

                float along = (float)random.NextDouble() * length;
                float side = (random.Next(2) == 0 ? -1f : 1f) * (25f + (float)random.NextDouble() * 80f);
                Vector3 point = LevelKit.OffsetFromPath(path, along, side);
                point.y += 20f + (float)random.NextDouble() * 40f;

                GameObject rock = LevelKit.Spawn(prefab, root);
                rock.transform.localScale = Vector3.one * ((3f + (float)random.NextDouble() * 8f) / LevelKit.PrefabSize(prefab).y);
                rock.transform.SetPositionAndRotation(point, Random.rotationUniform);
                LevelKit.RemoveColliders(rock);
            }
        }
    }
}
