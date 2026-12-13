using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CrownOfFeathers.Danmaku.Editor
{
    internal sealed class StageOneGameplayArtImporter : AssetPostprocessor
    {
        private const string PackPath = "Assets/Danmaku/Art/GameplayGenerated/";
        private const string CharactersPath = "Assets/Danmaku/Art/Characters/GameplayGenerated/";

        private void OnPreprocessTexture()
        {
            if ((!assetPath.StartsWith(PackPath, StringComparison.Ordinal) &&
                !assetPath.StartsWith(CharactersPath, StringComparison.Ordinal)) ||
                !assetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                return;

            var importer = (TextureImporter)assetImporter;
            string name = Path.GetFileNameWithoutExtension(assetPath);
            bool sheet = name == "nadia_gameplay_sheet" || name == "hime_sama_gameplay_sheet";
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = sheet ? SpriteImportMode.Multiple : SpriteImportMode.Single;
            importer.spritePixelsPerUnit = assetPath.StartsWith(PackPath + "Backgrounds/", StringComparison.Ordinal)
                ? 16f : 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);

            if (name == "nadia_gameplay_sheet")
                Slice(importer, 40, 56, new[] { "nadia_idle", "nadia_move_left", "nadia_move_right", "nadia_focus", "nadia_hit" });
            else if (name == "hime_sama_gameplay_sheet")
                Slice(importer, 64, 96, new[] { "hime_sama_idle", "hime_sama_hit" });
        }

        private static void Slice(TextureImporter importer, int width, int height, string[] names)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
            provider.InitSpriteEditorDataProvider();
            var rects = new SpriteRect[names.Length];
            var pairs = new SpriteNameFileIdPair[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var id = new GUID(Hash128.Compute(names[i]).ToString());
                rects[i] = new SpriteRect
                {
                    name = names[i],
                    spriteID = id,
                    rect = new Rect(i * width, 0, width, height),
                    pivot = new Vector2(0.5f, 0.5f),
                    alignment = SpriteAlignment.Center
                };
                pairs[i] = new SpriteNameFileIdPair(names[i], id);
            }
            provider.SetSpriteRects(rects);
            provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs);
            provider.Apply();
        }
    }
}
