using System.IO;
using Rush.Movement;
using Rush.Presentation;
using Rush.Race;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Rush.EditorTools
{
    public static class HudSetup
    {
        private static readonly string[] Levels =
        {
            "Assets/_Project/Scenes/Level1_Meadow.unity",
            "Assets/_Project/Scenes/Level2_Volcano.unity",
            "Assets/_Project/Scenes/Level3_Alien.unity",
        };

        private static readonly string[] LevelNames = { "MEADOW", "VOLCANO", "ALIEN" };

        private static readonly Color Navy = Hex("141A3C");
        private static readonly Color NavyLight = Hex("1F2A5C");
        private static readonly Color Orange = Hex("FF6A2B");
        private static readonly Color Sky = Hex("7FB2FF");
        private static readonly Color White = Color.white;

        [MenuItem("Rush/Levels/Build HUD In All Levels")]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            int done = 0;
            for (int i = 0; i < Levels.Length; i++)
            {
                if (!File.Exists(Levels[i]))
                    continue;

                var scene = EditorSceneManager.OpenScene(Levels[i], OpenSceneMode.Single);
                if (BuildInOpenScene(LevelNames[i]))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    done++;
                }
            }

            Debug.Log($"HUD setup: built the HUD in {done} level(s).");
        }

        [MenuItem("Rush/Levels/Build HUD In Current Scene")]
        public static void BuildCurrent()
        {
            var scene = EditorSceneManager.GetActiveScene();
            int index = System.Array.IndexOf(Levels, scene.path);
            if (BuildInOpenScene(index >= 0 ? LevelNames[index] : "LEVEL"))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static bool BuildInOpenScene(string levelName)
        {
            var player = Object.FindAnyObjectByType<PlayerController>();
            var run = Object.FindAnyObjectByType<CollapseRun>();
            var flow = Object.FindAnyObjectByType<LevelFlow>();
            var danger = Object.FindAnyObjectByType<DangerHud>();
            if (player == null || run == null || danger == null)
            {
                Debug.LogWarning("HUD setup: this scene needs a PlayerController, CollapseRun and the Canvas with DangerHud.");
                return false;
            }

            Transform canvas = danger.transform;
            foreach (string old in new[] { "RaceHud", "ResultScreen", "PauseMenu" })
            {
                Transform existing = canvas.Find(old);
                if (existing != null)
                    Object.DestroyImmediate(existing.gameObject);
            }

            BuildRaceHud(canvas, player, run, levelName);
            BuildResultScreen(canvas, player, run, flow, levelName);
            BuildPauseMenu(canvas, run);

            foreach (DebugHud debug in Object.FindObjectsByType<DebugHud>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(debug);
                so.FindProperty("visible").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (CursorLock cursorLock in Object.FindObjectsByType<CursorLock>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cursorLock.enabled = false;

            return true;
        }

        private static void BuildRaceHud(Transform canvas, PlayerController player, CollapseRun run, string levelName)
        {
            RectTransform root = Stretch(canvas, "RaceHud");
            RectTransform content = Stretch(root, "Content");

            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 topRight = new Vector2(1f, 1f);
            Vector2 bottom = new Vector2(0.5f, 0f);
            Vector2 bottomLeft = new Vector2(0f, 0f);
            Vector2 bottomRight = new Vector2(1f, 0f);
            Vector2 center = new Vector2(0.5f, 0.5f);

            TMP_Text time = Text(content, "Time", topLeft, topLeft, new Vector2(60, -30), new Vector2(700, 120), "0:00.00", 96, White, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            TMP_Text best = Text(content, "Best", topLeft, topLeft, new Vector2(64, -150), new Vector2(700, 40), "BEST -:--.--", 28, Sky, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            TMP_Text level = Text(content, "Level", topRight, topRight, new Vector2(-60, -36), new Vector2(600, 56), levelName, 40, White, TextAlignmentOptions.TopRight, FontStyles.Bold | FontStyles.Italic);
            Image progress = Bar(content, "Progress", topRight, topRight, new Vector2(-60, -100), new Vector2(360, 10), Orange);

            TMP_Text speed = Text(content, "Speed", bottom, bottom, new Vector2(0, 76), new Vector2(500, 100), "0<size=50%> m/s</size>", 80, White, TextAlignmentOptions.Bottom, FontStyles.Bold | FontStyles.Italic);
            Image speedBar = Bar(content, "SpeedBar", bottom, bottom, new Vector2(0, 56), new Vector2(520, 10), Orange);

            TMP_Text dashLabel = Text(content, "DashLabel", bottomLeft, bottomLeft, new Vector2(60, 84), new Vector2(400, 40), "DASH", 28, Sky, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            Image dashBar = Bar(content, "DashBar", bottomLeft, bottomLeft, new Vector2(60, 60), new Vector2(260, 16), Sky);

            Text(content, "Keys", bottomRight, bottomRight, new Vector2(-60, 56), new Vector2(700, 40),
                "<color=#FF6A2B>R</color> restart     <color=#FF6A2B>Esc</color> pause", 24, Sky, TextAlignmentOptions.BottomRight, FontStyles.Bold);

            TMP_Text popup = Text(content, "Popup", center, center, new Vector2(0, 200), new Vector2(1200, 220), "", 96, White, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
            popup.alpha = 0f;

            var hud = root.gameObject.AddComponent<RaceHud>();
            var so = new SerializedObject(hud);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("run").objectReferenceValue = run;
            so.FindProperty("levelName").stringValue = levelName;
            so.FindProperty("content").objectReferenceValue = content.gameObject;
            so.FindProperty("timeText").objectReferenceValue = time;
            so.FindProperty("bestText").objectReferenceValue = best;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("progressFill").objectReferenceValue = progress.rectTransform;
            so.FindProperty("speedText").objectReferenceValue = speed;
            so.FindProperty("speedFill").objectReferenceValue = speedBar.rectTransform;
            so.FindProperty("dashLabel").objectReferenceValue = dashLabel;
            so.FindProperty("dashFill").objectReferenceValue = dashBar.rectTransform;
            so.FindProperty("dashImage").objectReferenceValue = dashBar;
            so.FindProperty("popupText").objectReferenceValue = popup;

            SerializedProperty hide = so.FindProperty("hideWhenOver");
            hide.arraySize = 0;
            foreach (string name in new[] { "GapBarBack", "GapText" })
            {
                Transform target = canvas.Find(name);
                if (target == null)
                    continue;
                hide.arraySize++;
                hide.GetArrayElementAtIndex(hide.arraySize - 1).objectReferenceValue = target.gameObject;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildResultScreen(Transform canvas, PlayerController player, CollapseRun run, LevelFlow flow, string levelName)
        {
            RectTransform root = Stretch(canvas, "ResultScreen");
            RectTransform panel = Stretch(root, "Panel");

            RectTransform side = Rect(panel, "Side", new Vector2(0f, 0f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(980, 0));
            side.anchorMax = new Vector2(0f, 1f);
            side.sizeDelta = new Vector2(980, 0);
            Image sideImage = side.gameObject.AddComponent<Image>();
            sideImage.color = new Color(Navy.r, Navy.g, Navy.b, 0.94f);
            sideImage.raycastTarget = false;

            RectTransform edge = Rect(panel, "Edge", new Vector2(0f, 0f), new Vector2(0f, 0.5f), new Vector2(980, 0), new Vector2(8, 0));
            edge.anchorMax = new Vector2(0f, 1f);
            edge.sizeDelta = new Vector2(8, 0);
            Image edgeImage = edge.gameObject.AddComponent<Image>();
            edgeImage.color = Orange;
            edgeImage.raycastTarget = false;

            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 bottomLeft = new Vector2(0f, 0f);

            TMP_Text header = Text(side, "Header", topLeft, topLeft, new Vector2(90, -150), new Vector2(820, 44), "LEVEL  ·  ESCAPED", 28, Sky, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            header.characterSpacing = 12;

            TMP_Text big = Text(side, "Big", topLeft, topLeft, new Vector2(84, -200), new Vector2(820, 170), "0:00.00", 150, White, TextAlignmentOptions.TopLeft, FontStyles.Bold | FontStyles.Italic);
            big.enableAutoSizing = true;
            big.fontSizeMin = 40;
            big.fontSizeMax = 150;

            TMP_Text record = Text(side, "Record", topLeft, topLeft, new Vector2(90, -380), new Vector2(820, 56), "", 38, White, TextAlignmentOptions.TopLeft, FontStyles.Bold | FontStyles.Italic);

            RectTransform rule = Rect(side, "Rule", topLeft, topLeft, new Vector2(90, -466), new Vector2(800, 3));
            Image ruleImage = rule.gameObject.AddComponent<Image>();
            ruleImage.color = NavyLight;
            ruleImage.raycastTarget = false;

            TMP_Text stats = Text(side, "Stats", topLeft, topLeft, new Vector2(90, -496), new Vector2(800, 260), "", 32, White, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            stats.lineSpacing = 20;

            TMP_Text hint = Text(side, "Hint", bottomLeft, bottomLeft, new Vector2(90, 110), new Vector2(860, 50), "", 30, White, TextAlignmentOptions.BottomLeft, FontStyles.Bold);

            var screen = root.gameObject.AddComponent<ResultScreen>();
            var so = new SerializedObject(screen);
            so.FindProperty("player").objectReferenceValue = player;
            so.FindProperty("run").objectReferenceValue = run;
            so.FindProperty("flow").objectReferenceValue = flow;
            so.FindProperty("levelName").stringValue = levelName;
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.FindProperty("headerText").objectReferenceValue = header;
            so.FindProperty("bigText").objectReferenceValue = big;
            so.FindProperty("recordText").objectReferenceValue = record;
            so.FindProperty("statsText").objectReferenceValue = stats;
            so.FindProperty("hintText").objectReferenceValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
        }

        private static void BuildPauseMenu(Transform canvas, CollapseRun run)
        {
            RectTransform root = Stretch(canvas, "PauseMenu");
            RectTransform panel = Stretch(root, "Panel");
            Image dim = panel.gameObject.AddComponent<Image>();
            dim.color = new Color(Navy.r, Navy.g, Navy.b, 0.8f);
            dim.raycastTarget = false;

            Vector2 center = new Vector2(0.5f, 0.5f);
            Text(panel, "Title", center, center, new Vector2(0, 60), new Vector2(1000, 160), "PAUSED", 130, Orange, TextAlignmentOptions.Center, FontStyles.Bold | FontStyles.Italic);
            Text(panel, "Hint", center, center, new Vector2(0, -60), new Vector2(1400, 60),
                "<color=#FF6A2B>Esc</color> resume     <color=#FF6A2B>R</color> restart     <color=#FF6A2B>Q</color> title",
                32, White, TextAlignmentOptions.Center, FontStyles.Bold);

            var menu = root.gameObject.AddComponent<PauseMenu>();
            var so = new SerializedObject(menu);
            so.FindProperty("run").objectReferenceValue = run;
            so.FindProperty("panel").objectReferenceValue = panel.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false);
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Stretch(Transform parent, string name)
        {
            RectTransform rect = Rect(parent, name, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            string text, float fontSize, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            RectTransform rect = Rect(parent, name, anchor, pivot, position, size);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null)
                label.font = TMP_Settings.defaultFontAsset;
            label.text = text;
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.fontStyle = style;
            label.raycastTarget = false;
            return label;
        }

        private static Image Bar(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, Color fillColor)
        {
            RectTransform back = Rect(parent, name, anchor, pivot, position, size);
            Image backImage = back.gameObject.AddComponent<Image>();
            backImage.color = NavyLight;
            backImage.raycastTarget = false;

            RectTransform fill = Stretch(back, "Fill");
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImage = fill.gameObject.AddComponent<Image>();
            fillImage.color = fillColor;
            fillImage.raycastTarget = false;
            return fillImage;
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }
    }
}
