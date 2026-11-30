using System.Collections.Generic;
using Rush.Movement;
using UnityEditor;
using UnityEngine;

namespace Rush.EditorTools
{
    public static class VolcanoLevelBuilder
    {
        private const string TargetScene = "Assets/_Project/Scenes/Level2_Volcano.unity";
        private const string DataFolder = "Assets/_Project/Data/Volcano";
        private const string SettingsPath = DataFolder + "/VolcanoSettings.asset";
        private const string Inferno = "Inferno_World_Free";
        private const string Title = "Volcano builder";

        private static readonly (float length, float slope, float turn)[] Course =
        {
            (25f, 0f, 0f),
            (30f, -8f, 0f),
            (10f, 15f, 0f),
            (25f, -12f, 15f),
            (20f, 0f, 15f),
            (10f, 16f, 0f),
            (25f, -14f, -10f),
            (20f, 4f, -20f),
            (12f, 15f, 0f),
            (25f, -12f, 10f),
            (30f, -6f, 10f),
            (10f, 16f, 0f),
            (25f, -14f, -10f),
            (25f, 0f, 0f),
        };

        [MenuItem("Rush/Levels/Build Level 2 - Volcano")]
        public static void Build()
        {
            LevelKit.EnsureFolder(DataFolder);
            LevelSettings settings = LoadSettings();
            if (!LevelKit.OpenCopyOfBase(TargetScene, Title))
                return;

            try
            {
                EditorUtility.DisplayProgressBar(Title, "Course", 0.1f);
                Transform waypoints = LevelKit.BuildCourse(Course);
                List<Vector3> path = LevelKit.ReadPath(waypoints);
                float lavaLevel = LevelKit.MinPathHeight(path) - 5f;

                EditorUtility.DisplayProgressBar(Title, "Terrain", 0.25f);
                Terrain terrain = LevelKit.PrepareTerrain(path, settings, $"{DataFolder}/Level2_Volcano_Terrain.asset");
                LevelKit.ShapeTerrain(terrain, settings);
                LevelKit.AddMounds(terrain, path, settings);
                List<float> rivers = LevelKit.CrestDistances(Course, 12f);
                for (int i = 0; i < rivers.Count; i++)
                    rivers[i] += settings.gapWidth * 0.8f;
                LevelKit.CarveGaps(terrain, path, rivers, settings.laneHalfWidth + settings.laneBlend * 0.6f,
                                   settings.gapWidth, lavaLevel - settings.gapDepth);
                LevelKit.ApplyEdgeFalloff(terrain, settings);
                LevelKit.ClearDetails(terrain);

                LevelKit.PaintBySlope(terrain,
                    LevelKit.MakeColorLayer(DataFolder, "Volcano_Basalt", new Color(0.13f, 0.1f, 0.1f), new Color(0.22f, 0.17f, 0.16f), 14f, 3),
                    LevelKit.MakeColorLayer(DataFolder, "Volcano_Ash", new Color(0.42f, 0.16f, 0.08f), new Color(0.62f, 0.26f, 0.1f), 10f, 4),
                    20f, 34f);

                EditorUtility.DisplayProgressBar(Title, "Lava", 0.45f);
                BuildLava(terrain, lavaLevel);
                LevelKit.SetKillHeight(lavaLevel - 0.3f);

                EditorUtility.DisplayProgressBar(Title, "Rocks", 0.6f);
                LevelKit.Scatter(terrain, waypoints, settings, 51, 40f, new List<ScatterSpec>
                {
                    new ScatterSpec(LevelKit.Prefab("Crag_001", Inferno), 18, 8f, 16f, 18f, false),
                    new ScatterSpec(LevelKit.Prefab("Crag_003", Inferno), 18, 8f, 16f, 18f, false),
                    new ScatterSpec(LevelKit.Prefab("RockBig_001", Inferno), 12, 4f, 8f, 14f, false),
                    new ScatterSpec(LevelKit.Prefab("RockBig_004", Inferno), 12, 4f, 8f, 14f, false),
                    new ScatterSpec(LevelKit.Prefab("RockMid_002", Inferno), 16, 1.5f, 3f, 8f, false),
                    new ScatterSpec(LevelKit.Prefab("RockMid_004", Inferno), 16, 1.5f, 3f, 8f, false),
                    new ScatterSpec(LevelKit.Prefab("Spike_001", Inferno), 14, 2f, 4f, 10f, false),
                    new ScatterSpec(LevelKit.Prefab("Coal_002", Inferno), 25, 0.5f, 1f, 4f, true),
                    new ScatterSpec(LevelKit.Prefab("Bone_003", Inferno), 10, 0.6f, 1.2f, 5f, true),
                    new ScatterSpec(LevelKit.Prefab("Grass_001", Inferno), 50, 0.5f, 1f, 3f, true),
                    new ScatterSpec(LevelKit.Prefab("Grass_003", Inferno), 50, 0.5f, 1f, 3f, true),
                });

                BuildLandmarks(terrain, path, rivers);

                EditorUtility.DisplayProgressBar(Title, "Light and sky", 0.85f);
                LevelKit.SetupSun(new Vector3(28f, -60f, 0f), new Color(1f, 0.62f, 0.42f), 1.3f);
                LevelKit.SetupAtmosphere(LevelKit.FindMaterial("Skybox_1", Inferno),
                    new Color(0.85f, 0.5f, 0.4f), new Color(0.4f, 0.18f, 0.12f), new Color(0.12f, 0.06f, 0.05f),
                    new Color(0.55f, 0.23f, 0.12f), 0.006f);
                LevelKit.SetupVolume($"{DataFolder}/Volcano_Volume.asset", 15f, 15f, 0.1f, new Color(1f, 0.88f, 0.8f), 1f);
                LevelKit.SetupMotes(new Color(1f, 0.55f, 0.15f, 1f), new Color(1f, 0.3f, 0.05f, 1f), -0.08f, 70f, 0.05f, 0.12f);
                LevelKit.SetMovement(AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Project/Data/PlayerMovement.asset"));
                LevelKit.PlacePlayer(terrain, path);

                LevelKit.SaveScene();
                Debug.Log("Volcano builder: Level2_Volcano built and saved.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [MenuItem("Rush/Levels/Volcano Settings")]
        private static void SelectSettings()
        {
            LevelKit.EnsureFolder(DataFolder);
            Selection.activeObject = LoadSettings();
        }

        private static LevelSettings LoadSettings()
        {
            return LevelSettings.LoadOrCreate(SettingsPath, LevelKind.Volcano, s =>
            {
                s.moundCount = 14;
                s.moundRadiusMin = 12f;
                s.moundRadiusMax = 22f;
                s.moundHeightMin = 3f;
                s.moundHeightMax = 6f;
                s.moundSideOffset = 12f;
                s.fieldMoundCount = 20;
                s.fieldMoundSpread = 50f;
                s.worldMargin = 75f;
                s.edgeFalloff = 30f;
                s.laneHalfWidth = 22f;
                s.laneBlend = 40f;
                s.rollingHeight = 2f;
                s.hillHeight = 55f;
                s.hillScale = 0.011f;
                s.gapWidth = 5f;
                s.gapDepth = 4f;
            });
        }

        private static void BuildLava(Terrain terrain, float lavaLevel)
        {
            Transform root = LevelKit.ResetRoot("Lava");
            Vector3 size = terrain.terrainData.size;
            Vector3 origin = terrain.transform.position;

            GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lava.name = "LavaSea";
            lava.transform.SetParent(root, false);
            lava.transform.position = new Vector3(origin.x + size.x * 0.5f, lavaLevel, origin.z + size.z * 0.5f);
            lava.transform.localScale = new Vector3(size.x / 10f + 20f, 1f, size.z / 10f + 20f);
            Object.DestroyImmediate(lava.GetComponent<Collider>());

            Material material = LevelKit.FindMaterial("Lava", Inferno);
            if (material != null)
                lava.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path, List<float> rivers)
        {
            Transform root = LevelKit.ResetRoot("Landmarks");
            LevelKit.ResetRoot("Sky");
            float length = LevelKit.PathLength(path);

            GameObject column = LevelKit.Prefab("ColumnBig_001", Inferno);
            LevelKit.PlaceOnPath(terrain, path, column, root, 8f, -6f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, 8f, 6f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, length - 6f, -6f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, length - 6f, 6f, 9f, false);

            GameObject brazier = LevelKit.Prefab("Brazier_002", Inferno);
            foreach (float along in rivers)
            {
                LevelKit.PlaceOnPath(terrain, path, brazier, root, along - 9f, -8f, 2.2f, false);
                LevelKit.PlaceOnPath(terrain, path, brazier, root, along - 9f, 8f, 2.2f, false);
            }

            LevelKit.PlaceOnPath(terrain, path, LevelKit.Prefab("StatueKnight_002", Inferno), root, length - 2f, 10f, 7f, false);
            LevelKit.PlaceOnPath(terrain, path, LevelKit.Prefab("PlatformStar_001", Inferno), root, length - 2f, 0f, 1f, true);

            GameObject broken1 = LevelKit.Prefab("ColumnBigBroken_001", Inferno);
            GameObject broken2 = LevelKit.Prefab("ColumnBigBroken_002", Inferno);
            var random = new System.Random(13);
            for (int i = 0; i < 8; i++)
            {
                float along = length * (0.1f + i * 0.11f);
                float side = (i % 2 == 0 ? 1f : -1f) * (16f + (float)random.NextDouble() * 10f);
                LevelKit.PlaceOnPath(terrain, path, i % 2 == 0 ? broken1 : broken2, root, along, side, 6f + (float)random.NextDouble() * 4f, false);
            }

            GameObject tower = LevelKit.Prefab("TowerBig_001", Inferno);
            LevelKit.PlaceOnPath(terrain, path, tower, root, length * 0.45f, -45f, 40f, true);
            LevelKit.PlaceOnPath(terrain, path, tower, root, length * 0.85f, 50f, 34f, true);

            GameObject smoke = LevelKit.Prefab("FX_Smoke_Big", Inferno);
            foreach (float along in rivers)
            {
                if (smoke == null)
                    break;

                GameObject puff = LevelKit.Spawn(smoke, root);
                Vector3 point = LevelKit.OffsetFromPath(path, along, 14f);
                puff.transform.position = new Vector3(point.x, LevelKit.MinPathHeight(path) - 5f, point.z);
            }
        }
    }
}
