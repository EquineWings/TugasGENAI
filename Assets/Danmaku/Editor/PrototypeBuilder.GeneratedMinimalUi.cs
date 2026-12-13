using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string GeneratedUiPath = Root + "/Art/UI/GeneratedMinimal";

        private static readonly Dictionary<string, string> FigmaHudReplacements = new()
        {
            ["ui_frame_dialogue"] = "hud_frame",
            ["ui_dialogue_corner_bl"] = "hud_corner",
            ["ui_dialogue_corner_br"] = "hud_corner",
            ["ui_ornament_divider_line"] = "hud_divider",
            ["ui_ornament_feather"] = "royal_feather",
            ["ui_ornament_crown"] = "royal_crown",
            ["ui_icon_life_full"] = "life_full",
            ["ui_icon_life_empty"] = "life_empty",
            ["ui_icon_slow_time"] = "chrono_clock",
            ["ui_icon_bomb"] = "nova_feather_burst",
            ["ui_icon_invulnerability"] = "grace_shield",
            ["ui_icon_graze"] = "graze_eye",
            ["ui_bar_sp_bg"] = "sp_bar_bg",
            ["ui_bar_sp_fill"] = "sp_bar_fill",
            ["ui_bar_sp_frame"] = "sp_bar_frame",
            ["ui_bar_boss_bg"] = "boss_bar_bg",
            ["ui_bar_boss_fill"] = "boss_bar_fill",
            ["ui_bar_boss_frame"] = "boss_bar_frame",
            ["ui_panel_window_bg"] = "hud_surface",
            ["ui_panel_dialogue"] = "dialogue_surface",
            ["ui_panel_dialogue_bg"] = "dialogue_surface",
            ["ui_panel_nameplate"] = "speaker_nameplate",
            ["ui_dialogue_continue"] = "dialogue_continue",
        };

        [MenuItem("Danmaku/Apply Stage 1 Generated UI Art")]
        public static void ApplyStageGeneratedUiArt()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            ApplyGeneratedUiSkin(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Stage 1 UI art.");
        }

        private static void ApplyGeneratedUiSkin(Scene scene)
        {
            ConfigureGeneratedUiImports();
            var hud = new SerializedObject(FindComponent<PrototypeHud>(scene));
            var layout = new SerializedObject(FindComponent<SideHudLayout>(scene));
            var dialogue = new SerializedObject(FindComponent<DialoguePresenter>(scene));
            var sidebar = (RectTransform)layout.FindProperty("rightPanel").objectReferenceValue;
            var playfieldFrame = (RectTransform)layout.FindProperty("arcadeFrame").objectReferenceValue;
            var bossStrip = (RectTransform)hud.FindProperty("compactBossStrip").objectReferenceValue;
            var dialoguePanel = (GameObject)dialogue.FindProperty("panel").objectReferenceValue;
            foreach (var root in new[] { sidebar.gameObject, playfieldFrame.gameObject, bossStrip.gameObject, dialoguePanel })
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    string path = AssetDatabase.GetAssetPath(image.sprite);
                    if (path.StartsWith(FigmaUiPath + "/", StringComparison.Ordinal))
                    {
                        string original = Path.GetFileNameWithoutExtension(path);
                        if (!FigmaHudReplacements.TryGetValue(original, out string replacement))
                            throw new InvalidOperationException("No generated HUD replacement for " + path);
                        if (image.name == "Figma Dialogue Frame")
                            replacement = "dialogue_frame";
                        image.sprite = GeneratedUiSprite(replacement);
                    }

                    if (image.sprite != null && (image.sprite.name == "hud_frame" || image.sprite.name == "dialogue_frame"))
                        image.pixelsPerUnitMultiplier = 1f;
                }
            }

            ApplySprite(sidebar.Find("Minimal Sidebar").GetComponent<Image>(), GeneratedUiSprite("hud_surface"), Image.Type.Simple);
            ApplySprite(bossStrip.GetComponent<Image>(), GeneratedUiSprite("hud_surface"), Image.Type.Simple);

            // The SP fill still uses the bound rect's width. The boss fill still uses Image.fillAmount.
            var spFill = (Image)hud.FindProperty("spFill").objectReferenceValue;
            var spTrack = spFill.transform.parent;
            ApplySprite(spTrack.GetComponent<Image>(), GeneratedUiSprite("sp_bar_bg"), Image.Type.Simple);
            ApplySprite(spFill, GeneratedUiSprite("sp_bar_fill"), Image.Type.Simple);
            var spFrame = spTrack.Find("Figma Meter Frame").GetComponent<Image>();
            ApplySprite(spFrame, GeneratedUiSprite("sp_bar_frame"), Image.Type.Sliced);
            spFrame.fillCenter = false;
            Stretch(spFrame.rectTransform);
            spFrame.gameObject.SetActive(true);

            var bossFill = (Image)hud.FindProperty("bossFill").objectReferenceValue;
            var bossFrame = bossFill.transform.parent.Find("Figma Meter Frame").GetComponent<Image>();
            bossFrame.type = Image.Type.Sliced;
            bossFrame.fillCenter = false;

            var skillLabels = hud.FindProperty("skillLabels");
            var nova = (TMP_Text)skillLabels.GetArrayElementAtIndex((int)PlayerSkills.Skill.FeatherNova).objectReferenceValue;
            nova.color = new Color32(245, 125, 74, 255);
        }

        private static void ConfigureGeneratedUiImports()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { GeneratedUiPath }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    continue;
                var border = Path.GetFileNameWithoutExtension(path) switch
                {
                    "hud_frame" or "dialogue_frame" => new Vector4(4, 4, 4, 4),
                    "speaker_nameplate" => new Vector4(2, 4, 2, 4),
                    "sp_bar_frame" or "boss_bar_frame" => new Vector4(3, 1, 3, 1),
                    _ => Vector4.zero
                };
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                if (importer.textureType == TextureImporterType.Sprite &&
                    importer.spriteImportMode == SpriteImportMode.Single &&
                    importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed &&
                    importer.spriteBorder == border)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
        }

        private static Sprite GeneratedUiSprite(string sprite) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{GeneratedUiPath}/{sprite}.png") ??
            throw new InvalidOperationException("Missing generated UI sprite " + sprite);
    }
}
