using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        [MenuItem("Danmaku/Apply Stage 1 Results")]
        public static void ApplyStageOneResults()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.OpenScene(StageOnePath);
            var game = FindComponent<GameManager>(scene);
            var data = new SerializedObject(game);
            if (data.FindProperty("finalResults").objectReferenceValue != null)
                return;

            var headingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StageFonts + "/" + StageOneTypography.DisplayFontName + ".asset");
            var copyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StageFonts + "/" + StageOneTypography.UiFontName + ".asset");
            if (headingFont == null || copyFont == null)
                throw new InvalidOperationException("Stage 1 results need the approved TMP font assets.");

            var root = new GameObject("Stage 1 Final Results", typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(StageResultsView));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            canvas.pixelPerfect = true;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var rect = (RectTransform)root.transform;
            var shade = Panel(rect, "Results Dim", Vector2.zero, Vector2.zero, Color.clear);
            Stretch(shade.rectTransform);
            shade.raycastTarget = true;
            var panel = Panel(rect, "Results Panel", Vector2.zero, new Vector2(512f, 420f), new Color32(46, 34, 47, 250));
            var card = panel.rectTransform;
            var frame = FigmaImage(card, "Results Frame");
            ApplySprite(frame, GeneratedUiSprite("hud_frame"), Image.Type.Sliced);
            frame.fillCenter = false;
            Stretch(frame.rectTransform);

            var titleGroup = ResultGroup(card, "Heading Reveal", 105f);
            var emblem = Panel(titleGroup, "Royal Accent", new Vector2(0f, 66f), new Vector2(31f, 24f), Color.white);
            emblem.sprite = GeneratedUiSprite("royal_crown");
            emblem.preserveAspect = true;
            var title = ResultText(titleGroup, headingFont, "Heading", "STAGE CLEAR", 39f, 18f, 434f, 52f);
            title.characterSpacing = 5f;
            var subtitle = ResultText(titleGroup, copyFont, "Subtitle", "THE UNSEASONAL FROST", 15f, -23f, 448f, 24f);
            subtitle.characterSpacing = 8f;

            var scoreGroup = ResultGroup(card, "Score Reveal", 17f);
            var scoreLabel = ResultText(scoreGroup, copyFont, "Score Caption", "FINAL SCORE", 14f, 27f, 410f, 22f);
            scoreLabel.characterSpacing = 9f;
            var score = ResultText(scoreGroup, copyFont, "Final Score", string.Empty, 42f, -7f, 451f, 49f);
            score.fontStyle = FontStyles.Bold;

            var metricGroup = ResultGroup(card, "Statistics Reveal", -58f);
            var metrics = new TMP_Text[3];
            for (int i = 0; i < metrics.Length; i++)
            {
                metrics[i] = ResultText(metricGroup, copyFont, "Statistic " + (i + 1), string.Empty, 16f, 0f, 148f, 54f);
                metrics[i].rectTransform.anchoredPosition = new Vector2((i - 1) * 158f, 0f);
            }
            var divider = Panel(card, "Rule", new Vector2(0f, -104f), new Vector2(416f, 1f),
                new Color32(98, 85, 101, 255));
            divider.raycastTarget = false;
            var retry = ResultButton(card, copyFont, "RETRY", -115f);
            var menu = ResultButton(card, copyFont, "MAIN MENU", 115f);
            var hint = ResultText(card, copyFont, "Shortcut Hint", string.Empty, 13f, -176f, 440f, 25f);
            hint.color = new Color32(155, 171, 178, 255);

            EventSystem eventSystem = null;
            if (!scene.GetRootGameObjects().Any(item => item.GetComponentInChildren<EventSystem>(true) != null))
            {
                var events = new GameObject("Stage Results Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                eventSystem = events.GetComponent<EventSystem>();
                events.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;
                events.SetActive(false);
            }

            var view = root.GetComponent<StageResultsView>();
            Assign(view, ("game", game), ("resultsEventSystem", eventSystem), ("dim", shade), ("emblem", emblem),
                ("heading", title), ("subtitle", subtitle), ("score", score), ("hint", hint),
                ("headingReveal", titleGroup.GetComponent<CanvasGroup>()), ("scoreReveal", scoreGroup.GetComponent<CanvasGroup>()),
                ("metricsReveal", metricGroup.GetComponent<CanvasGroup>()), ("retry", retry), ("menu", menu));
            var bindings = new SerializedObject(view);
            var statSlots = bindings.FindProperty("metrics");
            statSlots.arraySize = metrics.Length;
            for (int i = 0; i < metrics.Length; i++)
                statSlots.GetArrayElementAtIndex(i).objectReferenceValue = metrics[i];
            bindings.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);
            Assign(game, ("finalResults", view));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Stage 1 results scene.");
        }

        private static RectTransform ResultGroup(RectTransform parent, string name, float y)
        {
            var group = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            group.SetParent(parent, false);
            group.anchoredPosition = new Vector2(0f, y);
            return group;
        }

        private static TMP_Text ResultText(RectTransform parent, TMP_FontAsset font, string name, string copy,
            float size, float y, float width, float height)
        {
            var label = CreateArcadeText(parent, font, name, copy, size, StageOneTypography.Paper);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            label.rectTransform.sizeDelta = new Vector2(width, height);
            return label;
        }

        private static Button ResultButton(RectTransform parent, TMP_FontAsset font, string copy, float x)
        {
            var hit = Panel(parent, copy, new Vector2(x, -136f), new Vector2(168f, 43f), Color.clear);
            hit.raycastTarget = true;
            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            var label = ResultText(hit.rectTransform, font, "Label", copy, 19f, 0f, 142f, 43f);
            label.characterSpacing = 6f;
            var feather = Panel(hit.rectTransform, "Selection Feather", new Vector2(-18f, 0f), new Vector2(16f, 16f), Color.white);
            feather.sprite = GeneratedUiSprite("royal_feather");
            feather.preserveAspect = true;
            feather.rectTransform.anchorMin = feather.rectTransform.anchorMax = new Vector2(0f, .5f);
            feather.rectTransform.pivot = new Vector2(1f, .5f);
            feather.rectTransform.anchoredPosition = new Vector2(-18f, 0f);
            feather.enabled = false;
            Assign(hit.gameObject.AddComponent<MainMenuChoice>(), ("label", label), ("marker", feather));
            return button;
        }
    }
}
