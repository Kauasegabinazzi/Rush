using UnityEditor;
using UnityEngine;

namespace Rush.EditorTools
{
    public class MeadowLevelSettings : ScriptableObject
    {
        [Header("Mounds on the path")]
        [Min(0)] public int moundCount = 24;
        [Min(1f)] public float moundRadiusMin = 18f;
        [Min(1f)] public float moundRadiusMax = 30f;
        [Min(0f)] public float moundHeightMin = 4f;
        [Min(0f)] public float moundHeightMax = 9f;
        [Min(0f)] public float moundSideOffset = 15f;
        [Min(0)] public int fieldMoundCount = 30;
        [Min(0f)] public float fieldMoundSpread = 60f;
        [Range(0.1f, 0.6f)] public float moundMaxSteepness = 0.35f;
        public int moundSeed = 77;

        [Header("Terrain around the path")]
        [Min(20f)] public float worldMargin = 70f;
        [Min(0f)] public float edgeFalloff = 35f;
        [Min(1f)] public float laneHalfWidth = 28f;
        [Min(0.1f)] public float laneBlend = 60f;
        [Min(0f)] public float rollingHeight = 1.5f;
        [Min(0.0001f)] public float rollingScale = 0.03f;
        [Min(0f)] public float hillHeight = 25f;
        [Min(0.0001f)] public float hillScale = 0.009f;
        public int terrainSeed = 21;

        public const string AssetPath = "Assets/_Project/Data/Meadow/MeadowLevelSettings.asset";

        public static MeadowLevelSettings LoadOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MeadowLevelSettings>(AssetPath);
            if (settings != null)
                return settings;

            settings = CreateInstance<MeadowLevelSettings>();
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        [MenuItem("Rush/Levels/Meadow Settings")]
        private static void SelectSettings()
        {
            Selection.activeObject = LoadOrCreate();
            EditorGUIUtility.PingObject(Selection.activeObject);
        }
    }

    [CustomEditor(typeof(MeadowLevelSettings))]
    public class MeadowLevelSettingsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            if (GUILayout.Button("Rebuild Level 1 - Meadow", GUILayout.Height(32)))
            {
                AssetDatabase.SaveAssets();
                EditorApplication.delayCall += MeadowLevelBuilder.Build;
            }
        }
    }
}
