using System.Linq;
using CrownOfFeathers.Danmaku;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private static bool ConfigureV02(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            GameObject hud = roots.Single(root => root.name == "HUD");
            if (hud.GetComponent<PrototypeHud>() != null)
                return false;

            GameManager game = roots.Single(root => root.name == "Game Manager").GetComponent<GameManager>();
            GameObject player = roots.Single(root => root.name == "Sangkara (Placeholder)");
            GameObject boss = roots.Single(root => root.name == "Boss Emitter (Placeholder)");
            BulletPool shots = roots.Single(root => root.name == "Player Bullet Pool").GetComponent<BulletPool>();
            BulletPool hostile = roots.Single(root => root.name == "Enemy Bullet Pool").GetComponent<BulletPool>();

            RunUpgrades upgrades = game.gameObject.AddComponent<RunUpgrades>();
            SkillPoints points = player.AddComponent<SkillPoints>();
            PlayerSkills skills = player.AddComponent<PlayerSkills>();
            BossTarget target = boss.AddComponent<BossTarget>();
            Assign(game, ("upgrades", upgrades), ("skills", skills));
            Assign(points, ("game", game));
            Assign(upgrades, ("game", game));
            Assign(skills, ("game", game), ("points", points), ("upgrades", upgrades),
                ("hostilePool", hostile), ("bossTarget", target));
            Assign(shots, ("game", game), ("shotTarget", target));
            Assign(hostile, ("game", game), ("skills", skills));
            Assign(player.GetComponent<PlayerShooter>(), ("upgrades", upgrades));
            Assign(player.GetComponent<GrazeDetector>(), ("upgrades", upgrades));


            player.transform.Find("Guardian Sprite").name = "PlayerVisual";
            SpriteRenderer oldVisual = boss.GetComponent<SpriteRenderer>();
            SpriteRenderer visual = Draw("BossVisual", oldVisual.sprite, oldVisual.color,
                oldVisual.sortingOrder, oldVisual.sharedMaterial);
            visual.transform.SetParent(boss.transform, false);
            Object.DestroyImmediate(oldVisual);

            BuildSkillHud(hud, points, skills, upgrades, target);
            Debug.Log("DanmakuPrototype v0.2 scene configured.");
            return true;
        }

        private static void BuildSkillHud(GameObject hud, SkillPoints points, PlayerSkills skills,
            RunUpgrades upgrades, BossTarget boss)
        {
            RectTransform root = (RectTransform)hud.transform;
            PrototypeHud display = hud.AddComponent<PrototypeHud>();
            Text gameOver = root.Find("Game Over").GetComponent<Text>();
            gameOver.text = "GAME OVER\nR  Restart";
            gameOver.rectTransform.sizeDelta = new Vector2(240f, 78f);

            Text bossLabel = HudText(root, "Boss Health", "BOSS  300 / 300", new Vector2(0, 273), new Vector2(160, 22), 12);
            bossLabel.color = new Color32(240, 187, 229, 255);
            Text sp = HudText(root, "SP Label", "SP  0 / 100", new Vector2(0, 296), new Vector2(98, 22), 13);
            Image track = Panel(root, "SP Track", new Vector2(0, 284), new Vector2(94, 4), new Color32(86, 62, 111, 255));
            Image fill = Panel(track.rectTransform, "SP Fill", Vector2.zero, track.rectTransform.sizeDelta,
                new Color32(247, 200, 126, 255));
            fill.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Square.png");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;

            Color32[] accents =
            {
                new Color32(142, 228, 255, 255),
                new Color32(255, 186, 122, 255),
                new Color32(220, 175, 255, 255)
            };
            string[] skillNames = { "Chrono Veil", "Feather Nova", "Guardian’s Grace" };
            int[] costs = { 35, 50, 45 };
            Text[] labels = new Text[skillNames.Length];
            CanvasGroup[] cards = new CanvasGroup[skillNames.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                Image card = Panel(root, skillNames[i], new Vector2((i - 1) * 112, -290), new Vector2(108, 39),
                    new Color32(34, 24, 56, 224));
                cards[i] = card.gameObject.AddComponent<CanvasGroup>();
                Panel(card.rectTransform, "Accent", new Vector2(0, 18), new Vector2(108, 2), accents[i]);
                labels[i] = HudText(card.rectTransform, "Skill Status",
                    $"{skillNames[i]}\n{PlayerSkills.BindingLabel((PlayerSkills.Skill)i)}  ·  {costs[i]} SP\nNeed {costs[i]} more SP", Vector2.zero, new Vector2(108, 38), 11);
                labels[i].color = accents[i];
            }

            Image panel = Panel(root, "Upgrade Selection", Vector2.zero, new Vector2(302, 260), new Color32(26, 20, 46, 250));
            Panel(panel.rectTransform, "Gold Trim", new Vector2(0, 128), new Vector2(302, 3), new Color32(241, 193, 118, 255));
            Text title = HudText(panel.rectTransform, "Heading", "Choose an upgrade", new Vector2(0, 100), new Vector2(280, 32), 22);
            title.color = new Color32(255, 219, 154, 255);
            Text[] choices = new Text[3];
            for (int i = 0; i < choices.Length; i++)
            {
                Image row = Panel(panel.rectTransform, "Upgrade Option " + (i + 1),
                    new Vector2(0, 48 - i * 53), new Vector2(270, 45), new Color32(53, 40, 77, 255));
                choices[i] = HudText(row.rectTransform, "Choice", string.Empty, Vector2.zero, new Vector2(256, 42), 13);
                choices[i].color = accents[i];
            }

            HudText(panel.rectTransform, "Selection Controls", "Press 1, 2, or 3 to select",
                new Vector2(0, -104), new Vector2(270, 24), 12);
            panel.gameObject.SetActive(false);

            Assign(display, ("points", points), ("skills", skills), ("upgrades", upgrades), ("boss", boss),
                ("spLabel", sp), ("spFill", fill), ("bossLabel", bossLabel), ("upgradePanel", panel.gameObject));
            SerializedObject serialized = new SerializedObject(display);
            SetArray(serialized.FindProperty("skillLabels"), labels);
            SetArray(serialized.FindProperty("skillCards"), cards);
            SetArray(serialized.FindProperty("upgradeLabels"), choices);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static Text HudText(RectTransform parent, string name, string label, Vector2 position, Vector2 size, int fontSize)
        {
            Text text = AddText(parent, name, label, position, TextAnchor.MiddleCenter, fontSize);
            text.rectTransform.sizeDelta = size;
            return text;
        }

        private static Image Panel(RectTransform parent, string name, Vector2 position, Vector2 size, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = size;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }
    }
}
