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
    public struct ScatterSpec
    {
        public GameObject prefab;
        public int count;
        public float minHeight;
        public float maxHeight;
        public float minPathDistance;
        public bool removeColliders;

        public ScatterSpec(GameObject prefab, int count, float minHeight, float maxHeight, float minPathDistance, bool removeColliders)
        {
            this.prefab = prefab;
            this.count = count;
            this.minHeight = minHeight;
            this.maxHeight = maxHeight;
            this.minPathDistance = minPathDistance;
            this.removeColliders = removeColliders;
        }
    }

    public static class LevelKit
    {
        public const string BaseScene = "Assets/_Project/Scenes/Level1_Meadow.unity";
        private const string ParticlesUnlitGuid = "e823cd5b5d27c0f4b8256e7c12ee3e6d";

        public static bool OpenCopyOfBase(string targetScene, string title)
        {
            if (!File.Exists(BaseScene))
            {
                EditorUtility.DisplayDialog(title, "Build Level 1 - Meadow first: it is the base scene for the other levels.", "OK");
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;

            if (File.Exists(targetScene) &&
                !EditorUtility.DisplayDialog(title, $"{Path.GetFileNameWithoutExtension(targetScene)} already exists. Rebuild it?", "Rebuild", "Cancel"))
                return false;

            if (!File.Exists(targetScene))
                AssetDatabase.CopyAsset(BaseScene, targetScene);

            EditorSceneManager.OpenScene(targetScene, OpenSceneMode.Single);
            return true;
        }

        public static void SaveScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        public static Transform BuildCourse((float length, float slope, float turn)[] course)
        {
            var withWidth = new List<(float length, float slope, float turn, float width)>();
            foreach (var stretch in course)
                withWidth.Add((stretch.length, stretch.slope, stretch.turn, 8f));
            return BuildCourse(withWidth);
        }

        public static Transform BuildCourse(List<(float length, float slope, float turn, float width)> course)
        {
            var builder = Object.FindAnyObjectByType<TrackBuilder>();
            var so = new SerializedObject(builder);
            so.FindProperty("buildPieces").boolValue = false;

            SerializedProperty segments = so.FindProperty("segments");
            segments.ClearArray();
            foreach (var stretch in course)
            {
                segments.InsertArrayElementAtIndex(segments.arraySize);
                SerializedProperty element = segments.GetArrayElementAtIndex(segments.arraySize - 1);
                element.FindPropertyRelative("length").floatValue = stretch.length;
                element.FindPropertyRelative("slope").floatValue = stretch.slope;
                element.FindPropertyRelative("turn").floatValue = stretch.turn;
                element.FindPropertyRelative("gapBefore").floatValue = 0f;
                element.FindPropertyRelative("width").floatValue = stretch.width;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(builder, "BuildTrack");
            return builder.transform.Find("Waypoints");
        }

        public static List<float> CrestDistances((float length, float slope, float turn)[] course, float minSlope)
        {
            var crests = new List<float>();
            float along = 0f;
            for (int i = 0; i < course.Length; i++)
            {
                along += course[i].length;
                bool nextGoesDown = i + 1 < course.Length && course[i + 1].slope < 0f;
                if (course[i].slope >= minSlope && nextGoesDown)
                    crests.Add(along);
            }
            return crests;
        }

        public static Terrain PrepareTerrain(List<Vector3> path, LevelSettings settings, string terrainAsset)
        {
            return PrepareTerrain(path, settings.worldMargin, terrainAsset);
        }

        public static Terrain PrepareTerrain(List<Vector3> path, float margin, string terrainAsset)
        {
            var terrain = Object.FindAnyObjectByType<Terrain>();
            string source = AssetDatabase.GetAssetPath(terrain.terrainData);
            if (source != terrainAsset)
            {
                if (!File.Exists(terrainAsset))
                    AssetDatabase.CopyAsset(source, terrainAsset);

                var copy = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainAsset);
                terrain.terrainData = copy;
                terrain.GetComponent<TerrainCollider>().terrainData = copy;
            }

            Vector3 min = path[0];
            Vector3 max = path[0];
            foreach (Vector3 point in path)
            {
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }

            TerrainData data = terrain.terrainData;
            data.size = new Vector3(max.x - min.x + margin * 2f, 120f, max.z - min.z + margin * 2f);
            terrain.transform.position = new Vector3(min.x - margin, -50f, min.z - margin);
            terrain.detailObjectDistance = 70f;
            terrain.heightmapPixelError = 4f;
            data.detailPrototypes = new DetailPrototype[0];
            return terrain;
        }

        public static void ShapeTerrain(Terrain terrain, LevelSettings settings)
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

            InvokePrivate(shaper, "ShapeTerrain");
        }

        public static void AddMounds(Terrain terrain, List<Vector3> path, LevelSettings settings)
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

            float spread = Mathf.Max(0f, Mathf.Min(settings.fieldMoundSpread, settings.worldMargin - settings.edgeFalloff));
            for (int i = 0; i < settings.fieldMoundCount; i++)
            {
                float along = Mathf.Lerp(start, end, (float)random.NextDouble());
                float side = ((float)random.NextDouble() * 2f - 1f) * spread;
                StampMound(terrain, heights, OffsetFromPath(path, along, side), settings, random);
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        private static void StampMound(Terrain terrain, float[,] heights, Vector3 center, LevelSettings settings, System.Random random)
        {
            TerrainData data = terrain.terrainData;
            Vector3 size = data.size;
            float radius = Mathf.Lerp(settings.moundRadiusMin, settings.moundRadiusMax, (float)random.NextDouble());
            float height = Mathf.Lerp(settings.moundHeightMin, settings.moundHeightMax, (float)random.NextDouble());
            height = Mathf.Min(height, radius * settings.moundMaxSteepness);

            ForEachTexelNear(terrain, center, radius, (z, x, world) =>
            {
                float distance = Vector2.Distance(world, new Vector2(center.x, center.z));
                if (distance >= radius)
                    return;

                float bump = height * 0.5f * (1f + Mathf.Cos(Mathf.PI * distance / radius));
                heights[z, x] = Mathf.Clamp01(heights[z, x] + bump / size.y);
            });
        }

        public static void CarveGaps(Terrain terrain, List<Vector3> path, List<float> distances,
                                     float halfLength, float width, float floorWorldY, float edgeSoftness = 2f)
        {
            if (distances.Count == 0 || width <= 0f)
                return;

            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
            float[,] heights = data.GetHeights(0, 0, resolution, resolution);
            float floor = Mathf.Clamp01((floorWorldY - terrain.transform.position.y) / data.size.y);
            float half = width * 0.5f;

            foreach (float along in distances)
            {
                Vector3 a3 = OffsetFromPath(path, along, -halfLength);
                Vector3 b3 = OffsetFromPath(path, along, halfLength);
                var a = new Vector2(a3.x, a3.z);
                var b = new Vector2(b3.x, b3.z);
                Vector3 mid = (a3 + b3) * 0.5f;

                ForEachTexelNear(terrain, mid, halfLength + half + edgeSoftness, (z, x, world) =>
                {
                    float distance = DistanceToSegment(world, a, b);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(half + edgeSoftness, half - 0.5f, distance));
                    if (t > 0f)
                        heights[z, x] = Mathf.Lerp(heights[z, x], Mathf.Min(heights[z, x], floor), t);
                });
            }

            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        public static void ApplyEdgeFalloff(Terrain terrain, LevelSettings settings)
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

        private delegate void TexelAction(int z, int x, Vector2 world);

        private static void ForEachTexelNear(Terrain terrain, Vector3 center, float radius, TexelAction action)
        {
            TerrainData data = terrain.terrainData;
            int resolution = data.heightmapResolution;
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
                    action(z, x, world);
                }
            }
        }

        public static void PaintBySlope(Terrain terrain, TerrainLayer flat, TerrainLayer steep, float steepStart, float steepFull)
        {
            TerrainData data = terrain.terrainData;
            data.terrainLayers = new[] { flat, steep };

            int resolution = data.alphamapResolution;
            var alphas = new float[resolution, resolution, 2];
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float steepness = data.GetSteepness(x / (resolution - 1f), z / (resolution - 1f));
                    float amount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(steepStart, steepFull, steepness));
                    alphas[z, x, 0] = 1f - amount;
                    alphas[z, x, 1] = amount;
                }
            }

            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);
        }

        public static TerrainLayer MakeColorLayer(string folder, string name, Color dark, Color light, float tile, int seed)
        {
            string texturePath = $"{folder}/{name}.png";
            File.WriteAllBytes(texturePath, PaintNoise(dark, light, seed).EncodeToPNG());
            AssetDatabase.ImportAsset(texturePath);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            string layerPath = $"{folder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, layerPath);
            }

            layer.diffuseTexture = texture;
            layer.normalMapTexture = null;
            layer.tileSize = new Vector2(tile, tile);
            layer.smoothness = 0f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        private static Texture2D PaintNoise(Color dark, Color light, int seed)
        {
            const int size = 256;
            var random = new System.Random(seed);
            var waves = new (int fx, int fy, float phase, float amplitude)[6];
            for (int i = 0; i < waves.Length; i++)
                waves[i] = (random.Next(1, 6), random.Next(-5, 6), (float)random.NextDouble() * 6.283f, 1f / (i + 1));

            var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float value = 0f;
                    float total = 0f;
                    foreach (var wave in waves)
                    {
                        value += Mathf.Sin(6.283f * (wave.fx * u + wave.fy * v) + wave.phase) * wave.amplitude;
                        total += wave.amplitude;
                    }
                    texture.SetPixel(x, y, Color.Lerp(dark, light, 0.5f + 0.5f * value / total));
                }
            }
            texture.Apply();
            return texture;
        }

        public static void Scatter(Terrain terrain, Transform waypoints, LevelSettings settings, int seed, float maxSlope, List<ScatterSpec> specs)
        {
            var scatter = Object.FindAnyObjectByType<VegetationScatter>();
            var so = new SerializedObject(scatter);
            so.FindProperty("terrain").objectReferenceValue = terrain;
            so.FindProperty("pathRoot").objectReferenceValue = waypoints;
            so.FindProperty("seed").intValue = seed;
            so.FindProperty("maxPathDistance").floatValue = Mathf.Max(20f, settings.worldMargin - settings.edgeFalloff * 0.5f);
            so.FindProperty("maxSlope").floatValue = maxSlope;

            SerializedProperty entries = so.FindProperty("entries");
            entries.ClearArray();
            foreach (ScatterSpec spec in specs)
            {
                if (spec.prefab == null)
                    continue;

                float height = PrefabSize(spec.prefab).y;
                entries.InsertArrayElementAtIndex(entries.arraySize);
                SerializedProperty entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("prefab").objectReferenceValue = spec.prefab;
                entry.FindPropertyRelative("count").intValue = spec.count;
                entry.FindPropertyRelative("minScale").floatValue = spec.minHeight / height;
                entry.FindPropertyRelative("maxScale").floatValue = spec.maxHeight / height;
                entry.FindPropertyRelative("minPathDistance").floatValue = spec.minPathDistance;
                entry.FindPropertyRelative("removeColliders").boolValue = spec.removeColliders;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            InvokePrivate(scatter, "Scatter");
            SnapToGround(terrain, scatter.transform.Find("Scattered"));
        }

        public static void SnapToGround(Terrain terrain, Transform root)
        {
            if (root == null)
                return;

            foreach (Transform child in root)
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                if (source == null)
                    continue;

                Bounds bounds = PrefabBounds(source);
                float scale = child.localScale.y;
                Vector3 ground = OnTerrain(terrain, child.position);
                child.position = new Vector3(ground.x, ground.y - bounds.min.y * scale - 0.15f * scale, ground.z);
            }
        }

        public static void AddColliders(Transform root, IEnumerable<GameObject> trunks, IEnumerable<GameObject> solids)
        {
            if (root == null)
                return;

            var trunkSet = new HashSet<GameObject>(trunks);
            var solidSet = new HashSet<GameObject>(solids);
            foreach (Transform child in root)
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(child.gameObject);
                if (source == null || child.GetComponentInChildren<Collider>() != null)
                    continue;

                Bounds bounds = PrefabBounds(source);
                if (trunkSet.Contains(source))
                {
                    var capsule = child.gameObject.AddComponent<CapsuleCollider>();
                    capsule.radius = Mathf.Max(0.15f, Mathf.Min(bounds.size.x, bounds.size.z) * 0.08f);
                    capsule.height = bounds.size.y * 0.6f;
                    capsule.center = new Vector3(bounds.center.x, bounds.min.y + bounds.size.y * 0.3f, bounds.center.z);
                }
                else if (solidSet.Contains(source))
                {
                    var box = child.gameObject.AddComponent<BoxCollider>();
                    box.center = bounds.center;
                    box.size = bounds.size * 0.85f;
                }
            }
        }

        public static void ClearDetails(Terrain terrain)
        {
            terrain.terrainData.detailPrototypes = new DetailPrototype[0];
            EditorUtility.SetDirty(terrain.terrainData);
        }

        public static void SetupSun(Vector3 euler, Color color, float intensity)
        {
            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            {
                if (light.type != LightType.Directional)
                    continue;

                light.transform.rotation = Quaternion.Euler(euler);
                light.color = color;
                light.intensity = intensity;
                light.shadowStrength = 0.75f;
            }
        }

        public static void SetupAtmosphere(Material sky, Color skyAmbient, Color equator, Color ground, Color fog, float fogDensity)
        {
            if (sky != null)
                RenderSettings.skybox = sky;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyAmbient;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = fogDensity;
            DynamicGI.UpdateEnvironment();
        }

        public static Material ProceduralSky(string path, Color tint, Color groundColor, float exposure, float atmosphere)
        {
            var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, path);
            }

            sky.SetFloat("_SunSize", 0.03f);
            sky.SetFloat("_AtmosphereThickness", atmosphere);
            sky.SetColor("_SkyTint", tint);
            sky.SetColor("_GroundColor", groundColor);
            sky.SetFloat("_Exposure", exposure);
            EditorUtility.SetDirty(sky);
            return sky;
        }

        public static void SetupVolume(string profilePath, float saturation, float contrast, float exposure, Color filter, float bloom)
        {
            Volume volume = null;
            foreach (Volume candidate in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include))
            {
                if (candidate.isGlobal && candidate.name == "Global Volume")
                    volume = candidate;
            }
            if (volume == null || volume.sharedProfile == null)
                return;

            string source = AssetDatabase.GetAssetPath(volume.sharedProfile);
            if (source != profilePath && !File.Exists(profilePath))
                AssetDatabase.CopyAsset(source, profilePath);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            volume.sharedProfile = profile;

            if (!profile.TryGet(out ColorAdjustments color))
            {
                color = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(color, profile);
            }
            color.saturation.Override(saturation);
            color.contrast.Override(contrast);
            color.postExposure.Override(exposure);
            color.colorFilter.Override(filter);

            if (profile.TryGet(out Bloom bloomEffect))
            {
                bloomEffect.threshold.Override(0.95f);
                bloomEffect.intensity.Override(bloom);
            }

            EditorUtility.SetDirty(profile);
        }

        public static void SetupMotes(Color a, Color b, float gravity, float rate, float minSize, float maxSize)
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
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 14f, 50f);

            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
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

        public static void SetMovement(MovementSettings settings)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null || settings == null)
                return;

            var so = new SerializedObject(player);
            so.FindProperty("settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetKillHeight(float height)
        {
            var run = Object.FindAnyObjectByType<CollapseRun>();
            if (run == null)
                return;

            var so = new SerializedObject(run);
            so.FindProperty("killHeight").floatValue = height;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void PlacePlayer(Terrain terrain, List<Vector3> path)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;

            player.transform.position = OnTerrain(terrain, PointOnPath(path, 3f)) + Vector3.up * 0.9f;
            Vector3 ahead = PointOnPath(path, 10f) - PointOnPath(path, 3f);
            ahead.y = 0f;
            if (ahead.sqrMagnitude > 0.001f)
                player.transform.rotation = Quaternion.LookRotation(ahead);
        }

        public static GameObject PlaceOnPath(Terrain terrain, List<Vector3> path, GameObject prefab, Transform root,
                                             float along, float side, float height, bool removeColliders)
        {
            if (prefab == null)
                return null;

            Vector3 point = OnTerrain(terrain, OffsetFromPath(path, along, side));
            Vector3 forward = PointOnPath(path, along + 1f) - PointOnPath(path, along - 1f);
            forward.y = 0f;

            GameObject instance = Spawn(prefab, root);
            Bounds bounds = PrefabBounds(prefab);
            float scale = height / Mathf.Max(0.01f, bounds.size.y);
            instance.transform.localScale = Vector3.one * scale;
            instance.transform.SetPositionAndRotation(point - Vector3.up * (bounds.min.y * scale),
                Quaternion.LookRotation(forward.sqrMagnitude > 0.001f ? forward : Vector3.forward));
            if (removeColliders)
                RemoveColliders(instance);
            return instance;
        }

        public static List<Vector3> ReadPath(Transform waypoints)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < waypoints.childCount; i++)
                points.Add(waypoints.GetChild(i).position);
            return points;
        }

        public static float PathLength(List<Vector3> path)
        {
            float total = 0f;
            for (int i = 1; i < path.Count; i++)
                total += Vector3.Distance(path[i - 1], path[i]);
            return total;
        }

        public static float MinPathHeight(List<Vector3> path)
        {
            float min = float.PositiveInfinity;
            foreach (Vector3 point in path)
                min = Mathf.Min(min, point.y);
            return min;
        }

        public static Vector3 PointOnPath(List<Vector3> path, float along)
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

        public static Vector3 OffsetFromPath(List<Vector3> path, float along, float side)
        {
            Vector3 point = PointOnPath(path, along);
            Vector3 forward = PointOnPath(path, along + 1f) - PointOnPath(path, along - 1f);
            forward.y = 0f;
            Vector3 right = Vector3.Cross(Vector3.up, forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward);
            return point + right * side;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 segment = b - a;
            float lengthSqr = segment.sqrMagnitude;
            float t = lengthSqr < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - a, segment) / lengthSqr);
            return Vector2.Distance(point, a + segment * t);
        }

        public static Vector3 OnTerrain(Terrain terrain, Vector3 point)
        {
            point.y = terrain.transform.position.y + terrain.SampleHeight(point);
            return point;
        }

        public static GameObject Prefab(string name, string pack)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name.Replace('-', ' ')} t:Prefab"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains(pack) && Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            Debug.LogWarning($"Level builder: prefab '{name}' not found in '{pack}'.");
            return null;
        }

        public static Material FindMaterial(string name, string pack)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Material"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains(pack) && Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            Debug.LogWarning($"Level builder: material '{name}' not found in '{pack}'.");
            return null;
        }

        private static readonly Dictionary<GameObject, Bounds> BoundsCache = new Dictionary<GameObject, Bounds>();

        public static Vector3 PrefabSize(GameObject prefab) => Vector3.Max(PrefabBounds(prefab).size, Vector3.one * 0.01f);

        public static Bounds PrefabBounds(GameObject prefab)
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

        public static GameObject Spawn(GameObject prefab, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            return instance != null ? instance : Object.Instantiate(prefab, parent);
        }

        public static void RemoveColliders(GameObject instance)
        {
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
        }

        public static Transform ResetRoot(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
                Object.DestroyImmediate(existing);
            return new GameObject(name).transform;
        }

        public static void InvokePrivate(Object target, string method)
        {
            target.GetType()
                  .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                  ?.Invoke(target, null);
        }

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
