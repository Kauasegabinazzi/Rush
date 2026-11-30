using UnityEditor;
using UnityEngine;

namespace Rush.EditorTools
{
    public enum LevelKind
    {
        Volcano,
        Alien
    }

    public class LevelSettings : ScriptableObject
    {
        public LevelKind kind;

        [Header("Mounds on the path")]
        [Min(0)] public int moundCount = 16;
        [Min(1f)] public float moundRadiusMin = 14f;
        [Min(1f)] public float moundRadiusMax = 24f;
        [Min(0f)] public float moundHeightMin = 3f;
        [Min(0f)] public float moundHeightMax = 7f;
        [Min(0f)] public float moundSideOffset = 12f;
        [Min(0)] public int fieldMoundCount = 20;
        [Min(0f)] public float fieldMoundSpread = 50f;
        [Range(0.1f, 0.6f)] public float moundMaxSteepness = 0.35f;
        public int moundSeed = 7;

        [Header("Terrain around the path")]
        [Min(20f)] public float worldMargin = 75f;
        [Min(0f)] public float edgeFalloff = 30f;
        [Min(1f)] public float laneHalfWidth = 22f;
        [Min(0.1f)] public float laneBlend = 40f;
        [Min(0f)] public float rollingHeight = 2f;
        [Min(0.0001f)] public float rollingScale = 0.03f;
        [Min(0f)] public float hillHeight = 45f;
        [Min(0.0001f)] public float hillScale = 0.01f;
        public int terrainSeed = 5;

        [Header("Gaps across the path (lava rivers / chasms)")]
        [Min(0f)] public float gapWidth = 5f;
        [Min(0f)] public float gapDepth = 4f;

        public static LevelSettings LoadOrCreate(string path, LevelKind kind, System.Action<LevelSettings> defaults)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LevelSettings>(path);
            if (settings != null)
                return settings;

            settings = CreateInstance<LevelSettings>();
            settings.kind = kind;
            defaults?.Invoke(settings);
            AssetDatabase.CreateAsset(settings, path);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }

    [CustomEditor(typeof(LevelSettings))]
    public class LevelSettingsEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();

            var settings = (LevelSettings)target;
            string label = settings.kind == LevelKind.Volcano ? "Rebuild Level 2 - Volcano" : "Rebuild Level 3 - Alien";
            if (GUILayout.Button(label, GUILayout.Height(32)))
            {
                AssetDatabase.SaveAssets();
                if (settings.kind == LevelKind.Volcano)
                    EditorApplication.delayCall += VolcanoLevelBuilder.Build;
                else
                    EditorApplication.delayCall += AlienLevelBuilder.Build;
            }
        }
    }
}
