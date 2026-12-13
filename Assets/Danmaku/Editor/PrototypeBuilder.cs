using System;
using System.IO;
using CrownOfFeathers.Danmaku;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string Root = "Assets/Danmaku";
        private const string ScenePath = Root + "/Scenes/DanmakuPrototype.unity";

        [MenuItem("Danmaku/Create Prototype Scene")]
        public static void Create()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (File.Exists(ScenePath))
            {
                Scene existing = EditorSceneManager.OpenScene(ScenePath);
                bool changed = ConfigureV02(existing);
                changed |= ConfigureHotfix(existing);
                changed |= ConfigureSangkara(existing);
                if (changed && !EditorSceneManager.SaveScene(existing))
                    throw new InvalidOperationException("Could not save the upgraded prototype scene.");
                return;
            }

            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Prefabs");
            Directory.CreateDirectory(Root + "/Sprites");
            AssetDatabase.Refresh();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 0, -10);
            camera.orthographic = true;
            camera.orthographicSize = GameManager.HalfHeight;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(6, 8, 15, 255);

            Material unlit = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            Sprite square = MakeSprite("Square", 1, 1, (_, _) => true);
            Sprite shot = MakeSprite("PlayerShot", 4, 12, (_, _) => true);
            Sprite orb = MakeSprite("EnemyOrb", 8, 8, Circle(8));
            Sprite core = MakeSprite("FocusCore", 6, 6, Circle(6));
            Sprite bossShape = MakeSprite("BossDiamond", 40, 32,
                (x, y) => Mathf.Abs(x) + Mathf.Abs(y) <= 1f);
            Sprite playerShape = MakeSprite("Guardian", 24, 22,
                (x, y) => y <= 0.96f - Mathf.Abs(x) * 1.5f && y >= -0.76f + Mathf.Abs(x) * 0.44f);

            SpriteRenderer field = Draw("Playfield", square, new Color32(19, 25, 46, 255), -10, unlit);
            field.transform.localScale = new Vector3(GameManager.ReferenceWidth, GameManager.ReferenceHeight, 1);
            for (int side = -1; side <= 1; side += 2)
            {
                SpriteRenderer line = Draw("Playfield Edge", square, new Color32(66, 80, 117, 255), -9, unlit);
                line.transform.SetParent(field.transform, false);
                line.transform.position = new Vector3(side * (GameManager.HalfWidth - 1f / 32f), 0, 0);
                line.transform.localScale = new Vector3(2f / GameManager.ReferenceWidth, 1, 1);
            }

            Bullet playerPrefab = MakeBullet("PlayerBullet", shot, new Color32(131, 232, 255, 255), 6, unlit);
            Bullet enemyPrefab = MakeBullet("EnemyBullet", orb, new Color32(255, 113, 164, 255), 4, unlit);

            GameManager game = new GameObject("Game Manager").AddComponent<GameManager>();
            CreateHud(game, camera);

            GameObject player = new GameObject("Sangkara (Placeholder)");
            player.transform.position = new Vector3(0, -7, 0);
            DanmakuPlayerController movement = player.AddComponent<DanmakuPlayerController>();
            GrazeDetector detector = player.AddComponent<GrazeDetector>();
            SpriteRenderer body = Draw("Guardian Sprite", playerShape, new Color32(102, 216, 222, 255), 3, unlit);
            body.transform.SetParent(player.transform, false);
            SpriteRenderer marker = Draw("6 px Focus Hitbox", core, new Color32(255, 251, 211, 255), 6, unlit);
            marker.transform.SetParent(player.transform, false);
            marker.gameObject.SetActive(false);
            Assign(movement, ("game", game), ("body", body), ("focusMarker", marker.gameObject));
            Assign(detector, ("game", game));

            BulletPool playerPool = MakePool("Player Bullet Pool", playerPrefab, 24);
            BulletPool enemyPool = MakePool("Enemy Bullet Pool", enemyPrefab, 128);
            Assign(enemyPool, ("playerDetector", detector));
            Assign(player.AddComponent<PlayerShooter>(), ("game", game), ("pool", playerPool));

            SpriteRenderer boss = Draw("Boss Emitter (Placeholder)", bossShape, new Color32(207, 153, 252, 255), 2, unlit);
            boss.transform.position = new Vector3(0f, 6f, 0f);
            Assign(boss.gameObject.AddComponent<BulletEmitter>(), ("pool", enemyPool));

            ConfigureV02(scene);
            ConfigureHotfix(scene);
            ConfigureSangkara(scene);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the prototype scene.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            AssetDatabase.SaveAssets();
            Debug.Log("DanmakuPrototype scene and projectile prefabs created.");
        }

        private static void CreateHud(GameManager game, Camera camera)
        {
            Canvas canvas = new GameObject("HUD", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            canvas.sortingOrder = 20;

            RectTransform rect = (RectTransform)canvas.transform;
            rect.sizeDelta = new Vector2(GameManager.ReferenceWidth, GameManager.ReferenceHeight);
            rect.localScale = Vector3.one / GameManager.PixelsPerUnit;

            Text lives = AddText(rect, "Lives", "Lives  3", new Vector2(-100, 296), TextAnchor.MiddleLeft, 16);
            Text graze = AddText(rect, "Graze", "Graze  0", new Vector2(100, 296), TextAnchor.MiddleRight, 16);
            Text gameOver = AddText(rect, "Game Over", "GAME OVER", Vector2.zero, TextAnchor.MiddleCenter, 24);
            gameOver.rectTransform.sizeDelta = new Vector2(240, 44);
            gameOver.enabled = false;
            Assign(game, ("playfieldCamera", camera), ("livesText", lives), ("grazeText", graze), ("gameOverText", gameOver));
        }

        private static Text AddText(RectTransform parent, string name, string value, Vector2 position,
            TextAnchor alignment, int size)
        {
            Text text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(136, 34);
            text.rectTransform.anchoredPosition = position;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color32(239, 241, 255, 255);
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        private static Bullet MakeBullet(string name, Sprite sprite, Color tint, int radiusInPixels, Material material)
        {
            GameObject instance = Draw(name, sprite, tint, 4, material).gameObject;
            Bullet bullet = instance.AddComponent<Bullet>();
            SerializedObject serialized = new SerializedObject(bullet);
            serialized.FindProperty("radius").floatValue = (float)radiusInPixels / GameManager.PixelsPerUnit;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            instance.SetActive(false);
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(instance, Root + "/Prefabs/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(instance);
            return asset.GetComponent<Bullet>();
        }

        private static BulletPool MakePool(string name, Bullet prefab, int count)
        {
            BulletPool pool = new GameObject(name).AddComponent<BulletPool>();
            Assign(pool, ("prefab", prefab));
            SerializedObject serialized = new SerializedObject(pool);
            serialized.FindProperty("prewarmCount").intValue = count;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return pool;
        }

        private static SpriteRenderer Draw(string name, Sprite sprite, Color tint, int order, Material material)
        {
            SpriteRenderer renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = order;
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Func<float, float, bool> Circle(int size)
        {
            float radius = 1f - 0.2f / size;
            return (x, y) => x * x + y * y <= radius * radius;
        }

        private static Sprite MakeSprite(string name, int width, int height, Func<float, float, bool> shape)
        {
            string path = Root + "/Sprites/" + name + ".png";
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool filled = shape(2f * (x + 0.5f) / width - 1f, 2f * (y + 0.5f) / height - 1f);
                texture.SetPixel(x, y, filled ? Color.white : Color.clear);
            }

            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = GameManager.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Assign(UnityEngine.Object target, params (string field, UnityEngine.Object value)[] references)
        {
            SerializedObject serialized = new SerializedObject(target);
            foreach (var reference in references)
                serialized.FindProperty(reference.field).objectReferenceValue = reference.value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
