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

        private const int RiverSchool = 2;
        private const int Lookout = 3;
        private const int Gorge = 4;
        private const int Lake = 5;
        private const int Exit = 6;

        private static readonly Stretch[] Course =
        {
            Stretch.Straight(25f, 0f, 14f),
            Stretch.Arc(40f, 72f, -10f, 12f),
            Stretch.Straight(25f, 0f, 14f),
            Stretch.Straight(25f, 10f, 10f),
            Stretch.Arc(-20f, 172f, -12f, 7f, Side.Wall, Side.Wall),
            Stretch.Arc(-120f, 40f, 0f, 7f, Side.Drop, Side.Wall),
            Stretch.Arc(30f, 57f, 5f, 12f),
            Stretch.Straight(22f, 0f, 16f),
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
                var corridor = new Corridor(Course);

                EditorUtility.DisplayProgressBar(Title, "Course", 0.05f);
                Transform waypoints = LevelKit.BuildCourse(corridor.Segments());
                List<Vector3> path = LevelKit.ReadPath(waypoints);
                var probe = new PathProbe(path);
                float lavaLevel = LevelKit.MinPathHeight(path) - 3f;

                EditorUtility.DisplayProgressBar(Title, "Terrain", 0.15f);
                Terrain terrain = LevelKit.PrepareTerrain(path, Mathf.Max(settings.worldMargin, 90f), $"{DataFolder}/Level2_Volcano_Terrain.asset");
                CorridorKit.Sculpt(terrain, probe, corridor, new TerrainStyle
                {
                    shoulder = 6f,
                    openBlend = settings.laneBlend,
                    rollingHeight = settings.rollingHeight,
                    rollingScale = settings.rollingScale,
                    hillHeight = settings.hillHeight,
                    hillScale = settings.hillScale,
                    seed = settings.terrainSeed,
                    wallHeight = 13f,
                    wallRun = 7f,
                    dropFloor = lavaLevel - 4f,
                    dropReach = 45f
                });

                EditorUtility.DisplayProgressBar(Title, "Volcano and rim", 0.3f);
                CorridorKit.RaiseEdges(terrain, 35f, path[0].y + 18f, 22f, settings.terrainSeed);
                Vector3 craterTop = BuildVolcano(terrain, path);

                EditorUtility.DisplayProgressBar(Title, "Rivers and bridge", 0.4f);
                List<(float along, float width)> rivers = Rivers(corridor);
                foreach (var river in rivers)
                    LevelKit.CarveGaps(terrain, path, new List<float> { river.along }, 40f, river.width, lavaLevel - settings.gapDepth);

                Bridge bridge = MakeBridge(path, corridor);
                CorridorKit.BuildBridge(terrain, bridge);
                LevelKit.ClearDetails(terrain);

                EditorUtility.DisplayProgressBar(Title, "Paint", 0.5f);
                CorridorKit.Paint(terrain, probe, corridor, bridge,
                    LevelKit.MakeColorLayer(DataFolder, "Volcano_Ground", new Color(0.17f, 0.1f, 0.08f), new Color(0.26f, 0.16f, 0.12f), 12f, 3),
                    LevelKit.MakeColorLayer(DataFolder, "Volcano_Cliff", new Color(0.3f, 0.15f, 0.1f), new Color(0.45f, 0.24f, 0.16f), 9f, 4),
                    LevelKit.MakeColorLayer(DataFolder, "Volcano_Trail", new Color(0.3f, 0.26f, 0.24f), new Color(0.4f, 0.35f, 0.32f), 6f, 5),
                    26f, 40f);

                EditorUtility.DisplayProgressBar(Title, "Lava", 0.6f);
                BuildLava(terrain, lavaLevel, craterTop);
                LevelKit.SetKillHeight(lavaLevel - 0.3f);

                EditorUtility.DisplayProgressBar(Title, "Rocks", 0.7f);
                var scatter = Object.FindAnyObjectByType<Rush.Race.VegetationScatter>();
                if (scatter != null)
                    LevelKit.InvokePrivate(scatter, "ClearScatter");
                Transform scenery = LevelKit.ResetRoot("Scenery");
                int placed = CorridorKit.Frame(terrain, probe, corridor, bridge, lavaLevel, 51, scenery, SceneryRules());

                BuildLandmarks(terrain, path, corridor, rivers, bridge, lavaLevel, craterTop);

                EditorUtility.DisplayProgressBar(Title, "Light and sky", 0.9f);
                LevelKit.SetupSun(new Vector3(22f, 175f, 0f), new Color(1f, 0.62f, 0.42f), 1.3f);
                LevelKit.SetupAtmosphere(LevelKit.FindMaterial("Skybox_1", Inferno),
                    new Color(0.85f, 0.5f, 0.4f), new Color(0.4f, 0.18f, 0.12f), new Color(0.12f, 0.06f, 0.05f),
                    new Color(0.55f, 0.23f, 0.12f), 0.0038f);
                LevelKit.SetupVolume($"{DataFolder}/Volcano_Volume.asset", 15f, 15f, 0.1f, new Color(1f, 0.88f, 0.8f), 1f);
                LevelKit.SetupMotes(new Color(1f, 0.55f, 0.15f, 1f), new Color(1f, 0.3f, 0.05f, 1f), -0.08f, 70f, 0.05f, 0.12f);
                LevelKit.SetMovement(AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Project/Data/PlayerMovement.asset"));
                CorridorKit.SetGooWidth(60f);
                LevelKit.PlacePlayer(terrain, path);

                LevelKit.SaveScene();
                Debug.Log($"Volcano builder: Level2_Volcano built and saved ({corridor.Length:0} m, {placed} scenery props).");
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
                s.moundCount = 0;
                s.fieldMoundCount = 0;
                s.worldMargin = 90f;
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

        private static List<(float along, float width)> Rivers(Corridor corridor)
        {
            return new List<(float along, float width)>
            {
                (corridor.StartOf(RiverSchool) + 12f, 3f),
                (corridor.EndOf(Gorge) - 8f, 4.5f),
                (corridor.StartOf(Exit) + 18f, 4f),
            };
        }

        private static Bridge MakeBridge(List<Vector3> path, Corridor corridor)
        {
            return new Bridge
            {
                start = LevelKit.PointOnPath(path, corridor.StartOf(Lake)),
                end = LevelKit.PointOnPath(path, corridor.EndOf(Lake)),
                halfTop = 3f,
                slopeRun = 2.5f,
                gaps = new[] { (0.36f, 4f), (0.64f, 4f) }
            };
        }

        private static Vector3 BuildVolcano(Terrain terrain, List<Vector3> path)
        {
            Vector3 start = path[0];
            Vector3 forward = LevelKit.PointOnPath(path, 10f) - start;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;

            Vector3 center = start - forward * 62f;
            float peak = start.y + 46f;
            const float craterDepth = 9f;
            CorridorKit.Cone(terrain, center, 52f, peak, start.y - 2f, 9f, craterDepth);
            return new Vector3(center.x, peak - craterDepth, center.z);
        }

        private static List<FrameSpec> SceneryRules()
        {
            return new List<FrameSpec>
            {
                new FrameSpec(Prefab("Cliff_003"), 8f, 14f, 1.5f, 10f, 6f, 0f, 30, wallsOnly: true),
                new FrameSpec(Prefab("Cliff_004"), 8f, 14f, 1.5f, 10f, 6f, 0f, 30, wallsOnly: true),
                new FrameSpec(Prefab("Cliff_005"), 8f, 14f, 1.5f, 10f, 6f, 0f, 30, wallsOnly: true),
                new FrameSpec(Prefab("Coal_002"), 0.4f, 0.8f, 0.3f, 2.5f, 3f, 0.3f, 100),
                new FrameSpec(Prefab("StoneSmall_001"), 0.3f, 0.7f, 0.5f, 5f, 4f, 0.35f, 40),
                new FrameSpec(Prefab("StoneSmall_004"), 0.3f, 0.7f, 0.5f, 5f, 4f, 0.35f, 40),
                new FrameSpec(Prefab("RockSmall_002"), 0.8f, 1.6f, 1.5f, 8f, 6f, 0.4f, 40),
                new FrameSpec(Prefab("RockSmall_004"), 0.8f, 1.6f, 1.5f, 8f, 6f, 0.4f, 40),
                new FrameSpec(Prefab("Grass_001"), 0.5f, 1f, 1f, 6f, 5f, 0.5f, 30),
                new FrameSpec(Prefab("Grass_003"), 0.5f, 1f, 1f, 6f, 5f, 0.5f, 30),
                new FrameSpec(Prefab("Bone_003"), 0.6f, 1.2f, 1f, 5f, 16f, 0.45f, 8),
                new FrameSpec(Prefab("RockMid_002"), 1.5f, 3.5f, 5f, 16f, 9f, 0.45f, 30, removeColliders: false),
                new FrameSpec(Prefab("RockMid_004"), 1.5f, 3.5f, 5f, 16f, 9f, 0.45f, 30, removeColliders: false),
                new FrameSpec(Prefab("Spike_001"), 2f, 5f, 4f, 16f, 14f, 0.5f, 14, removeColliders: false),
                new FrameSpec(Prefab("RockBig_001"), 4f, 9f, 12f, 36f, 16f, 0.45f, 16, removeColliders: false),
                new FrameSpec(Prefab("RockBig_004"), 4f, 9f, 12f, 36f, 16f, 0.45f, 16, removeColliders: false),
                new FrameSpec(Prefab("Crag_001"), 9f, 18f, 22f, 70f, 22f, 0.4f, 14, removeColliders: false),
                new FrameSpec(Prefab("Crag_003"), 9f, 18f, 22f, 70f, 22f, 0.4f, 14, removeColliders: false),
            };
        }

        private static GameObject Prefab(string name) => LevelKit.Prefab(name, Inferno);

        private static void BuildLava(Terrain terrain, float lavaLevel, Vector3 craterTop)
        {
            Transform root = LevelKit.ResetRoot("Lava");
            Vector3 size = terrain.terrainData.size;
            Vector3 origin = terrain.transform.position;
            Material material = LevelKit.FindMaterial("Lava", Inferno);

            MakeLavaPlane(root, "LavaSea", new Vector3(origin.x + size.x * 0.5f, lavaLevel, origin.z + size.z * 0.5f),
                new Vector3(size.x / 10f + 20f, 1f, size.z / 10f + 20f), material);
            MakeLavaPlane(root, "CraterLava", craterTop + Vector3.up * 2f, new Vector3(1.8f, 1f, 1.8f), material);
        }

        private static void MakeLavaPlane(Transform root, string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject lava = GameObject.CreatePrimitive(PrimitiveType.Plane);
            lava.name = name;
            lava.transform.SetParent(root, false);
            lava.transform.position = position;
            lava.transform.localScale = scale;
            Object.DestroyImmediate(lava.GetComponent<Collider>());
            if (material != null)
                lava.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path, Corridor corridor,
                                           List<(float along, float width)> rivers, Bridge bridge, float lavaLevel, Vector3 craterTop)
        {
            Transform root = LevelKit.ResetRoot("Landmarks");
            LevelKit.ResetRoot("Sky");
            float length = LevelKit.PathLength(path);

            GameObject column = Prefab("ColumnBig_001");
            LevelKit.PlaceOnPath(terrain, path, column, root, 8f, -10f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, 8f, 10f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, length - 6f, -11f, 9f, false);
            LevelKit.PlaceOnPath(terrain, path, column, root, length - 6f, 11f, 9f, false);

            GameObject brazier = Prefab("Brazier_002");
            GameObject smoke = Prefab("FX_Smoke_Big");
            foreach (var river in rivers)
            {
                float side = corridor.Sample(river.along - 9f).halfWidth + 2.5f;
                LevelKit.PlaceOnPath(terrain, path, brazier, root, river.along - 9f, -side, 2.2f, false);
                LevelKit.PlaceOnPath(terrain, path, brazier, root, river.along - 9f, side, 2.2f, false);

                if (smoke != null)
                {
                    GameObject puff = LevelKit.Spawn(smoke, root);
                    Vector3 point = LevelKit.OffsetFromPath(path, river.along, 16f);
                    puff.transform.position = new Vector3(point.x, lavaLevel, point.z);
                }
            }

            Vector3 chord = bridge.end - bridge.start;
            chord.y = 0f;
            Vector3 across = Vector3.Cross(Vector3.up, chord.normalized);
            Vector3 entrance = bridge.start + chord.normalized * 5f;
            PlaceAt(terrain, brazier, root, entrance + across * (bridge.halfTop + 1.5f), 2.2f, chord, false);
            PlaceAt(terrain, brazier, root, entrance - across * (bridge.halfTop + 1.5f), 2.2f, chord, false);

            float lakeMiddle = (corridor.StartOf(Lake) + corridor.EndOf(Lake)) * 0.5f;
            GameObject broken1 = Prefab("ColumnBigBroken_001");
            GameObject broken2 = Prefab("ColumnBigBroken_002");
            PlaceAt(terrain, broken1, root, LevelKit.OffsetFromPath(path, lakeMiddle - 12f, -44f), 13f, Vector3.forward, true);
            PlaceAt(terrain, broken2, root, LevelKit.OffsetFromPath(path, lakeMiddle + 10f, -50f), 11f, Vector3.right, true);
            LevelKit.PlaceOnPath(terrain, path, broken1, root, corridor.EndOf(Lookout) - 4f, 9f, 8f, false);
            LevelKit.PlaceOnPath(terrain, path, broken2, root, corridor.EndOf(Lookout) - 2f, -10f, 7f, false);

            GameObject smokeMedium = Prefab("FX_Smoke_Medium");
            if (smokeMedium != null)
            {
                GameObject haze = LevelKit.Spawn(smokeMedium, root);
                Vector3 point = LevelKit.OffsetFromPath(path, lakeMiddle, -40f);
                haze.transform.position = new Vector3(point.x, lavaLevel, point.z);
            }

            if (smoke != null)
            {
                GameObject plume = LevelKit.Spawn(smoke, root);
                plume.transform.position = craterTop + Vector3.up * 3f;
                plume.transform.localScale = Vector3.one * 3f;
            }

            LevelKit.PlaceOnPath(terrain, path, Prefab("StatueKnight_002"), root, length - 2f, 10f, 7f, false);
            LevelKit.PlaceOnPath(terrain, path, Prefab("PlatformStar_001"), root, length - 2f, 0f, 1f, true);

            Vector3 end = LevelKit.PointOnPath(path, length);
            Vector3 endForward = end - LevelKit.PointOnPath(path, length - 10f);
            endForward.y = 0f;
            PlaceAt(terrain, Prefab("TowerBig_001"), root, end + endForward.normalized * 38f, 46f, -endForward, true);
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
            instance.transform.SetPositionAndRotation(ground - Vector3.up * (bounds.min.y * scale),
                Quaternion.LookRotation(facing.sqrMagnitude > 0.001f ? facing.normalized : Vector3.forward));
            if (removeColliders)
                LevelKit.RemoveColliders(instance);
        }
    }
}
