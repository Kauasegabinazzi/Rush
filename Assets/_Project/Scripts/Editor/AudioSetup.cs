using System.IO;
using System.Linq;
using Rush.Movement;
using Rush.Presentation;
using Rush.Race;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Rush.EditorTools
{
    public static class AudioSetup
    {
        private const string SfxFolder = "Assets/_Project/Audio/SFX";

        private static readonly string[] Levels =
        {
            "Assets/_Project/Scenes/Level1_Meadow.unity",
            "Assets/_Project/Scenes/Level2_Volcano.unity",
            "Assets/_Project/Scenes/Level3_Alien.unity",
        };

        [MenuItem("Rush/Levels/Add Audio To All Levels")]
        public static void AddToAllLevels()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            int done = 0;
            foreach (string level in Levels)
            {
                if (!File.Exists(level))
                    continue;

                var scene = EditorSceneManager.OpenScene(level, OpenSceneMode.Single);
                if (AddToOpenScene())
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    done++;
                }
            }

            Debug.Log($"Audio setup: added audio to {done} level(s).");
        }

        [MenuItem("Rush/Levels/Add Audio To Current Scene")]
        public static void AddToCurrentScene()
        {
            if (AddToOpenScene())
            {
                var scene = EditorSceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool AddToOpenScene()
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            var run = Object.FindAnyObjectByType<CollapseRun>();
            if (player == null || run == null)
            {
                Debug.LogWarning("Audio setup: this scene has no PlayerController or CollapseRun.");
                return false;
            }

            BuildPlayerAudio(player);
            BuildRunAudio(run);
            return true;
        }

        private static void BuildPlayerAudio(PlayerController player)
        {
            Transform existing = player.transform.Find("PlayerAudio");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject);

            var root = new GameObject("PlayerAudio");
            root.transform.SetParent(player.transform, false);

            AudioSource sfx = CreateSource(root.transform, "SFX", null, false, 1f);
            AudioSource wind = CreateSource(root.transform, "Wind", Clip("Loops/thrusterFire_000"), true, 0f);

            var so = new SerializedObject(root.AddComponent<PlayerAudio>());
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("sfx").objectReferenceValue = sfx;
            so.FindProperty("wind").objectReferenceValue = wind;
            SetArray(so, "footsteps", Clips("Footsteps", "footstep_grass"));
            SetArray(so, "jumpClips", Clips("Jump", "impactSoft_medium"));
            SetArray(so, "dashClips", Clips("Dash", "forceField"));
            SetArray(so, "landClips", Clips("Land", "impactSoft_heavy"));
            so.FindProperty("perfectClip").objectReferenceValue = Clip("Events/glass_004");
            so.FindProperty("hardClip").objectReferenceValue = Clip("Land/impactPunch_heavy_000");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildRunAudio(CollapseRun run)
        {
            GameObject existing = GameObject.Find("RunAudio");
            if (existing != null)
                Object.DestroyImmediate(existing);

            var root = new GameObject("RunAudio");

            AudioSource stingers = CreateSource(root.transform, "Stingers", null, false, 1f);
            AudioSource goo = CreateSource(root.transform, "GooLoop", Clip("Loops/slime_001"), true, 0f);
            AudioSource music = CreateSource(root.transform, "Music", null, true, 0.5f);

            var so = new SerializedObject(root.AddComponent<RunAudio>());
            so.FindProperty("run").objectReferenceValue = run;
            so.FindProperty("stingers").objectReferenceValue = stingers;
            so.FindProperty("gooLoop").objectReferenceValue = goo;
            so.FindProperty("music").objectReferenceValue = music;
            so.FindProperty("caughtClip").objectReferenceValue = Clip("Events/lowFrequency_explosion_000");
            so.FindProperty("fellClip").objectReferenceValue = Clip("Events/lowFrequency_explosion_001");
            so.FindProperty("finishClip").objectReferenceValue = Clip("Events/confirmation_004");
            so.FindProperty("recordClip").objectReferenceValue = Clip("Events/confirmation_002");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioSource CreateSource(Transform parent, string name, AudioClip clip, bool loop, float volume)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);

            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = loop;
            source.playOnAwake = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            return source;
        }

        private static AudioClip Clip(string pathWithoutExtension)
        {
            string path = $"{SfxFolder}/{pathWithoutExtension}.ogg";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
                Debug.LogWarning($"Audio setup: missing clip {path}");
            return clip;
        }

        private static AudioClip[] Clips(string folder, string prefix)
        {
            return Directory.GetFiles($"{SfxFolder}/{folder}", $"{prefix}*.ogg")
                .Select(path => path.Replace('\\', '/'))
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(clip => clip != null)
                .ToArray();
        }

        private static void SetArray(SerializedObject so, string property, AudioClip[] clips)
        {
            SerializedProperty array = so.FindProperty(property);
            array.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }
    }
}
