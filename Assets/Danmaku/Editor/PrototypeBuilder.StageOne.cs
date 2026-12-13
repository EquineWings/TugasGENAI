using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string StageOnePath = Root + "/Scenes/Stage1Debug.unity";

        [MenuItem("Danmaku/Open Stage 1 Debug")]
        public static void OpenStageOne()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StageOnePath) == null &&
                !AssetDatabase.CopyAsset(ScenePath, StageOnePath))
                throw new InvalidOperationException("Could not copy the prototype scene for Stage 1.");

            var scene = EditorSceneManager.OpenScene(StageOnePath);
            var roots = scene.GetRootGameObjects();
            bool changed = !roots.Any(root => root.GetComponent<StageOneWaves>() != null);
            if (changed)
            {
                var boss = roots.Single(root => root.GetComponent<SangkaraBossController>() != null);
                var game = roots.Single(root => root.GetComponent<GameManager>() != null).GetComponent<GameManager>();
                var player = roots.Single(root => root.GetComponent<DanmakuPlayerController>() != null);
                var skills = player.GetComponent<PlayerSkills>();
                var hud = roots.Single(root => root.GetComponent<PrototypeHud>() != null).GetComponent<PrototypeHud>();
                var hostile = roots.Single(root => root.name == "Enemy Bullet Pool").GetComponent<BulletPool>();
                var friendly = roots.Single(root => root.name == "Player Bullet Pool").GetComponent<BulletPool>();
                var material = boss.transform.Find("BossVisual").GetComponent<SpriteRenderer>().sharedMaterial;

                var systems = new GameObject("Stage 1 Enemy Systems");
                var emitter = systems.AddComponent<BulletEmitter>();
                var enemies = systems.AddComponent<SmallEnemyPool>();
                var waves = systems.AddComponent<StageOneWaves>();
                Assign(emitter, ("pool", hostile));
                Assign(enemies, ("emitter", emitter), ("game", game), ("skills", skills), ("player", player.transform),
                    ("featherWispPrefab", MakeSmallEnemy("Feather Wisp", SmallEnemy.Kind.FeatherWisp, "EnemyOrb",
                        new Color32(162, 240, 212, 255), 2.25f, 20f, 2.45f, 1.65f, material)),
                    ("crownSentinelPrefab", MakeSmallEnemy("Crown Sentinel", SmallEnemy.Kind.CrownSentinel, "BossDiamond",
                        new Color32(252, 192, 116, 255), 0.65f, 45f, 2.35f, 0.82f, material)),
                    ("royalFeatherPrefab", MakeSmallEnemy("Royal Feather", SmallEnemy.Kind.RoyalFeather, "Guardian",
                        new Color32(210, 164, 254, 255), 0.9f, 15f, 2.8f, 1.32f, material)));
                Assign(waves, ("game", game), ("skills", skills), ("enemies", enemies));
                Assign(friendly, ("shotTarget", null), ("smallEnemyTargets", enemies));
                Assign(skills, ("bossTarget", null), ("smallEnemyTargets", enemies));
                Assign(hud, ("boss", null), ("encounter", null), ("stageOne", waves));

                var layout = roots.Single(root => root.GetComponent<SideHudLayout>() != null);
                layout.transform.Find("Run Stats/Boss Health").GetComponent<Text>().text = "STAGE 1 · WAVE 1 / 5";
                Object.DestroyImmediate(boss);
            }

            changed |= ConfigureStageMidboss(scene);
            changed |= ConfigureStageDialogue(scene);
            changed |= ConfigureStageWaveRebalance(scene);
            if (!changed)
                return;

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Stage 1 debug scene.");
            AssetDatabase.SaveAssets();
            Debug.Log("Stage 1 debug scene configured.");
        }

        private static bool ConfigureStageMidboss(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            if (roots.Any(root => root.GetComponent<SangkaraMidboss>() != null))
                return false;

            var game = roots.Single(root => root.GetComponent<GameManager>() != null).GetComponent<GameManager>();
            var player = roots.Single(root => root.GetComponent<DanmakuPlayerController>() != null);
            var skills = player.GetComponent<PlayerSkills>();
            var waves = roots.Single(root => root.GetComponent<StageOneWaves>() != null).GetComponent<StageOneWaves>();
            var friendly = roots.Single(root => root.name == "Player Bullet Pool").GetComponent<BulletPool>();

            var midboss = new GameObject("Sangkara Midboss").AddComponent<SangkaraMidboss>();
            midboss.transform.position = new Vector3(0f, 6f, 0f);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/BossDiamond.png");
            var material = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            var visual = Draw("BossVisual", sprite, new Color32(207, 153, 252, 255), 2, material);
            visual.transform.SetParent(midboss.transform, false);

            var target = midboss.GetComponent<BossTarget>();
            var stats = new SerializedObject(target);
            stats.FindProperty("maxHealth").floatValue = 420f;
            stats.ApplyModifiedPropertiesWithoutUndo();

            Assign(midboss, ("game", game), ("skills", skills), ("emitter", waves.GetComponent<BulletEmitter>()),
                ("player", player.transform));
            Assign(waves, ("midboss", midboss));
            Assign(friendly, ("shotTarget", target));
            Assign(skills, ("bossTarget", target));
            midboss.gameObject.SetActive(false);
            return true;
        }

        private static SmallEnemy MakeSmallEnemy(string name, SmallEnemy.Kind kind, string spriteName, Color color,
            float scale, float hp, float speed, float interval, Material material)
        {
            var enemy = new GameObject(name).AddComponent<SmallEnemy>();
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/" + spriteName + ".png");
            var visual = Draw("EnemyVisual", sprite, color, 2, material);
            visual.transform.SetParent(enemy.transform, false);
            visual.transform.localScale = new Vector3(scale, scale, 1f);
            var stats = new SerializedObject(enemy.GetComponent<BossTarget>());
            stats.FindProperty("maxHealth").floatValue = hp;
            stats.FindProperty("hitRadius").floatValue = kind == SmallEnemy.Kind.CrownSentinel ? 0.36f : 0.25f;
            stats.ApplyModifiedPropertiesWithoutUndo();

            var movement = new SerializedObject(enemy);
            movement.FindProperty("kind").enumValueIndex = (int)kind;
            movement.FindProperty("moveSpeed").floatValue = speed;
            movement.FindProperty("shotInterval").floatValue = interval;
            movement.ApplyModifiedPropertiesWithoutUndo();

            enemy.gameObject.SetActive(false);
            string path = Root + "/Prefabs/" + name.Replace(" ", "") + ".prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(enemy.gameObject, path);
            Object.DestroyImmediate(enemy.gameObject);
            return saved.GetComponent<SmallEnemy>();
        }
    }
}
