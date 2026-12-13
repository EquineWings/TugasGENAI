using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string GameplayArtPath = Root + "/Art/GameplayGenerated/";
        private const string GameplayCharacterPath = Root + "/Sprites/Gameplay/";
        private const string StageArtPrefabs = Root + "/Prefabs/StageOneArt";

        [MenuItem("Danmaku/Assign Generated Nadia and Hime Sprites")]
        public static void AssignGeneratedCharacterSprites()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string frame in new[]
            {
                "Nadia/nadia_idle", "Nadia/nadia_move_left", "Nadia/nadia_move_right", "Nadia/nadia_focus",
                "Nadia/nadia_shoot", "Hime/hime_idle", "Hime/hime_cast", "Hime/hime_hover"
            })
                ImportGeneratedCharacterSprite(frame);

            foreach (string path in new[] { StageOnePath, StageTwoPath })
            {
                Scene scene = EditorSceneManager.OpenScene(path);
                var player = FindComponent<StageOnePlayerArt>(scene);
                var body = (SpriteRenderer)new SerializedObject(player).FindProperty("body").objectReferenceValue;
                BindNadiaFrames(player, body, body.sprite.bounds.size.y * body.transform.localScale.y);
                if (path == StageOnePath)
                {
                    var bosses = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StageOneBossArt>(true));
                    foreach (var boss in bosses)
                    {
                        body = (SpriteRenderer)new SerializedObject(boss).FindProperty("body").objectReferenceValue;
                        BindHimeFrames(boss, body, body.sprite.bounds.size.y * body.transform.localScale.y);
                    }
                }
                SaveStageOneArt(scene);
            }
        }

        [MenuItem("Danmaku/Apply Stage 1 Gameplay Characters")]
        public static void ApplyStageOneGameplayCharacters()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            BindGameplayCharacters(scene);
            SaveStageOneArt(scene);
        }

        [MenuItem("Danmaku/Restore Stage 1 Canonical Characters")]
        public static void RestoreStageOneCanonicalCharacters()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            BindGameplayCharacters(scene);
            BindCanonicalPortraits(scene);
            SaveStageOneArt(scene);
        }

        [MenuItem("Danmaku/Apply Stage 1 Gameplay Art")]
        public static void ApplyStageOneGameplayArt()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            BindGameplayCharacters(scene);
            BindEnvironment(scene);

            if (!AssetDatabase.IsValidFolder(StageArtPrefabs))
                AssetDatabase.CreateFolder(Root + "/Prefabs", "StageOneArt");
            var enemies = FindComponent<SmallEnemyPool>(scene);
            Assign(enemies,
                ("featherWispPrefab", ArtVariant<SmallEnemy>(scene, "FeatherWisp", "Enemies/feather_wisp")),
                ("crownSentinelPrefab", ArtVariant<SmallEnemy>(scene, "CrownSentinel", "Enemies/crown_sentinel")),
                ("royalFeatherPrefab", ArtVariant<SmallEnemy>(scene, "RoyalFeather", "Enemies/royal_feather")),
                ("featherSpritePrefab", ArtVariant<SmallEnemy>(scene, "FeatherSprite", "Enemies/feather_sprite")));
            var pools = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BulletPool>(true));
            foreach (var pool in pools)
            {
                bool hostile = new SerializedObject(pool).FindProperty("playerDetector").objectReferenceValue != null;
                var prefab = hostile
                    ? ArtVariant<Bullet>(scene, "EnemyBullet", "Bullets/enemy_small")
                    : ArtVariant<Bullet>(scene, "PlayerBullet", "Bullets/nadia_main_shot");
                Assign(pool, ("prefab", prefab));
            }

            BindStageOneCombatFeedback(scene);
            SaveStageOneArt(scene);
        }

        private static void SaveStageOneArt(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Stage 1 gameplay art.");
        }

        private static void BindGameplayCharacters(Scene scene)
        {
            BindGameplayPlayerArt(FindComponent<DanmakuPlayerController>(scene), FindComponent<PlayerShooter>(scene),
                FindComponent<GameManager>(scene));
            var main = FindComponent<SangkaraBossController>(scene);
            BindGameplayBossArt(main, main, 1.95f);
            BindGameplayBossArt(FindComponent<SangkaraMidboss>(scene), null, 1.5f);
        }

        private static void BindCanonicalPortraits(Scene scene)
        {
            var neutral = LoadPortrait("Nadia/spr_MC_neutral");
            var smile = LoadPortrait("Nadia/spr_MC_smile");
            var worried = LoadPortrait("Nadia/spr_MC_worried");
            var surprised = LoadPortrait("Nadia/spr_MC_surprised");
            var himeNeutral = LoadPortrait("HimeSama/spr_boss1_neutral");
            var himeSpeaking = LoadPortrait("HimeSama/spr_boss1_open mouth");
            var himeAngry = LoadPortrait("HimeSama/spr_boss1_angry");
            var himeFlustered = LoadPortrait("HimeSama/spr_boss1_flustered");
            var flow = FindComponent<StageOneFlow>(scene);
            Assign(flow, ("nadiaNeutral", neutral), ("nadiaSmile", smile), ("nadiaWorried", worried),
                ("nadiaSurprised", surprised));
            var data = new SerializedObject(flow);
            SetCanonicalLinePortraits(data, "midbossIntro", himeAngry, neutral, himeFlustered);
            SetCanonicalLinePortraits(data, "preBoss", himeSpeaking, smile, himeNeutral, smile);
            SetCanonicalLinePortraits(data, "closing", himeNeutral, smile, himeFlustered);
            SetCanonicalLinePortraits(data, "ending", worried, neutral);
            data.ApplyModifiedPropertiesWithoutUndo();

            var presenter = new SerializedObject(FindComponent<DialoguePresenter>(scene));
            ((Image)presenter.FindProperty("leftPortrait").objectReferenceValue).sprite = neutral;
            ((Image)presenter.FindProperty("rightPortrait").objectReferenceValue).sprite = himeNeutral;
        }

        private static void SetCanonicalLinePortraits(SerializedObject data, string field, params Sprite[] portraits)
        {
            var lines = data.FindProperty(field);
            if (lines.arraySize != portraits.Length)
                throw new InvalidOperationException("Review canonical portrait mapping for " + field);
            for (int i = 0; i < portraits.Length; i++)
                lines.GetArrayElementAtIndex(i).FindPropertyRelative("portrait").objectReferenceValue = portraits[i];
        }

        private static void BindGameplayPlayerArt(DanmakuPlayerController player, PlayerShooter shooter, GameManager game)
        {
            var data = new SerializedObject(player);
            var body = (SpriteRenderer)data.FindProperty("body").objectReferenceValue;
            var marker = (GameObject)data.FindProperty("focusMarker").objectReferenceValue;
            ReplaceAtExistingSize(marker.GetComponent<SpriteRenderer>(), GameplaySprite("VFX/focus_marker_luminous"));
            var effect = ArtLayer(player.transform, "Player Action Effect", body, body.sortingOrder - 1);
            effect.enabled = false;
            var presenter = player.GetComponent<StageOnePlayerArt>() ?? player.gameObject.AddComponent<StageOnePlayerArt>();
            Assign(presenter, ("game", game), ("body", body), ("focusMarker", marker),
                ("shooter", shooter), ("effect", effect), ("hitFlash", GameplaySprite("VFX/generic_hit_flash")));
            BindNadiaFrames(presenter, body, 1.3f);
        }

        private static void BindNadiaFrames(StageOnePlayerArt presenter, SpriteRenderer body, float height)
        {
            var idle = GameplayCharacterSprite("Nadia/nadia_idle");
            var focus = GameplayCharacterSprite("Nadia/nadia_focus");
            SetArtHeight(body, idle, height);
            Assign(presenter, ("idle", idle), ("idleSecond", null),
                ("moveLeft", GameplayCharacterSprite("Nadia/nadia_move_left")),
                ("moveRight", GameplayCharacterSprite("Nadia/nadia_move_right")), ("focus", focus),
                ("shoot", GameplayCharacterSprite("Nadia/nadia_shoot")), ("hit", focus));
        }

        private static void BindGameplayBossArt(Component actor, SangkaraBossController encounter, float height)
        {
            var body = actor.GetComponentsInChildren<SpriteRenderer>(true).Single(renderer => renderer.name == "BossVisual");
            SpriteRenderer crest = null;
            SpriteRenderer accent = null;
            if (encounter != null)
            {
                crest = ArtLayer(actor.transform, "Spell Crest", body, body.sortingOrder - 1);
                crest.sprite = GameplaySprite("Boss/hime_magic_crest");
                crest.color = new Color(1f, 1f, 1f, 0.62f);
                crest.transform.localScale = Vector3.one * 1.28f;
                crest.enabled = false;
                accent = ArtLayer(actor.transform, "Spell Activation Accent", body, body.sortingOrder - 1);
                accent.sprite = GameplaySprite("Boss/spell_activation_accent");
                accent.enabled = false;
            }
            var presenter = actor.GetComponent<StageOneBossArt>() ?? actor.gameObject.AddComponent<StageOneBossArt>();
            var emitter = new SerializedObject(actor).FindProperty("emitter").objectReferenceValue;
            Assign(presenter, ("target", actor.GetComponent<BossTarget>()), ("encounter", encounter),
                ("body", body), ("emitter", emitter), ("crest", crest), ("spellAccent", accent));
            BindHimeFrames(presenter, body, height);
        }

        private static void BindHimeFrames(StageOneBossArt presenter, SpriteRenderer body, float height)
        {
            var idle = GameplayCharacterSprite("Hime/hime_idle");
            var hover = GameplayCharacterSprite("Hime/hime_hover");
            SetArtHeight(body, idle, height);
            Assign(presenter, ("idle", idle), ("idleSecond", hover), ("moveLeft", null), ("moveRight", null),
                ("cast", GameplayCharacterSprite("Hime/hime_cast")), ("hit", idle));
        }

        private static void BindEnvironment(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var playfield = roots.Single(root => root.name == "Playfield");
            var template = playfield.GetComponent<SpriteRenderer>();
            foreach (Transform child in playfield.transform)
            {
                if (child.name == "Playfield Edge")
                    child.GetComponent<SpriteRenderer>().enabled = false;
            }
            var environment = roots.SingleOrDefault(root => root.name == "Stage 1 Environment") ??
                new GameObject("Stage 1 Environment");
            environment.transform.position = playfield.transform.position;
            string[] layers = { "western_frost_far", "winter_keep_mid", "frost_pines_near",
                "light_snow_overlay", "royal_frost_playfield_frame" };
            for (int i = 0; i < layers.Length; i++)
                ArtLayer(environment.transform, layers[i], template, template.sortingOrder + i + 1).sprite =
                    GameplaySprite("Backgrounds/" + layers[i]);
        }

        private static T ArtVariant<T>(Scene scene, string prefabName, string image) where T : Component
        {
            string path = $"{StageArtPrefabs}/{prefabName}StageOne.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
                return existing.GetComponent<T>();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{prefabName}.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            try
            {
                var renderer = instance.GetComponentInChildren<SpriteRenderer>(true);
                ReplaceAtExistingSize(renderer, GameplaySprite(image));
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer.transform);
                return PrefabUtility.SaveAsPrefabAsset(instance, path).GetComponent<T>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static SpriteRenderer ArtLayer(Transform parent, string name, SpriteRenderer template, int order)
        {
            var existing = parent.Find(name);
            var layer = existing != null ? existing.GetComponent<SpriteRenderer>() :
                new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sharedMaterial = template.sharedMaterial;
            layer.sortingLayerID = template.sortingLayerID;
            layer.sortingOrder = order;
            return layer;
        }

        private static void ReplaceAtExistingSize(SpriteRenderer renderer, Sprite sprite)
        {
            var bounds = Vector3.Scale(renderer.sprite.bounds.size, renderer.transform.localScale);
            float size = Mathf.Max(bounds.x, bounds.y);
            float scale = size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.transform.localScale = new Vector3(scale, scale, renderer.transform.localScale.z);
        }

        private static void SetArtHeight(SpriteRenderer renderer, Sprite sprite, float height)
        {
            renderer.sprite = sprite;
            renderer.color = Color.white;
            float scale = height / sprite.bounds.size.y;
            renderer.transform.localScale = new Vector3(scale, scale, renderer.transform.localScale.z);
        }

        private static Sprite GameplaySprite(string path)
        {
            string assetPath = GameplayArtPath + path + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) ??
                throw new InvalidOperationException("Missing gameplay sprite: " + assetPath);
        }

        private static Sprite GameplayCharacterSprite(string path)
        {
            string assetPath = GameplayCharacterPath + path + ".png";
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath) ??
                throw new InvalidOperationException("Missing gameplay character sprite: " + assetPath);
        }

        private static void ImportGeneratedCharacterSprite(string path)
        {
            string assetPath = GameplayCharacterPath + path + ".png";
            if (AssetImporter.GetAtPath(assetPath) is not TextureImporter importer)
                throw new InvalidOperationException("Missing gameplay sprite importer: " + assetPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
