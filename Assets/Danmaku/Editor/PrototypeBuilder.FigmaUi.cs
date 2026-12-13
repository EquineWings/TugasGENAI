using System;
using System.Linq;
using TMPro;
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
        private const string FigmaUiPath = Root + "/Art/UI/Figma";
        private static readonly Vector4 PanelBorder = new Vector4(16, 16, 16, 16);
        private static readonly Vector4 NameplateBorder = new Vector4(12, 8, 12, 8);

        [MenuItem("Danmaku/Apply Stage 1 Figma HUD and Dialogue")]
        public static void ApplyStageFigmaUi()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (TMP_Settings.instance == null || TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("TextMeshPro Essential Resources are required for the HUD text.");
            var font = TMP_Settings.defaultFontAsset;
            ConfigureFigmaImports();

            Scene scene = EditorSceneManager.OpenScene(StageOnePath);
            var hud = new SerializedObject(FindComponent<PrototypeHud>(scene));
            var game = new SerializedObject(FindComponent<GameManager>(scene));
            var dialogue = new SerializedObject(FindComponent<DialoguePresenter>(scene));
            var bossLabel = ConvertField(hud, "bossLabel", font);
            var score = ConvertField(hud, "scoreLabel", font);
            score.enableAutoSizing = true;
            score.fontSizeMin = 14f;
            score.fontSizeMax = score.fontSize;

            ConvertField(hud, "spLabel", font);
            ConvertField(hud, "spellBanner", font);
            ConvertField(hud, "levelsLabel", font);
            var lives = ConvertField(game, "livesText", font);
            var graze = ConvertField(game, "grazeText", font);
            AddStatIcon(lives, SpriteAt("IconsAndBanners/ui_icon_life_full"));
            AddStatIcon(graze, SpriteAt("IconsAndBanners/ui_icon_graze"));
            game.ApplyModifiedPropertiesWithoutUndo();

            Image spFill = (Image)hud.FindProperty("spFill").objectReferenceValue;
            var spTrack = spFill.transform.parent.GetComponent<Image>();
            SkinMeter(spTrack, spFill, "sp");

            RectTransform stats = (RectTransform)bossLabel.transform.parent;
            var bossTrack = FigmaImage(stats, "Boss HP Meter");
            bossTrack.rectTransform.anchoredPosition = new Vector2(0f, -151f);
            var bossFill = FigmaImage(bossTrack.rectTransform, "Boss HP Fill");
            SkinMeter(bossTrack, bossFill, "boss");
            bossTrack.gameObject.SetActive(false);
            hud.FindProperty("bossFill").objectReferenceValue = bossFill;

            var skillLabels = hud.FindProperty("skillLabels");
            string[] names = { "ui_icon_slow_time", "ui_icon_bomb", "ui_icon_invulnerability" };
            for (int i = 0; i < names.Length; i++)
            {
                var label = ConvertLabel(skillLabels.GetArrayElementAtIndex(i), font);
                var card = (RectTransform)label.transform.parent;
                AddIcon(card, "Figma Skill Icon", SpriteAt("IconsAndBanners/" + names[i]),
                    new Vector2(-87, 0), 34);
                label.rectTransform.anchoredPosition = new Vector2(19f, 0);
                label.rectTransform.sizeDelta = new Vector2(172f, label.rectTransform.sizeDelta.y);
            }
            hud.ApplyModifiedPropertiesWithoutUndo();

            SkinSidePanel(stats);
            RectTransform skillPanel = (RectTransform)spTrack.transform.parent;
            SkinSidePanel(skillPanel);
            ConvertHeading(stats, "RUN STATS", font);
            ConvertHeading(skillPanel, "SKILLS", font);
            ConvertHeading(skillPanel, "UPGRADE LEVELS", font);
            SkinDialogue(dialogue, font);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Stage 1 HUD.");
        }

        private static void ConfigureFigmaImports()
        {
            foreach (string file in AssetDatabase.FindAssets("t:Texture2D", new[] { FigmaUiPath })
                .Select(AssetDatabase.GUIDToAssetPath).Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = false;
                importer.sRGBTexture = true;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                string name = System.IO.Path.GetFileNameWithoutExtension(file);
                if (name == "ui_panel_dialogue" || name == "ui_frame_dialogue" ||
                    name == "ui_panel_window_bg" || name == "ui_frame_window")
                    importer.spriteBorder = PanelBorder;
                else if (name == "ui_panel_nameplate")
                    importer.spriteBorder = NameplateBorder;
                importer.SaveAndReimport();
            }
        }

        private static Sprite SpriteAt(string path) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{FigmaUiPath}/{path}.png") ??
            throw new InvalidOperationException("Missing Figma sprite " + path);

        private static Image FigmaImage(RectTransform parent, string name)
        {
            var existing = parent.Find(name);
            return existing != null ? existing.GetComponent<Image>() :
                Panel(parent, name, Vector2.zero, Vector2.zero, Color.white);
        }

        private static void ApplySprite(Image image, Sprite sprite, Image.Type type)
        {
            image.sprite = sprite;
            image.color = Color.white;
            image.type = type;
            image.useSpriteMesh = false;
            image.raycastTarget = false;
        }

        private static void SkinMeter(Image track, Image fill, string key)
        {
            Sprite background = SpriteAt($"Bars/ui_bar_{key}_bg");
            const float width = 224f;
            float scale = width / background.rect.width;
            track.rectTransform.sizeDelta = background.rect.size * scale;
            ApplySprite(track, background, Image.Type.Simple);
            Sprite fillSprite = SpriteAt($"Bars/ui_bar_{key}_fill");
            ApplySprite(fill, fillSprite, Image.Type.Filled);
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = fillRect.anchorMax = fillRect.pivot = Vector2.one * 0.5f;
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = fillSprite.rect.size * scale;
            var frame = FigmaImage(track.rectTransform, "Figma Meter Frame");
            ApplySprite(frame, SpriteAt($"Bars/ui_bar_{key}_frame"), Image.Type.Simple);
            frame.rectTransform.sizeDelta = track.rectTransform.sizeDelta;
            frame.transform.SetAsLastSibling();
        }

        private static void SkinSidePanel(RectTransform panel)
        {
            ApplySprite(panel.GetComponent<Image>(), SpriteAt("Panels/ui_panel_window_bg"), Image.Type.Sliced);
            var frame = FigmaImage(panel, "Figma Window Frame");
            ApplySprite(frame, SpriteAt("Panels/ui_frame_window"), Image.Type.Sliced);
            Stretch(frame.rectTransform);
            frame.transform.SetAsFirstSibling();
            var trim = panel.Find("Top Trim");
            if (trim != null)
                trim.gameObject.SetActive(false);
        }

        private static void SkinDialogue(SerializedObject presenter, TMP_FontAsset font)
        {
            GameObject panel = (GameObject)presenter.FindProperty("panel").objectReferenceValue;
            RectTransform rect = (RectTransform)panel.transform;
            ApplySprite(panel.GetComponent<Image>(), SpriteAt("Panels/ui_panel_dialogue"), Image.Type.Sliced);
            var frame = FigmaImage(rect, "Figma Dialogue Frame");
            ApplySprite(frame, SpriteAt("Panels/ui_frame_dialogue"), Image.Type.Sliced);
            Stretch(frame.rectTransform);
            frame.transform.SetAsFirstSibling();
            var trim = rect.Find("Gold Trim");
            if (trim != null)
                trim.gameObject.SetActive(false);

            var speaker = ConvertField(presenter, "speaker", font);
            ConvertField(presenter, "body", font);
            var plate = FigmaImage(rect, "Figma Speaker Nameplate");
            ApplySprite(plate, SpriteAt("Panels/ui_panel_nameplate"), Image.Type.Sliced);
            plate.rectTransform.anchoredPosition = new Vector2(0, 55);
            plate.rectTransform.sizeDelta = new Vector2(308, 26);
            if (plate.transform.GetSiblingIndex() > speaker.transform.GetSiblingIndex())
                plate.transform.SetSiblingIndex(speaker.transform.GetSiblingIndex());
            speaker.rectTransform.sizeDelta = new Vector2(288, 26);
            var prompt = ConvertText(rect.Find("Advance").GetComponent<MaskableGraphic>(), font);
            prompt.rectTransform.anchoredPosition = new Vector2(-23, -56);
            AddIcon(rect, "Figma Continue Icon", SpriteAt("IconsAndBanners/ui_dialogue_continue"),
                new Vector2(139, -56), 25);
            presenter.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void AddStatIcon(TMP_Text label, Sprite sprite)
        {
            AddIcon(label.rectTransform, "Figma Stat Icon", sprite, new Vector2(-80, 0), 29);
            label.margin = new Vector4(28, 0, 0, 0);
        }

        private static void AddIcon(RectTransform parent, string name, Sprite sprite, Vector2 position, float size)
        {
            var image = FigmaImage(parent, name);
            ApplySprite(image, sprite, Image.Type.Simple);
            image.preserveAspect = true;
            image.rectTransform.anchoredPosition = position;
            image.rectTransform.sizeDelta = new Vector2(size, size);
        }

        private static TMP_Text ConvertField(SerializedObject owner, string field, TMP_FontAsset font) =>
            ConvertLabel(owner.FindProperty(field), font);

        private static void ConvertHeading(RectTransform panel, string name, TMP_FontAsset font)
        {
            var heading = panel.Find(name);
            if (heading != null)
                ConvertText(heading.GetComponent<MaskableGraphic>(), font);
        }

        private static TMP_Text ConvertLabel(SerializedProperty property, TMP_FontAsset font)
        {
            var label = ConvertText((MaskableGraphic)property.objectReferenceValue, font);
            property.objectReferenceValue = label;
            return label;
        }

        private static TMP_Text ConvertText(MaskableGraphic graphic, TMP_FontAsset font)
        {
            if (graphic is TMP_Text existing)
                return existing;
            var original = (Text)graphic;
            GameObject owner = original.gameObject;
            string text = original.text;
            Color color = original.color;
            int size = original.fontSize;
            bool visible = original.enabled;
            bool richText = original.supportRichText;
            TextAnchor alignment = original.alignment;
            Object.DestroyImmediate(original);
            var label = owner.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.richText = richText;
            label.raycastTarget = false;
            label.alignment = alignment switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.MiddleLeft => TextAlignmentOptions.MidlineLeft,
                TextAnchor.MiddleRight => TextAlignmentOptions.MidlineRight,
                _ => TextAlignmentOptions.Center
            };
            label.enabled = visible;
            return label;
        }
    }
}
