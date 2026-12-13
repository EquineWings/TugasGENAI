using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Line = CrownOfFeathers.Danmaku.DialoguePresenter.Line;
using Side = CrownOfFeathers.Danmaku.DialoguePresenter.Side;
using Object = UnityEngine.Object;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string StageTwoPath = Root + "/Scenes/Stage2Debug.unity";
        private const string MinaPath = Root + "/Sprites/Character/Mina/";
        private const string TwoArt = Root + "/Art/StageTwo/";

        [MenuItem("Danmaku/Open Stage 2 Debug")]
        public static void OpenStageTwo()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(StageTwoPath);
        }

        [MenuItem("Danmaku/Build Stage 2")]
        public static void BuildStageTwo()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(StageTwoPath) == null &&
                !AssetDatabase.CopyAsset(StageOnePath, StageTwoPath))
                throw new InvalidOperationException("Could not create the Stage 2 scene.");
            var scene = EditorSceneManager.OpenScene(StageTwoPath);
            var roots = scene.GetRootGameObjects();
            if (!roots.Any(r => r.GetComponent<StageTwoFlow>() != null))
            {
                GameObject Named(string name) => roots.Single(r => r != null && r.name == name);
                var game = FindComponent<GameManager>(scene);
                var upgrades = FindComponent<RunUpgrades>(scene);
                var skills = FindComponent<PlayerSkills>(scene);
                var hud = FindComponent<PrototypeHud>(scene);
                var dialogue = FindComponent<DialoguePresenter>(scene);
                var feedback = FindComponent<StageOneCombatFeedback>(scene);
                var player = skills.transform;
                var friendly = Named("Player Bullet Pool").GetComponent<BulletPool>();
                var hostile = Named("Enemy Bullet Pool").GetComponent<BulletPool>();
                var previousFlow = Named("Stage 1 Flow");
                var previous = new SerializedObject(previousFlow.GetComponent<StageOneFlow>());
                var title = (GameObject)previous.FindProperty("titleCard").objectReferenceValue;
                Object.DestroyImmediate(previousFlow.GetComponent<StageOneFlow>());
                previousFlow.name = "Stage 2 Flow";
                var flow = previousFlow.AddComponent<StageTwoFlow>();
                Object.DestroyImmediate(Named("Stage 1 Enemy Systems"));
                Object.DestroyImmediate(Named("Sangkara Midboss"));
                Object.DestroyImmediate(Named("Stage 1 Environment"));
                var waves = new GameObject("Stage 2 Enemy Systems").AddComponent<StageTwoWaves>();
                Assign(waves, ("game", game), ("skills", skills), ("player", player), ("hostile", hostile));
                var waveData = new SerializedObject(waves);
                var waveSprites = waveData.FindProperty("sprites");
                string[] enemies = { "feather_sprite", "feather_wisp", "royal_feather", "crown_sentinel" };
                waveSprites.arraySize = enemies.Length;
                for (int i = 0; i < enemies.Length; i++)
                    waveSprites.GetArrayElementAtIndex(i).objectReferenceValue = GameplaySprite("Enemies/" + enemies[i]);
                waveData.ApplyModifiedPropertiesWithoutUndo();

                var boss = Named("Sangkara Main Boss");
                var oldBoss = boss.GetComponent<SangkaraBossController>();
                var aim = (LineRenderer)new SerializedObject(oldBoss).FindProperty("phaseTwoAimLine").objectReferenceValue;
                Object.DestroyImmediate(oldBoss);
                boss.name = MinaEncounter.BossName;
                var mina = boss.AddComponent<MinaEncounter>();
                var target = boss.GetComponent<BossTarget>();
                Assign(mina, ("game", game), ("skills", skills), ("hostile", hostile), ("friendly", friendly),
                    ("player", player), ("target", target), ("aim", aim));
                aim.positionCount = 2;
                aim.enabled = false;
                var body = BossVisual(mina);
                var minaIdle = ImportTwoSprite(TwoArt + "LadyMinaGameplay.png", 256, true);
                SetArtHeight(body, minaIdle, 2.65f);
                var art = boss.GetComponent<StageOneBossArt>();
                Assign(art, ("encounter", null), ("mina", mina), ("idle", minaIdle), ("idleSecond", null),
                    ("moveLeft", null), ("moveRight", null), ("cast", null), ("hit", minaIdle));
                boss.SetActive(false);
                Assign(feedback, ("mina", mina), ("stageTwoEnemies", waves), ("mainVisual", body),
                    ("mainBoss", null), ("midboss", null), ("enemies", null));
                Assign(hud, ("stageTwo", waves), ("mina", mina), ("stageOne", null), ("encounter", null), ("boss", null));
                Assign(friendly, ("shotTarget", null), ("smallEnemyTargets", null), ("stageTwoTargets", waves));
                Assign(skills, ("bossTarget", null), ("smallEnemyTargets", null), ("stageTwoTargets", waves));
                Assign(flow, ("game", game), ("waves", waves), ("mina", mina), ("dialogue", dialogue),
                    ("title", title), ("skills", skills), ("upgrades", upgrades), ("friendly", friendly), ("hostile", hostile));
                var gameData = new SerializedObject(game);
                gameData.FindProperty("stageTwo").boolValue = true;
                gameData.ApplyModifiedPropertiesWithoutUndo();
                title.GetComponentInChildren<TMP_Text>(true).text = "STAGE 2\nThe Clockwork Passage";
                Named("Stage 1 Final Results").name = "Stage 2 Final Results";
                BindMinaDialogue(flow, dialogue);

                var background = new GameObject("Clockwork Observatory", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                background.sprite = ImportTwoSprite(TwoArt + "ClockworkObservatory.png", 2048, false);
                background.sortingOrder = -8;
                background.color = new Color(.75f, .76f, .83f);
                var size = background.sprite.bounds.size;
                background.transform.localScale = new Vector3(GameManager.HalfWidth * 2 / size.x, GameManager.HalfHeight * 2 / size.y, 1);
            }
            var hostilePool = scene.GetRootGameObjects().Single(r => r.name == "Enemy Bullet Pool").GetComponent<BulletPool>();
            Assign(hostilePool, ("clockNeedle", GameplaySprite("Bullets/enemy_needle")));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Stage 2 scene save failed.");
            var build = EditorBuildSettings.globalScenes.Where(x => x.path != StageTwoPath).ToList();
            int index = build.FindIndex(x => x.path == StageOnePath);
            build.Insert(index >= 0 ? index + 1 : build.Count, new EditorBuildSettingsScene(StageTwoPath, true));
            EditorBuildSettings.globalScenes = build.ToArray();
            AssetDatabase.SaveAssets();
        }

        private static Sprite ImportTwoSprite(string path, int maximum, bool alpha)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("Missing Stage 2 art " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = maximum;
            importer.alphaIsTransparency = alpha;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void BindMinaDialogue(StageTwoFlow flow, DialoguePresenter dialogue)
        {
            var neutral = ImportTwoSprite(MinaPath + "spr_boss2_neutral.png", 2048, true);
            var happy = ImportTwoSprite(MinaPath + "spr_boss2_happy.png", 2048, true);
            var contempt = ImportTwoSprite(MinaPath + "spr_boss2_contempt.png", 2048, true);
            var surprised = ImportTwoSprite(MinaPath + "spr_boss2_surprised.png", 2048, true);
            var nadia = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Character/Nadia/spr_MC_neutral.png");
            var smile = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Character/Nadia/spr_MC_smile.png");
            var right = (Image)new SerializedObject(dialogue).FindProperty("rightPortrait").objectReferenceValue;
            right.sprite = neutral;
            Line N(string text, bool teasing = false) => new Line("Nadia", Side.Left, text, teasing ? smile : nadia);
            Line M(string text, Sprite expression) => new Line("Lady Mina", Side.Right, text, expression);
            var data = new SerializedObject(flow);
            void Write(string field, params Line[] lines)
            {
                var array = data.FindProperty(field);
                array.arraySize = lines.Length;
                for (int i = 0; i < lines.Length; i++)
                {
                    var entry = array.GetArrayElementAtIndex(i);
                    entry.FindPropertyRelative("speaker").stringValue = lines[i].speaker;
                    entry.FindPropertyRelative("side").enumValueIndex = (int)lines[i].side;
                    entry.FindPropertyRelative("text").stringValue = lines[i].text;
                    entry.FindPropertyRelative("portrait").objectReferenceValue = lines[i].portrait;
                }
            }
            Write("opening",
                N("Lewat gerbang Hime-sama, ada observatorium tua. Saljunya berhenti di udara."),
                N("Bahkan salju perlu izin masuk, ya?", true));
            Write("beforeMidboss",
                M("Lady Wilhelmina Evangeline Pendleton-Cavendish III. Anda menginjak jalur pendulum saya.", neutral),
                N("Oh, maaf. Boleh saya lewat, Bu Mina?", true),
                M("Lady Mina sudah memadai. Mari kita ukur ketepatan langkah Anda.", contempt));
            Write("afterMidboss",
                M("Anda mendahului jarum saya. Kemungkinan itu seharusnya sangat kecil.", surprised),
                N("Kalau begitu, saya bantu Ibu menguji hitungannya lagi nanti.", true));
            Write("beforeBoss",
                M("Saya dibayar dengan teknologi langka untuk menjaga lorong ini. Kontraknya sangat terperinci.", neutral),
                N("Termasuk pasal tentang salju yang lupa jatuh?"),
                M("Itu anomali, dan alat saya mencatatnya hingga sepersekian detik. Perhatikan jarum yang ketiga.", happy),
                M("Namun urusan kontrak tetap urusan kontrak. Silakan bersiap, Nona Nadia.", contempt));
            Write("afterBoss",
                M("Jamnya berhenti pada ketukan yang salah. Saya sungguh tidak memperkirakan itu.", surprised),
                N("Bu Mina, boleh saya lihat catatan yang membuat Ibu penasaran tadi?", true),
                M("Lady Mina. Tentu. Gangguan waktunya datang setelah suhu turun.", neutral),
                M("Instrumen ini mengukur akibatnya, bukan penyebabnya.", neutral),
                M("Anda boleh lewat. Bawa catatannya, dan beri tahu saya apa yang Anda temukan.", happy));
            Write("ending",
                N("Salju mulai jatuh lagi. Di balik observatorium, udaranya justru makin dingin."),
                N("Baiklah. Catatan Bu Mina ikut ke barat bersama saya.", true));
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
