using System.IO;
using Rush.Presentation;
using Rush.Race;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rush.EditorTools
{
    public static class GooSetup
    {
        private const string Folder = "Assets/_Project/VFX/Goo";
        private const string MaterialPath = Folder + "/M_Goo.mat";
        private const string MatcapPath = Folder + "/Matcap_Goo.png";

        private static readonly string[] Levels =
        {
            "Assets/_Project/Scenes/Level1_Meadow.unity",
            "Assets/_Project/Scenes/Level2_Volcano.unity",
            "Assets/_Project/Scenes/Level3_Alien.unity",
        };

        [MenuItem("Rush/Levels/Add Goo To All Levels")]
        public static void AddToAllLevels()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Material material = GetOrCreateMaterial();
            int done = 0;
            foreach (string level in Levels)
            {
                if (!File.Exists(level))
                    continue;

                var scene = EditorSceneManager.OpenScene(level, OpenSceneMode.Single);
                if (AddToOpenScene(material))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    done++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Goo setup: added the goo wave to {done} level(s).");
        }

        [MenuItem("Rush/Levels/Add Goo To Current Scene")]
        public static void AddToCurrentScene()
        {
            if (AddToOpenScene(GetOrCreateMaterial()))
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool AddToOpenScene(Material material)
        {
            var run = Object.FindAnyObjectByType<CollapseRun>();
            var builder = Object.FindAnyObjectByType<TrackBuilder>();
            Transform waypoints = builder != null ? builder.transform.Find("Waypoints") : null;
            if (run == null || waypoints == null)
            {
                Debug.LogWarning("Goo setup: this scene has no CollapseRun or Track/Waypoints.");
                return false;
            }

            GameObject existing = GameObject.Find("GooWave");
            if (existing != null)
                Object.DestroyImmediate(existing);

            var go = new GameObject("GooWave");
            var wave = go.AddComponent<GooWave>();
            var so = new SerializedObject(wave);
            so.FindProperty("run").objectReferenceValue = run;
            so.FindProperty("pathRoot").objectReferenceValue = waypoints;
            so.FindProperty("gooMaterial").objectReferenceValue = material;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static Material GetOrCreateMaterial()
        {
            if (AssetImporter.GetAtPath(MatcapPath) is TextureImporter importer &&
                importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Rush/Goo"));
                material.SetTexture("_MatcapTex", AssetDatabase.LoadAssetAtPath<Texture2D>(MatcapPath));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            return material;
        }
    }
}
