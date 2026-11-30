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

        private const int Kicker = 1;
        private const int FirstChasm = 3;
        private const int Ring = 4;
        private const int Valley = 5;
        private const int SecondChasm = 6;
        private const int Finish = 9;

        private static readonly Stretch[] Course =
        {
            Stretch.Straight(25f, 0f, 12f),
            Stretch.Straight(15f, 10f, 12f),
            Stretch.Straight(25f, -12f, 12f),
            Stretch.Straight(25f, 0f, 12f),
            Stretch.Arc(-90f, 45f, -6f, 10f),
            Stretch.Arc(100f, 40f, 0f, 8f, Side.Wall, Side.Drop),
            Stretch.Straight(25f, 0f, 12f),
            Stretch.Straight(14f, 18f, 10f),
            Stretch.Straight(20f, -8f, 10f, Side.Drop, Side.Drop),
            Stretch.Straight(35f, 0f, 16f),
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
                var corridor = new Corridor(Course);

                EditorUtility.DisplayProgressBar(Title, "Course", 0.05f);
                Transform waypoints = LevelKit.BuildCourse(corridor.Segments());
                List<Vector3> path = LevelKit.ReadPath(waypoints);
                var probe = new PathProbe(path);
                float lowest = LevelKit.MinPathHeight(path);

                EditorUtility.DisplayProgressBar(Title, "Terrain", 0.15f);
                Terrain terrain = LevelKit.PrepareTerrain(path, Mathf.Max(settings.worldMargin, 80f), $"{DataFolder}/Level3_Alien_Terrain.asset");
                CorridorKit.Sculpt(terrain, probe, corridor, new TerrainStyle
                {
                    shoulder = 6f,
                    openBlend = settings.laneBlend,
                    rollingHeight = settings.rollingHeight,
                    rollingScale = settings.rollingScale,
                    hillHeight = settings.hillHeight,
                    hillScale = settings.hillScale,
                    seed = settings.terrainSeed,
                    wallHeight = 14f,
                    wallRun = 6f,
                    dropFloor = lowest - 14f,
                    dropReach = 45f
                });
                CorridorKit.RaiseEdges(terrain, 35f, path[0].y + 18f, 24f, settings.terrainSeed);

                EditorUtility.DisplayProgressBar(Title, "Chasms and islands", 0.35f);
                List<(float along, float width)> chasms = Chasms(corridor);
                foreach (var chasm in chasms)
                    LevelKit.CarveGaps(terrain, path, new List<float> { chasm.along }, 40f, chasm.width, terrain.transform.position.y, 0.4f);

                Bridge islands = MakeIslands(path, corridor);
                CorridorKit.BuildBridge(terrain, islands);
                LevelKit.ClearDetails(terrain);
                LevelKit.SetKillHeight(lowest - 8f);
                BuildVoid(terrain, lowest - 10f);

                EditorUtility.DisplayProgressBar(Title, "Paint", 0.45f);
                CorridorKit.Paint(terrain, probe, corridor, islands,
                    LevelKit.MakeColorLayer(DataFolder, "Alien_Moss", new Color(0.3f, 0.18f, 0.46f), new Color(0.42f, 0.26f, 0.6f), 14f, 7),
                    LevelKit.MakeColorLayer(DataFolder, "Alien_Cliff", new Color(0.26f, 0.2f, 0.46f), new Color(0.36f, 0.28f, 0.58f), 9f, 8),
                    LevelKit.MakeColorLayer(DataFolder, "Alien_Trail", new Color(0.26f, 0.5f, 0.56f), new Color(0.34f, 0.6f, 0.66f), 6f, 9),
                    24f, 38f, 3f);

                EditorUtility.DisplayProgressBar(Title, "Plants and crystals", 0.6f);
                var scatter = Object.FindAnyObjectByType<Rush.Race.VegetationScatter>();
                if (scatter != null)
                    LevelKit.InvokePrivate(scatter, "ClearScatter");
                Transform scenery = LevelKit.ResetRoot("Scenery");
                var trunks = new List<GameObject>();
                var solids = new List<GameObject>();
                int placed = CorridorKit.Frame(terrain, probe, corridor, islands, lowest - 6f, 71, scenery, SceneryRules(trunks, solids));
                LevelKit.AddColliders(scenery, trunks, solids);

                BuildLandmarks(terrain, path, corridor, chasms, islands);
                BuildSky(path, chasms[chasms.Count - 1].along);

                EditorUtility.DisplayProgressBar(Title, "Light and sky", 0.85f);
                LevelKit.SetupSun(new Vector3(38f, 30f, 0f), new Color(0.85f, 0.9f, 1f), 1.2f);
                LevelKit.SetupAtmosphere(
                    LevelKit.ProceduralSky($"{DataFolder}/M_AlienSky.mat", new Color(0.55f, 0.3f, 0.9f), new Color(0.2f, 0.1f, 0.3f), 0.95f, 1.6f),
                    new Color(0.55f, 0.45f, 0.9f), new Color(0.3f, 0.5f, 0.6f), new Color(0.12f, 0.08f, 0.18f),
                    new Color(0.42f, 0.32f, 0.62f), 0.0035f);
                LevelKit.SetupVolume($"{DataFolder}/Alien_Volume.asset", 25f, 10f, 0.1f, new Color(0.95f, 0.92f, 1f), 1f);
                LevelKit.SetupMotes(new Color(0.4f, 1f, 0.95f, 0.9f), new Color(1f, 0.5f, 0.9f, 0.9f), -0.01f, 60f, 0.06f, 0.2f);
                LevelKit.SetMovement(movement);
                CorridorKit.SetGooWidth(60f);
                LevelKit.PlacePlayer(terrain, path);

                LevelKit.SaveScene();
                Debug.Log($"Alien builder: Level3_Alien built and saved ({corridor.Length:0} m, {placed} scenery props).");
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
                s.moundCount = 0;
                s.fieldMoundCount = 0;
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

        private static List<(float along, float width)> Chasms(Corridor corridor)
        {
            return new List<(float along, float width)>
            {
                (corridor.StartOf(FirstChasm) + 12f, 2f),
                (corridor.StartOf(SecondChasm) + 13f, 4f),
                (corridor.StartOf(Finish) + 7f, 6f),
            };
        }

        private static void BuildVoid(Terrain terrain, float height)
        {
            Transform root = LevelKit.ResetRoot("Void");
            Vector3 size = terrain.terrainData.size;
            Vector3 origin = terrain.transform.position;

            string path = $"{DataFolder}/M_AlienVoid.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", new Color(0.55f, 0.3f, 0.82f));
            EditorUtility.SetDirty(material);

            GameObject mist = GameObject.CreatePrimitive(PrimitiveType.Plane);
            mist.name = "VoidMist";
            mist.transform.SetParent(root, false);
            mist.transform.position = new Vector3(origin.x + size.x * 0.5f, height, origin.z + size.z * 0.5f);
            mist.transform.localScale = new Vector3(size.x / 10f + 20f, 1f, size.z / 10f + 20f);
            Object.DestroyImmediate(mist.GetComponent<Collider>());
            var renderer = mist.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Bridge MakeIslands(List<Vector3> path, Corridor corridor)
        {
            var islands = new Bridge
            {
                start = LevelKit.PointOnPath(path, corridor.StartOf(Valley)),
                end = LevelKit.PointOnPath(path, corridor.EndOf(Valley)),
                halfTop = 3.5f,
                slopeRun = 3f
            };

            float length = islands.Length;
            islands.gaps = new[]
            {
                (0.2f, 8f),
                (0.2f + 17f / length, 9f),
                (0.2f + 34f / length, 10f)
            };
            return islands;
        }

        private static List<FrameSpec> SceneryRules(List<GameObject> trunks, List<GameObject> solids)
        {
            var rules = new List<FrameSpec>();

            foreach (int i in new[] { 1, 3, 5, 7 })
                rules.Add(new FrameSpec(Prefab($"SP_Rock0{i}"), 6f, 12f, 1.5f, 10f, 7f, 0f, 22, wallsOnly: true));

            for (int i = 1; i <= 9; i++)
                rules.Add(new FrameSpec(Prefab($"SP_Plant0{i}"), 0.8f, 2.2f, 0.5f, 7f, 5f, 0.45f, 14));

            for (int i = 1; i <= 2; i++)
                rules.Add(new FrameSpec(Prefab($"SP_Stone0{i}"), 0.4f, 1f, 0.5f, 5f, 4f, 0.35f, 35));

            for (int i = 1; i <= 2; i++)
            {
                GameObject crystal = Prefab($"SP_Crystal0{i}");
                solids.Add(crystal);
                rules.Add(new FrameSpec(crystal, 1.5f, 4f, 3f, 14f, 10f, 0.5f, 18));
            }

            for (int i = 1; i <= 4; i++)
            {
                GameObject tree = Prefab($"SP_Tree0{i}");
                trunks.Add(tree);
                rules.Add(new FrameSpec(tree, 8f, 15f, 8f, 40f, 12f, 0.4f, 22));
            }

            foreach (int i in new[] { 2, 4, 6, 8 })
            {
                GameObject rock = Prefab($"SP_Rock0{i}");
                solids.Add(rock);
                rules.Add(new FrameSpec(rock, 3f, 7f, 10f, 35f, 16f, 0.45f, 12));
            }

            for (int i = 1; i <= 3; i++)
                rules.Add(new FrameSpec(Prefab($"SP_Mountain0{i}"), 25f, 45f, 55f, 95f, 40f, 0.3f, 4));

            return rules;
        }

        private static GameObject Prefab(string name) => LevelKit.Prefab(name, SpaceDemo);

        private static void BuildLandmarks(Terrain terrain, List<Vector3> path, Corridor corridor,
                                           List<(float along, float width)> chasms, Bridge islands)
        {
            Transform root = LevelKit.ResetRoot("Landmarks");
            float length = LevelKit.PathLength(path);

            GameObject antenna = Prefab("SP_Sci-fi_Antenna");
            LevelKit.PlaceOnPath(terrain, path, antenna, root, 8f, -8f, 8f, false);
            LevelKit.PlaceOnPath(terrain, path, antenna, root, length - 6f, 10f, 8f, false);
            LevelKit.PlaceOnPath(terrain, path, LevelKit.Prefab("spaceship", AlienWorld), root, length - 4f, -14f, 5f, true);

            GameObject crystal = Prefab("SP_Crystal01");
            GameObject marker = Prefab("SP_Crystal02");

            float takeoff = corridor.EndOf(Kicker);
            for (int k = 1; k <= 6; k++)
            {
                float along = takeoff + 2.6f * k;
                float lift = 1f + 3.4f * Mathf.Sin(Mathf.PI * k / 7f);
                Float(crystal, root, LevelKit.PointOnPath(path, along) + Vector3.up * lift, 1.2f);
            }

            foreach (var chasm in chasms)
            {
                float side = corridor.Sample(chasm.along - 9f).halfWidth + 2f;
                LevelKit.PlaceOnPath(terrain, path, marker, root, chasm.along - 9f, -side, 3f, true);
                LevelKit.PlaceOnPath(terrain, path, marker, root, chasm.along - 9f, side, 3f, true);
            }

            var abyss = chasms[chasms.Count - 1];
            foreach (float along in new[] { abyss.along - abyss.width * 0.5f - 2f, abyss.along + abyss.width * 0.5f + 2.5f })
            {
                float side = corridor.Sample(along).halfWidth + 1f;
                LevelKit.PlaceOnPath(terrain, path, crystal, root, along, -side, 5f, true);
                LevelKit.PlaceOnPath(terrain, path, crystal, root, along, side, 5f, true);
            }

            Vector3 chord = islands.end - islands.start;
            chord.y = 0f;
            Vector3 across = Vector3.Cross(Vector3.up, chord.normalized);
            Vector3 entrance = islands.start + chord.normalized * 3f;
            PlaceAt(terrain, marker, root, entrance + across * (islands.halfTop + 1f), 3f, chord);
            PlaceAt(terrain, marker, root, entrance - across * (islands.halfTop + 1f), 3f, chord);

            float ringStart = corridor.StartOf(Ring);
            float ringEnd = corridor.EndOf(Ring);
            for (float along = ringStart + 5f; along < ringEnd - 3f; along += 10f)
                LevelKit.PlaceOnPath(terrain, path, crystal, root, along, -(corridor.Sample(along).halfWidth + 3f), 2.5f, true);
            PlaceAt(terrain, crystal, root, LevelKit.OffsetFromPath(path, (ringStart + ringEnd) * 0.5f, -45f), 28f, Vector3.forward);

            Vector3 end = LevelKit.PointOnPath(path, length);
            Vector3 endForward = end - LevelKit.PointOnPath(path, length - 10f);
            endForward.y = 0f;
            PlaceAt(terrain, crystal, root, end + endForward.normalized * 35f, 50f, endForward);
        }

        private static void Float(GameObject prefab, Transform root, Vector3 position, float height)
        {
            if (prefab == null)
                return;

            GameObject instance = LevelKit.Spawn(prefab, root);
            Bounds bounds = LevelKit.PrefabBounds(prefab);
            instance.transform.localScale = Vector3.one * (height / Mathf.Max(0.01f, bounds.size.y));
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, position.x * 37f, 0f));
            LevelKit.RemoveColliders(instance);
        }

        private static void PlaceAt(Terrain terrain, GameObject prefab, Transform root, Vector3 point, float height, Vector3 facing)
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
            LevelKit.RemoveColliders(instance);
        }

        private static void BuildSky(List<Vector3> path, float abyss)
        {
            Transform root = LevelKit.ResetRoot("Sky");
            float length = LevelKit.PathLength(path);
            var random = new System.Random(29);

            GameObject planet = Prefab("SP_Planet");
            if (planet != null)
            {
                Vector3 forward = LevelKit.PointOnPath(path, abyss + 5f) - LevelKit.PointOnPath(path, abyss - 5f);
                forward.y = 0f;
                GameObject instance = LevelKit.Spawn(planet, root);
                instance.transform.position = LevelKit.PointOnPath(path, abyss) + forward.normalized * 190f + Vector3.up * 75f;
                instance.transform.localScale = Vector3.one * (90f / LevelKit.PrefabSize(planet).y);
            }

            GameObject[] rocks =
            {
                Prefab("SP_Rock02"),
                Prefab("SP_Rock04"),
                Prefab("SP_Rock06"),
                Prefab("SP_Rock08"),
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
