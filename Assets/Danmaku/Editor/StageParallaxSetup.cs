using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrownOfFeathers.Danmaku.Editor
{
    internal static class StageParallaxSetup
    {
        private const string SceneFolder = "Assets/Danmaku/Scenes/";
        private const string ArtFolder = "Assets/Danmaku/Art/StageParallax/";
        private const string RootName = "Stage Parallax";

        private readonly struct LayerPlan
        {
            internal readonly string Tile;
            internal readonly float Speed, Drift, EventOpacity;
            internal readonly Vector3 Opacity, EventTiming;

            internal LayerPlan(string tile, float speed, float drift, Vector3 opacity,
                Vector3 eventTiming = default, float eventOpacity = 0f)
            {
                (Tile, Speed, Drift, Opacity, EventTiming, EventOpacity) =
                    (tile, speed, drift, opacity, eventTiming, eventOpacity);
            }
        }

        [MenuItem("Danmaku/Assign Stage Parallax Backgrounds")]
        public static void Install()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Setup("Stage1Debug", "Stage 1 Environment", new LayerPlan[]
            {
                new("frost_sky", .20f, 0f, Vector3.one),
                new("frozen_mist", .46f, .32f, new(.60f, .67f, .55f), new(12f, 3.8f, 1f), .32f),
                new("glacial_ridges", .78f, .08f, new(.27f, .78f, .64f)),
                new("frozen_court", 1.18f, .04f, new(.04f, .82f, .64f)),
                new("royal_palace", 1.37f, .02f, new(0f, .07f, .82f)),
                new("snow_streaks", 2.95f, .22f, new(.68f, .83f, .75f)),
                new("feather_flurry", 2.36f, .26f, new(0f, .05f, .10f), new(12f, 3.2f, 0f), .60f)
            }, withGear: false);
            Setup("Stage2Debug", "Clockwork Observatory", new LayerPlan[]
            {
                new("temporal_sky", .25f, 0f, Vector3.one),
                new("distant_dials", .51f, .11f, new(.37f, .64f, .63f)),
                new("observatory_decks", .87f, 0f, new(.12f, .68f, .78f)),
                new("astronomical_gallery", 1.02f, .06f, new(0f, .11f, .73f)),
                new("gear_rails", 1.36f, 0f, new(.16f, .80f, .88f)),
                new("clock_motes", 3.18f, .12f, new(.68f, .78f, .83f)),
                new("emerald_discharge", 2.63f, .16f, new(0f, .04f, .12f), new(10f, 2.7f, 0f), .59f)
            }, withGear: true);
        }

        private static void Setup(string sceneName, string oldBackdrop, LayerPlan[] plan, bool withGear)
        {
            var scene = EditorSceneManager.OpenScene(SceneFolder + sceneName + ".unity");
            var roots = scene.GetRootGameObjects();
            var field = roots.Single(root => root.name == "Playfield").GetComponent<SpriteRenderer>();
            var environment = roots.Single(root => root.name == oldBackdrop);
            var host = roots.SingleOrDefault(root => root.name == RootName) ?? new GameObject(RootName);
            host.transform.position = field.transform.position;
            if (!host.TryGetComponent(out StageParallaxBackground controller))
                controller = host.AddComponent<StageParallaxBackground>();

            var data = new SerializedObject(controller);
            T Find<T>() where T : Component => roots.SelectMany(root => root.GetComponentsInChildren<T>(true)).SingleOrDefault();
            data.FindProperty("spriteMaterial").objectReferenceValue = field.sharedMaterial;
            data.FindProperty("game").objectReferenceValue = Find<GameManager>();
            data.FindProperty("dialogue").objectReferenceValue = Find<DialoguePresenter>();
            data.FindProperty("stageOne").objectReferenceValue = withGear ? null : Find<StageOneWaves>();
            data.FindProperty("hime").objectReferenceValue = withGear ? null : Find<SangkaraBossController>();
            data.FindProperty("stageTwo").objectReferenceValue = withGear ? Find<StageTwoWaves>() : null;
            data.FindProperty("mina").objectReferenceValue = withGear ? Find<MinaEncounter>() : null;
            data.FindProperty("encounterTint").colorValue = withGear
                ? new Color(.70f, .85f, .79f) : new Color(.75f, .82f, .94f);
            var layers = data.FindProperty("layers");
            layers.arraySize = plan.Length;
            for (int i = 0; i < plan.Length; i++)
            {
                var config = plan[i];
                var layer = layers.GetArrayElementAtIndex(i);
                layer.FindPropertyRelative("tile").objectReferenceValue = ImportTile(config.Tile);
                layer.FindPropertyRelative("fallSpeed").floatValue = config.Speed;
                layer.FindPropertyRelative("drift").floatValue = config.Drift;
                layer.FindPropertyRelative("journeyOpacity").vector3Value = config.Opacity;
                layer.FindPropertyRelative("eventTiming").vector3Value = config.EventTiming;
                layer.FindPropertyRelative("eventOpacity").floatValue = config.EventOpacity;
                layer.FindPropertyRelative("sortingOrder").intValue = -24 + i * 2;
                bool onRails = config.Tile == "gear_rails";
                bool hasRotor = withGear && (onRails || config.Tile == "astronomical_gallery");
                layer.FindPropertyRelative("ornament").objectReferenceValue = hasRotor ? ImportTile("brass_rotor") : null;
                if (hasRotor)
                {
                    layer.FindPropertyRelative("ornamentOffset").vector2Value = onRails
                        ? new Vector2(-5.38f, 5.5f) : new Vector2(5.22f, 7.93f);
                    layer.FindPropertyRelative("ornamentSize").floatValue = onRails ? 3.05f : 2.35f;
                    layer.FindPropertyRelative("degreesPerSecond").floatValue = onRails ? -12f : 7f;
                }
            }
            data.ApplyModifiedPropertiesWithoutUndo();

            // The viewport and border stay where they are. The sky tile replaces the obsolete solid fill.
            field.enabled = false;
            if (withGear)
                environment.GetComponent<SpriteRenderer>().enabled = false;
            else
                foreach (string name in new[] { "western_frost_far", "winter_keep_mid", "frost_pines_near", "light_snow_overlay" })
                    environment.transform.Find(name).GetComponent<SpriteRenderer>().enabled = false;

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save " + sceneName);
        }

        private static Sprite ImportTile(string name)
        {
            string path = ArtFolder + name + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("Missing parallax texture " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path)
                ?? throw new InvalidOperationException("Could not load parallax sprite " + path);
        }
    }
}
