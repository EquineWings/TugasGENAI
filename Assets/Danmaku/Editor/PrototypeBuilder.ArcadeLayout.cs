using System;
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
        private static readonly Color ArcadeGold = new Color32(251, 185, 84, 255);
        private static readonly Color ArcadeInk = new Color32(46, 34, 47, 255);
        private static readonly Color ArcadePaper = new Color32(199, 220, 208, 255);

        [MenuItem("Danmaku/Apply Playfield Dimensions")]
        public static void ApplyPlayfieldDimensions()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            foreach (string path in new[] { ScenePath, StageOnePath })
            {
                var scene = EditorSceneManager.OpenScene(path);
                var field = Array.Find(scene.GetRootGameObjects(), root => root.name == "Playfield").transform;
                field.localScale = new Vector3(GameManager.ReferenceWidth, GameManager.ReferenceHeight, field.localScale.z);
                foreach (Transform edge in field)
                {
                    if (edge.name != "Playfield Edge")
                        continue;

                    var position = edge.position;
                    float side = Mathf.Sign(edge.localPosition.x);
                    position.x = field.position.x + side * (GameManager.HalfWidth - 1f / GameManager.PixelsPerUnit);
                    edge.position = position;
                    var scale = edge.localScale;
                    scale.x = 2f / GameManager.ReferenceWidth;
                    edge.localScale = scale;
                }

                var hud = (RectTransform)FindComponent<PrototypeHud>(scene).transform;
                hud.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, GameManager.ReferenceWidth);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save playfield dimensions in " + path);
            }
        }

        [MenuItem("Danmaku/Apply Stage 1 Arcade Layout")]
        public static void ApplyStageArcadeLayout()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var scene = EditorSceneManager.OpenScene(StageOnePath);
            var layout = FindComponent<SideHudLayout>(scene);
            var layoutData = new SerializedObject(layout);
            var oldStats = (RectTransform)layoutData.FindProperty("leftPanel").objectReferenceValue;
            if (oldStats == null)
            {
                ApplyCompactCombatHud(scene, layoutData);
                return;
            }
            var sidebar = (RectTransform)layoutData.FindProperty("rightPanel").objectReferenceValue;
            var hud = FindComponent<PrototypeHud>(scene);
            var hudData = new SerializedObject(hud);
            var game = new SerializedObject(FindComponent<GameManager>(scene));
            var font = TMP_Settings.defaultFontAsset;

            MovePlayfieldHeading(hudData, (RectTransform)hud.transform);
            sidebar.name = "Arcade Sidebar";
            sidebar.sizeDelta = new Vector2(400f, GameManager.ReferenceHeight);
            var stack = sidebar.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(22, 22, 18, 18);
            stack.spacing = 5;
            stack.childAlignment = TextAnchor.UpperLeft;
            stack.childControlWidth = stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            foreach (string child in new[] { "SKILLS", "UPGRADE LEVELS", "Top Trim" })
            {
                var decoration = sidebar.Find(child);
                if (decoration != null)
                    Object.DestroyImmediate(decoration.gameObject);
            }
            var frame = sidebar.Find("Figma Window Frame");
            if (frame != null)
                frame.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var title = CreateArcadeText(sidebar, font, "Arcade Title", "Crown of Feathers", 29f, ArcadeGold);
            AddArcadeRow(sidebar, title.rectTransform, 62f);
            AddIcon(title.rectTransform, "Title Crown", SpriteAt("IconsAndBanners/ui_ornament_crown"), Vector2.zero, 34f);
            SetLeadingIcon(title, "Title Crown", 44f);

            var score = ArcadeLabel(hudData, "scoreLabel");
            AddArcadeRow(sidebar, score.rectTransform, 42f);
            score.fontSizeMax = 24f;
            var lives = ArcadeLabel(game, "livesText");
            AddArcadeRow(sidebar, lives.rectTransform, 32f);
            SetLeadingIcon(lives, "Figma Stat Icon", 42f);

            var spLabel = ArcadeLabel(hudData, "spLabel");
            spLabel.color = new Color32(143, 211, 255, 255);
            AddArcadeRow(sidebar, spLabel.rectTransform, 24f);
            var spFill = (Image)hudData.FindProperty("spFill").objectReferenceValue;
            var spTrack = (RectTransform)spFill.transform.parent;
            var meterRow = new GameObject("SP Meter Row", typeof(RectTransform)).GetComponent<RectTransform>();
            AddArcadeRow(sidebar, meterRow, 23f);
            spTrack.SetParent(meterRow, false);
            spTrack.anchorMin = spTrack.anchorMax = spTrack.pivot = new Vector2(0f, 0.5f);
            spTrack.anchoredPosition = Vector2.zero;
            spTrack.localScale = Vector3.one * 1.45f;

            var labels = hudData.FindProperty("skillLabels");
            var accents = new Color32[] { new Color32(143, 211, 255, 255), new Color32(230, 144, 78, 255),
                new Color32(168, 132, 243, 255) };
            for (int i = 0; i < labels.arraySize; i++)
            {
                var label = (TMP_Text)labels.GetArrayElementAtIndex(i).objectReferenceValue;
                var card = (RectTransform)label.transform.parent;
                AddArcadeRow(sidebar, card, 59f);
                SkinArcadeSkill(card, label, accents[i]);
            }

            var graze = ArcadeLabel(game, "grazeText");
            AddArcadeRow(sidebar, graze.rectTransform, 32f);
            SetLeadingIcon(graze, "Figma Stat Icon", 42f);
            var multiplier = CreateArcadeText(sidebar, font, "Graze Multiplier", string.Empty, 17f, ArcadeGold);
            AddArcadeRow(sidebar, multiplier.rectTransform, 26f);
            var stage = CreateArcadeText(sidebar, font, "Stage and Wave", string.Empty, 17f, ArcadeGold);
            AddArcadeRow(sidebar, stage.rectTransform, 42f);
            var levels = ArcadeLabel(hudData, "levelsLabel");
            AddArcadeRow(sidebar, levels.rectTransform, 65f);
            hudData.FindProperty("multiplierLabel").objectReferenceValue = multiplier;
            hudData.FindProperty("stageLabel").objectReferenceValue = stage;
            hudData.ApplyModifiedPropertiesWithoutUndo();

            var canvas = (RectTransform)layout.transform;
            RectTransform[] backdrop = new RectTransform[4];
            string[] sides = { "left", "right", "bottom", "top" };
            for (int i = 0; i < sides.Length; i++)
            {
                var curtain = FigmaImage(canvas, "Arcade Backdrop " + sides[i]);
                curtain.color = ArcadeInk;
                backdrop[i] = curtain.rectTransform;
            }

            sidebar.SetAsLastSibling();
            SetArray(layoutData.FindProperty("arcadeBackdrop"), backdrop);
            layoutData.FindProperty("leftPanel").objectReferenceValue = null;
            layoutData.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(oldStats.gameObject);

            ApplyCompactCombatHud(scene, layoutData);
        }

        private static void ApplyCompactCombatHud(Scene scene, SerializedObject layoutData)
        {
            var hud = FindComponent<PrototypeHud>(scene);
            var hudData = new SerializedObject(hud);
            var stripProperty = hudData.FindProperty("compactBossStrip");
            var host = (RectTransform)layoutData.FindProperty("rightPanel").objectReferenceValue;
            host.sizeDelta = new Vector2(304f, GameManager.ReferenceHeight);
            host.GetComponent<VerticalLayoutGroup>().enabled = false;
            host.GetComponent<Image>().enabled = false;
            foreach (string child in new[] { "Figma Window Frame", "Arcade Title", "Level Heading", "High Score",
                "Skills Heading", "Upgrades Heading" })
            {
                var obsolete = host.Find(child);
                if (obsolete != null)
                    obsolete.gameObject.SetActive(false);
            }
            foreach (Transform child in host)
            {
                if (child.name == "Divider")
                    child.gameObject.SetActive(false);
            }

            var background = FigmaImage(host, "Minimal Sidebar");
            background.sprite = null;
            background.type = Image.Type.Simple;
            background.color = ArcadeInk;
            var sidebar = background.rectTransform;
            sidebar.anchorMin = sidebar.anchorMax = sidebar.pivot = Vector2.up;
            sidebar.anchoredPosition = Vector2.zero;
            sidebar.sizeDelta = new Vector2(232f, 318f);
            var stack = sidebar.GetComponent<VerticalLayoutGroup>();
            if (stack == null)
                stack = sidebar.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.padding = new RectOffset(14, 14, 14, 14);
            stack.spacing = 4f;
            stack.childControlWidth = stack.childControlHeight = stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            var frame = FigmaImage(sidebar, "Border");
            ApplySprite(frame, SpriteAt("Panels/ui_frame_dialogue"), Image.Type.Sliced);
            frame.fillCenter = false;
            frame.pixelsPerUnitMultiplier = 2f;
            Stretch(frame.rectTransform);
            var borderLayout = frame.GetComponent<LayoutElement>();
            if (borderLayout == null)
                borderLayout = frame.gameObject.AddComponent<LayoutElement>();
            borderLayout.ignoreLayout = true;
            frame.transform.SetAsFirstSibling();
            ApplyArcadeFrame(layoutData, host);

            var stage = ArcadeLabel(hudData, "stageLabel");
            MinimalRow(sidebar, stage, 26f, 15f, ArcadeGold);
            stage.text = "STAGE 01 — WAVE 1/8";
            var score = ArcadeLabel(hudData, "scoreLabel");
            MinimalRow(sidebar, score, 49f, 16f, ArcadePaper);
            score.richText = true;
            score.text = "<size=13>SCORE</size>\n<size=30>00000000</size>";

            var game = new SerializedObject(FindComponent<GameManager>(scene));
            var lives = ArcadeLabel(game, "livesText");
            MinimalRow(sidebar, lives, 24f, 15f, ArcadePaper);
            lives.text = "LIVES";
            var fullHeart = SpriteAt("IconsAndBanners/ui_icon_life_full");
            var hearts = new Image[game.FindProperty("initialLives").intValue];
            for (int i = 0; i < hearts.Length; i++)
            {
                string name = i == 0 ? "Figma Stat Icon" : $"Heart {i + 1}";
                AddIcon(lives.rectTransform, name, fullHeart, Vector2.zero, 15f);
                var heart = (RectTransform)lives.transform.Find(name);
                heart.anchorMin = heart.anchorMax = new Vector2(0f, 0.5f);
                heart.anchoredPosition = new Vector2(75f + i * 18f, 0f);
                hearts[i] = heart.GetComponent<Image>();
            }
            hudData.FindProperty("minimalLivesLabel").objectReferenceValue = lives;
            SetArray(hudData.FindProperty("lifeIcons"), hearts);

            var spColor = new Color32(48, 225, 185, 255);
            var spLabel = ArcadeLabel(hudData, "spLabel");
            MinimalRow(sidebar, spLabel, 20f, 15f, spColor);
            var spFill = (Image)hudData.FindProperty("spFill").objectReferenceValue;
            var track = (RectTransform)spFill.transform.parent;
            var meter = (RectTransform)track.parent;
            meter.SetParent(sidebar, false);
            CompactRow(meter, 6f);
            Stretch(track);
            track.localScale = Vector3.one;
            var trackImage = track.GetComponent<Image>();
            trackImage.sprite = null;
            trackImage.type = Image.Type.Simple;
            trackImage.color = new Color32(72, 74, 119, 255);
            track.Find("Figma Meter Frame").gameObject.SetActive(false);
            spFill.sprite = null;
            spFill.type = Image.Type.Simple;
            spFill.color = spColor;
            Stretch(spFill.rectTransform);
            spFill.rectTransform.anchorMax = Vector2.up;

            var labels = hudData.FindProperty("skillLabels");
            var names = new[] { "Chrono", "Nova", "Grace" };
            var keys = new[] { "C", "X", "V" };
            var exampleCosts = new[] { 35, 50, 45 };
            for (int i = 0; i < labels.arraySize; i++)
            {
                var label = (TMP_Text)labels.GetArrayElementAtIndex(i).objectReferenceValue;
                var row = (RectTransform)label.transform.parent;
                row.SetParent(sidebar, false);
                CompactRow(row, 31f);
                row.GetComponent<Image>().enabled = false;
                var accent = row.Find("Accent").GetComponent<Image>();
                accent.enabled = false;
                var icon = (RectTransform)row.Find("Figma Skill Icon");
                icon.anchoredPosition = new Vector2(11f, 0f);
                icon.sizeDelta = Vector2.one * 22f;
                label.rectTransform.offsetMin = new Vector2(30f, 0f);
                label.rectTransform.offsetMax = Vector2.zero;
                StyleMinimalText(label, 15f, accent.color);
                label.richText = true;
                label.text = $"{names[i]}<pos=82>{keys[i]}<pos=111>{exampleCosts[i]} SP";
            }

            var bottom = FigmaImage(sidebar, "Graze and Multiplier");
            bottom.enabled = false;
            CompactRow(bottom.rectTransform, 27f);
            var graze = ArcadeLabel(game, "grazeText");
            graze.rectTransform.SetParent(bottom.rectTransform, false);
            Stretch(graze.rectTransform);
            graze.rectTransform.offsetMax = new Vector2(-58f, 0f);
            graze.fontStyle |= FontStyles.UpperCase;
            StyleMinimalText(graze, 15f, ArcadePaper);
            graze.transform.Find("Figma Stat Icon").gameObject.SetActive(false);
            var multiplier = ArcadeLabel(hudData, "multiplierLabel");
            multiplier.rectTransform.SetParent(bottom.rectTransform, false);
            Stretch(multiplier.rectTransform);
            multiplier.rectTransform.offsetMin = new Vector2(146f, 0f);
            StyleMinimalText(multiplier, 15f, ArcadeGold);
            multiplier.alignment = TextAlignmentOptions.MidlineRight;
            ((TMP_Text)hudData.FindProperty("levelsLabel").objectReferenceValue).gameObject.SetActive(false);

            if (stripProperty.objectReferenceValue == null)
            {
                stripProperty.objectReferenceValue = BuildCompactBossStrip(hudData, (RectTransform)hud.transform);
                var strip = (RectTransform)stripProperty.objectReferenceValue;
                ApplySprite(strip.GetComponent<Image>(), SpriteAt("Panels/ui_panel_dialogue_bg"), Image.Type.Simple);
                ((TMP_Text)hudData.FindProperty("spellBanner").objectReferenceValue).color = new Color32(168, 132, 243, 255);
                PolishArcadeDialogue(FindComponent<DialoguePresenter>(scene));
            }
            hudData.ApplyModifiedPropertiesWithoutUndo();
            ApplyGeneratedUiSkin(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the compact Stage 1 HUD.");
        }

        private static void MinimalRow(RectTransform parent, TMP_Text label, float height, float size, Color color)
        {
            label.rectTransform.SetParent(parent, false);
            StyleMinimalText(label, size, color);
            CompactRow(label.rectTransform, height);
        }

        private static void StyleMinimalText(TMP_Text label, float size, Color color)
        {
            label.enableAutoSizing = false;
            label.fontSize = size;
            label.margin = Vector4.zero;
            label.color = color;
        }

        private static void ApplyArcadeFrame(SerializedObject layout, RectTransform sidebar)
        {
            var canvas = (RectTransform)sidebar.parent;
            canvas.GetComponent<Canvas>().pixelPerfect = true;
            foreach (string side in new[] { "left", "right", "bottom", "top" })
            {
                canvas.Find("Arcade Backdrop " + side).GetComponent<Image>().color = ArcadeInk;
                var oldEdge = canvas.Find("Playfield Edge " + side);
                if (oldEdge != null)
                    Object.DestroyImmediate(oldEdge.gameObject);
            }

            var frame = FigmaImage(canvas, "Figma Playfield Frame");
            ApplySprite(frame, SpriteAt("Panels/ui_frame_dialogue"), Image.Type.Sliced);
            frame.fillCenter = false;
            frame.pixelsPerUnitMultiplier = 2f;
            layout.FindProperty("arcadeFrame").objectReferenceValue = frame.rectTransform;
            layout.ApplyModifiedPropertiesWithoutUndo();
            sidebar.SetAsLastSibling();
        }

        private static void PolishArcadeDialogue(DialoguePresenter presenter)
        {
            var data = new SerializedObject(presenter);
            var panel = (GameObject)data.FindProperty("panel").objectReferenceValue;
            var rect = (RectTransform)panel.transform;
            panel.GetComponent<Image>().enabled = false;

            var left = (Image)data.FindProperty("leftPortrait").objectReferenceValue;
            var right = (Image)data.FindProperty("rightPortrait").objectReferenceValue;
            PlaceDialoguePortrait(rect, left, -81f, 0);
            PlaceDialoguePortrait(rect, right, 81f, 1);

            // The opaque surface covers the lower edge of both portraits before drawing the text.
            var surface = FigmaImage(rect, "Figma Dialogue Surface");
            ApplySprite(surface, SpriteAt("Panels/ui_panel_dialogue_bg"), Image.Type.Simple);
            Stretch(surface.rectTransform);
            surface.transform.SetSiblingIndex(2);
            rect.Find("Figma Dialogue Frame").SetSiblingIndex(3);

            var speaker = ArcadeLabel(data, "speaker");
            var nameplate = (RectTransform)rect.Find("Figma Speaker Nameplate");
            nameplate.anchoredPosition = new Vector2(-78f, 54f);
            nameplate.sizeDelta = new Vector2(144f, 23f);
            speaker.rectTransform.anchoredPosition = nameplate.anchoredPosition;
            speaker.rectTransform.sizeDelta = new Vector2(128f, 23f);
            speaker.fontSize = 16f;
            speaker.color = ArcadeGold;

            var body = (TMP_Text)data.FindProperty("body").objectReferenceValue;
            body.rectTransform.anchoredPosition = new Vector2(0f, -1f);
            body.rectTransform.sizeDelta = new Vector2(296f, 78f);
            body.alignment = TextAlignmentOptions.TopLeft;
            body.textWrappingMode = TextWrappingModes.Normal;
            body.fontSize = 16f;
            body.color = ArcadePaper;
        }

        private static void PlaceDialoguePortrait(RectTransform panel, Image portrait, float x, int order)
        {
            var slot = (RectTransform)portrait.transform.parent;
            PlaceFieldHeader(slot, panel, 151f, new Vector2(152f, 204f));
            slot.anchoredPosition = new Vector2(x, 151f);
            slot.GetComponent<Image>().enabled = false;
            slot.SetSiblingIndex(order);
            portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = Vector2.one * 0.5f;
            portrait.rectTransform.pivot = Vector2.one * 0.5f;
            portrait.rectTransform.anchoredPosition = Vector2.zero;
            portrait.rectTransform.sizeDelta = slot.sizeDelta;
            portrait.preserveAspect = true;
        }

        private static RectTransform BuildCompactBossStrip(SerializedObject hudData, RectTransform field)
        {
            var strip = Panel(field, "Compact Boss Strip", new Vector2(0f, 295f),
                new Vector2(346f, 40f), new Color32(26, 25, 50, 219)).rectTransform;
            strip.GetComponent<Image>().raycastTarget = false;
            var boss = ArcadeLabel(hudData, "bossLabel");
            PlaceFieldHeader(boss.rectTransform, strip, 10f, new Vector2(330f, 15f));
            boss.enableAutoSizing = false;
            boss.fontSize = 13f;
            boss.color = ArcadeGold;
            var meter = (RectTransform)((Image)hudData.FindProperty("bossFill").objectReferenceValue).transform.parent;
            PlaceFieldHeader(meter, strip, -8f, new Vector2(224f, 13.44f));
            meter.anchoredPosition = new Vector2(-69f, -8f);
            meter.localScale = Vector3.one * 0.85f;
            var attack = ArcadeLabel(hudData, "spellBanner");
            PlaceFieldHeader(attack.rectTransform, strip, -7f, new Vector2(132f, 22f));
            attack.rectTransform.anchoredPosition = new Vector2(99f, -7f);
            attack.enableAutoSizing = true;
            attack.fontSizeMin = 8f;
            attack.fontSizeMax = 12f;
            attack.alignment = TextAlignmentOptions.MidlineRight;
            attack.color = new Color32(207, 159, 237, 255);

            strip.gameObject.SetActive(false);
            return strip;
        }

        private static void CompactRow(RectTransform row, float height)
        {
            row.SetAsLastSibling();
            var size = row.GetComponent<LayoutElement>();
            if (size == null)
                size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
        }

        private static void MovePlayfieldHeading(SerializedObject hud, RectTransform field)
        {
            var boss = ArcadeLabel(hud, "bossLabel");
            var spell = ArcadeLabel(hud, "spellBanner");
            var meter = (RectTransform)((Image)hud.FindProperty("bossFill").objectReferenceValue).transform.parent;
            PlaceFieldHeader(meter, field, 308f, new Vector2(224f, 13.44f));
            PlaceFieldHeader(boss.rectTransform, field, 278f, new Vector2(328f, 43f));
            PlaceFieldHeader(spell.rectTransform, field, 238f, new Vector2(328f, 32f));
            boss.fontSize = 12f;
            spell.fontSize = 12f;
            boss.alignment = spell.alignment = TextAlignmentOptions.Center;
        }

        private static void PlaceFieldHeader(RectTransform item, RectTransform field, float y, Vector2 size)
        {
            item.SetParent(field, false);
            item.anchorMin = item.anchorMax = item.pivot = Vector2.one * 0.5f;
            item.anchoredPosition = new Vector2(0f, y);
            item.sizeDelta = size;
        }

        private static TMP_Text ArcadeLabel(SerializedObject owner, string field)
        {
            var label = (TMP_Text)owner.FindProperty(field).objectReferenceValue;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        private static TMP_Text CreateArcadeText(RectTransform parent, TMP_FontAsset font, string name,
            string value, float size, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            return text;
        }

        private static void AddArcadeRow(RectTransform sidebar, RectTransform row, float height)
        {
            row.SetParent(sidebar, false);
            row.localScale = Vector3.one;
            row.SetAsLastSibling();
            var size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
        }

        private static void SetLeadingIcon(TMP_Text label, string iconName, float textInset)
        {
            var icon = (RectTransform)label.transform.Find(iconName);
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(17f, 0f);
            label.margin = new Vector4(textInset, 0f, 0f, 0f);
        }

        private static void SkinArcadeSkill(RectTransform card, TMP_Text label, Color accent)
        {
            var icon = (RectTransform)card.Find("Figma Skill Icon");
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.anchoredPosition = new Vector2(26f, 0f);
            var stripe = (RectTransform)card.Find("Accent");
            stripe.anchorMin = Vector2.zero;
            stripe.anchorMax = Vector2.up;
            stripe.offsetMin = Vector2.zero;
            stripe.offsetMax = new Vector2(3f, 0f);
            stripe.GetComponent<Image>().color = accent;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(52f, 0f);
            label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = 15f;
        }
    }
}
