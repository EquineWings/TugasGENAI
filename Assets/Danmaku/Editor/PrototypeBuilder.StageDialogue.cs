using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private static bool ConfigureStageDialogue(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            if (roots.Any(root => root.GetComponent<StageOneFlow>() != null))
                return false;

            var game = roots.Single(root => root.GetComponent<GameManager>() != null).GetComponent<GameManager>();
            var upgrades = game.GetComponent<RunUpgrades>();
            var waves = roots.Single(root => root.GetComponent<StageOneWaves>() != null).GetComponent<StageOneWaves>();
            var player = roots.Single(root => root.GetComponent<PlayerSkills>() != null);
            var skills = player.GetComponent<PlayerSkills>();
            var hud = roots.Single(root => root.GetComponent<PrototypeHud>() != null).GetComponent<PrototypeHud>();
            var hostile = roots.Single(root => root.name == "Enemy Bullet Pool").GetComponent<BulletPool>();
            var friendly = roots.Single(root => root.name == "Player Bullet Pool").GetComponent<BulletPool>();

            SangkaraBossController mainBoss = CopyMainBoss(scene);
            var target = mainBoss.GetComponent<BossTarget>();
            Assign(mainBoss, ("game", game), ("skills", skills), ("upgrades", upgrades),
                ("playerShots", friendly), ("player", player.transform));
            Assign(mainBoss.GetComponent<BulletEmitter>(), ("pool", hostile));
            Assign(hud, ("boss", target), ("encounter", mainBoss));

            var flowRoot = new GameObject("Stage 1 Flow");
            var dialogue = flowRoot.AddComponent<DialoguePresenter>();
            var flow = flowRoot.AddComponent<StageOneFlow>();
            BuildDialoguePanel((RectTransform)hud.transform, dialogue, game, hostile);
            Image title = Panel((RectTransform)hud.transform, "Stage Title", Vector2.zero,
                new Vector2(320f, 112f), new Color32(23, 18, 43, 248));
            Text titleText = HudText(title.rectTransform, "Title", "STAGE 1\nThe Crowned Pass", Vector2.zero,
                new Vector2(300f, 98f), 24);
            titleText.color = new Color32(255, 219, 154, 255);
            title.gameObject.SetActive(false);
            Assign(flow, ("game", game), ("waves", waves), ("dialogue", dialogue), ("titleCard", title.gameObject),
                ("mainBoss", mainBoss), ("mainTarget", target), ("playerShots", friendly), ("skills", skills));
            return true;
        }

        private static SangkaraBossController CopyMainBoss(Scene stage)
        {
            Scene source = SceneManager.GetSceneByPath(ScenePath);
            bool openedSource = !source.isLoaded;
            if (openedSource)
                source = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            try
            {
                SceneManager.SetActiveScene(stage);
                GameObject original = source.GetRootGameObjects().Single(root => root.GetComponent<SangkaraBossController>() != null);
                GameObject copy = Object.Instantiate(original);
                copy.name = "Sangkara Main Boss";
                if (copy.scene != stage)
                    SceneManager.MoveGameObjectToScene(copy, stage);
                copy.SetActive(false);
                return copy.GetComponent<SangkaraBossController>();
            }
            finally
            {
                if (openedSource)
                    EditorSceneManager.CloseScene(source, true);
            }
        }

        private static void BuildDialoguePanel(RectTransform hud, DialoguePresenter presenter, GameManager game, BulletPool hostile)
        {
            Image panel = Panel(hud, "Dialogue Panel", new Vector2(0f, -224f), new Vector2(336f, 158f),
                new Color32(22, 17, 39, 250));
            RectTransform rect = panel.rectTransform;
            Panel(rect, "Gold Trim", new Vector2(0f, 77f), new Vector2(336f, 3f), new Color32(241, 193, 118, 255));

            Image left = AddPortrait(rect, "Left", -112f, "Guardian");
            Image right = AddPortrait(rect, "Right", 112f, "BossDiamond");
            Text speaker = HudText(rect, "Speaker", string.Empty, new Vector2(0f, 55f), new Vector2(302f, 26f), 17);
            speaker.alignment = TextAnchor.MiddleLeft;
            speaker.color = new Color32(255, 219, 154, 255);
            Text body = HudText(rect, "Dialogue Text", string.Empty, new Vector2(0f, -1f), new Vector2(302f, 78f), 16);
            body.alignment = TextAnchor.UpperLeft;
            Text prompt = HudText(rect, "Advance", "Z / Enter", new Vector2(0f, -56f), new Vector2(302f, 24f), 13);
            prompt.alignment = TextAnchor.MiddleRight;
            prompt.color = new Color32(255, 219, 154, 255);

            Assign(presenter, ("game", game), ("hostile", hostile), ("panel", panel.gameObject),
                ("speaker", speaker), ("body", body), ("leftPortrait", left), ("rightPortrait", right));
            panel.gameObject.SetActive(false);
        }

        private static Image AddPortrait(RectTransform panel, string side, float x, string sprite)
        {
            Image frame = Panel(panel, side + " Portrait Frame", new Vector2(x, 116f), new Vector2(70f, 70f),
                new Color32(49, 37, 79, 245));
            Image portrait = Panel(frame.rectTransform, side + " Portrait", Vector2.zero, new Vector2(51f, 51f), Color.white);
            portrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + sprite + ".png");
            portrait.preserveAspect = true;
            return portrait;
        }
    }
}
