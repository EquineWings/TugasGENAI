using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private static bool ConfigureHotfix(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(root => root.GetComponent<SideHudLayout>() != null))
                return false;

            var hud = (RectTransform)roots.Single(root => root.name == "HUD").transform;
            var display = hud.GetComponent<PrototypeHud>();
            var game = roots.Single(root => root.name == "Game Manager").GetComponent<GameManager>();
            var camera = roots.Single(root => root.name == "Main Camera").GetComponent<Camera>();
            var detector = roots.Single(root => root.name == "Sangkara (Placeholder)").GetComponent<GrazeDetector>();
            var graze = new SerializedObject(detector);
            graze.FindProperty("grazeRadius").floatValue = 19.5f / GameManager.PixelsPerUnit;
            graze.ApplyModifiedPropertiesWithoutUndo();

            var canvas = new GameObject("Landscape HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(SideHudLayout));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;
            var rootRect = (RectTransform)canvas.transform;
            RectTransform left = MakeSidePanel(rootRect, "Run Stats", new Vector2(256, 330));
            RectTransform right = MakeSidePanel(rootRect, "Skills and Upgrades", new Vector2(280, 550));
            Assign(canvas.GetComponent<SideHudLayout>(), ("playfieldCamera", camera),
                ("leftPanel", left), ("rightPanel", right));

            SideHeading(left, "RUN STATS", 127);
            MoveText(hud, left, "Lives", 72, 24);
            Text score = HudText(left, "Score", "Score  0", new Vector2(0, 26), new Vector2(220, 38), 24);
            MoveText(hud, left, "Graze", -20, 24);
            MoveText(hud, left, "Boss Health", -109, 16);

            SideHeading(right, "SKILLS", 238);
            MoveText(hud, right, "SP Label", 191, 22);
            var track = MoveRect(hud, right, "SP Track", 161, new Vector2(224, 8));
            var fill = (RectTransform)track.Find("SP Fill");
            fill.sizeDelta = track.sizeDelta;

            string[] skillNames = { "Chrono Veil", "Feather Nova", "Guardian’s Grace" };
            for (int i = 0; i < skillNames.Length; i++)
            {
                RectTransform card = MoveRect(hud, right, skillNames[i], 103 - i * 69, new Vector2(224, 60));
                var accent = (RectTransform)card.Find("Accent");
                accent.sizeDelta = new Vector2(224, 2);
                accent.anchoredPosition = new Vector2(0, 29);
                var label = card.Find("Skill Status").GetComponent<Text>();
                label.rectTransform.sizeDelta = card.sizeDelta;
                label.fontSize = 16;
            }

            SideHeading(right, "UPGRADE LEVELS", -124);
            Text levels = HudText(right, "Upgrade Levels", "Damage  0/3\nSkill Efficiency  0/3\nGraze Range  0/3",
                new Vector2(0, -201), new Vector2(240, 92), 17);
            Assign(display, ("game", game), ("scoreLabel", score), ("levelsLabel", levels));

            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            Debug.Log("DanmakuPrototype v0.2.1 landscape HUD and graze radius configured.");
            return true;
        }

        private static RectTransform MakeSidePanel(RectTransform root, string name, Vector2 size)
        {
            var panel = Panel(root, name, Vector2.zero, size, new Color32(28, 23, 47, 255)).rectTransform;
            Panel(panel, "Top Trim", new Vector2(0, size.y / 2f - 2f), new Vector2(size.x, 4),
                new Color32(231, 181, 110, 255));
            return panel;
        }

        private static void SideHeading(RectTransform parent, string title, float y)
        {
            Text label = HudText(parent, title, title, new Vector2(0, y), new Vector2(232, 30), 16);
            label.color = new Color32(255, 219, 154, 255);
        }

        private static void MoveText(RectTransform source, RectTransform panel, string name, float y, int fontSize)
        {
            Text text = MoveRect(source, panel, name, y, new Vector2(224, 64)).GetComponent<Text>();
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = fontSize;
        }

        private static RectTransform MoveRect(RectTransform source, RectTransform parent, string name, float y, Vector2 size)
        {
            var rect = (RectTransform)source.Find(name);
            rect.SetParent(parent, false);
            rect.anchoredPosition = new Vector2(0, y);
            rect.sizeDelta = size;
            return rect;
        }
    }
}
