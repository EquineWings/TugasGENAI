using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string MenuArt = Root + "/Art/MainMenuGenerated/";

        [MenuItem("Danmaku/Apply Main Menu Art")]
        public static void ApplyMainMenuArt()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var landscape = ImportMenuSprite("FrozenWesternKingdom", 2048, false);
            var feather = ImportMenuSprite("RoyalFeather", 128, true);
            var display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StageFonts + "/" + StageOneTypography.DisplayFontName + ".asset");
            var ui = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(StageFonts + "/" + StageOneTypography.UiFontName + ".asset");
            if (display == null || ui == null)
                throw new InvalidOperationException("The approved Stage One font assets are missing.");

            var scene = EditorSceneManager.OpenScene(MenuPath);
            EnsureMenuCamera(scene);
            var camera = FindComponent<Camera>(scene);
            camera.backgroundColor = new Color32(23, 18, 43, 255);
            var controller = FindComponent<MainMenuController>(scene);
            var fields = new SerializedObject(controller);
            var options = ((GameObject)fields.FindProperty("options").objectReferenceValue).GetComponent<RectTransform>();
            var controls = ((GameObject)fields.FindProperty("controls").objectReferenceValue).GetComponent<RectTransform>();
            var canvas = options.GetComponentInParent<Canvas>();
            canvas.pixelPerfect = true;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)canvas.transform;
            root.Find("Illustration Frame").gameObject.SetActive(false);
            var backdrop = root.Find("Background").GetComponent<Image>();
            backdrop.color = Color.white;
            backdrop.sprite = landscape;
            backdrop.raycastTarget = false;
            if (!backdrop.TryGetComponent(out AspectRatioFitter cover))
                cover = backdrop.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cover.aspectRatio = landscape.rect.width / landscape.rect.height;

            var weather = FigmaImage(root, "Winter Atmosphere");
            weather.enabled = false;
            Stretch(weather.rectTransform);
            weather.transform.SetSiblingIndex(backdrop.transform.GetSiblingIndex() + 1);
            var snow = new Image[24];
            var flake = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedUiPath + "/score_accent.png");
            for (int i = 0; i < snow.Length; i++)
            {
                var fleck = FigmaImage(weather.rectTransform, $"Snow {i + 1:00}");
                float size = i % 7 == 0 ? 3f : 2f;
                fleck.rectTransform.sizeDelta = Vector2.one * size;
                fleck.sprite = flake;
                fleck.color = new Color(.75f, .89f, 1f, .22f + (i % 4) * .06f);
                snow[i] = fleck;
            }
            var drifting = FigmaImage(weather.rectTransform, "Drifting Feather");
            drifting.sprite = feather;
            drifting.preserveAspect = true;
            drifting.rectTransform.sizeDelta = new Vector2(38f, 28f);
            drifting.enabled = false;

            MenuRegion(options, .0875f, new Vector2(525f, 516f));
            options.GetComponent<Image>().enabled = false;
            var title = MenuType(options, "Title", display, 66f, 0f, 116f, 520f, 152f,
                "<size=50>CROWN OF</size>\nFEATHERS", new Color32(242, 211, 171, 255));
            title.characterSpacing = 5f;
            title.lineSpacing = -9f;
            var subtitle = MenuType(options, "Subtitle", ui, 22f, 2f, 10f, 505f, 35f,
                "THE UNSEASONAL FROST", StageOneTypography.Paper);
            subtitle.characterSpacing = 11f;
            var crown = FigmaImage(options, "Royal Crest");
            crown.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedUiPath + "/royal_crown.png");
            crown.preserveAspect = true;
            PlaceMenu(crown.rectTransform, 2f, 222f, 31f, 22f);
            MenuRule(options, 46f, 222f, 145f);

            string[] fieldsForButtons = { "startButton", "controlsButton", "quitButton" };
            string[] labels = { "START GAME", "CONTROLS", "QUIT" };
            for (int i = 0; i < fieldsForButtons.Length; i++)
                StyleMenuChoice((Button)fields.FindProperty(fieldsForButtons[i]).objectReferenceValue,
                    feather, ui, labels[i], 30f, -61f - i * 51f);

            MenuRegion(controls, .071f, new Vector2(514f, 496f));
            var surface = controls.GetComponent<Image>();
            surface.color = new Color32(46, 34, 47, 245);
            surface.raycastTarget = false;
            var frame = FigmaImage(controls, "Controls Frame");
            frame.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GeneratedUiPath + "/hud_frame.png");
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.transform.SetAsFirstSibling();
            Stretch(frame.rectTransform);
            var heading = MenuType(controls, "Heading", display, 33f, 34f, 197f, 445f, 47f,
                "CONTROLS", StageOneTypography.Gold);
            heading.characterSpacing = 5f;
            MenuRule(controls, 35f, 163f, 443f);
            var keys = MenuType(controls, "Bindings", ui, 20f, 35f, -9f, 445f, 300f,
                string.Empty, StageOneTypography.Paper);
            keys.alignment = TextAlignmentOptions.TopLeft;
            keys.lineSpacing = 5f;
            StyleMenuChoice((Button)fields.FindProperty("backButton").objectReferenceValue,
                feather, ui, "BACK", 55f, -209f);
            Assign(controller, ("bindings", keys));

            if (!canvas.TryGetComponent(out MainMenuAtmosphere atmosphere))
                atmosphere = canvas.gameObject.AddComponent<MainMenuAtmosphere>();
            Assign(atmosphere, ("weather", weather.rectTransform), ("feather", drifting),
                ("options", MenuFade(options)), ("controls", MenuFade(controls)));
            var weatherFields = new SerializedObject(atmosphere);
            var flakes = weatherFields.FindProperty("snow");
            flakes.arraySize = snow.Length;
            for (int i = 0; i < snow.Length; i++)
                flakes.GetArrayElementAtIndex(i).objectReferenceValue = snow[i];
            weatherFields.ApplyModifiedPropertiesWithoutUndo();
            BindMainMenuTransitions(controller, atmosphere, options, controls, root);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Main Menu art.");
        }

        [MenuItem("Danmaku/Apply Main Menu Transitions")]
        public static void ApplyMainMenuTransitions()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.OpenScene(MenuPath);
            var menu = FindComponent<MainMenuController>(scene);
            var atmosphere = FindComponent<MainMenuAtmosphere>(scene);
            var fields = new SerializedObject(menu);
            var options = (GameObject)fields.FindProperty("options").objectReferenceValue;
            var controls = (GameObject)fields.FindProperty("controls").objectReferenceValue;
            BindMainMenuTransitions(menu, atmosphere, (RectTransform)options.transform,
                (RectTransform)controls.transform, (RectTransform)atmosphere.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Main Menu transitions.");
        }

        private static void BindMainMenuTransitions(MainMenuController menu, MainMenuAtmosphere atmosphere,
            RectTransform options, RectTransform controls, RectTransform root)
        {
            controls.SetAsLastSibling();
            var curtain = FigmaImage(root, "Scene Fade");
            curtain.color = Color.black;
            curtain.enabled = false;
            curtain.raycastTarget = false;
            Stretch(curtain.rectTransform);
            curtain.transform.SetAsLastSibling();
            Assign(atmosphere, ("title", MenuFade((RectTransform)options.Find("Title"))),
                ("subtitle", MenuFade((RectTransform)options.Find("Subtitle"))), ("fadeCurtain", curtain));
            Assign(menu, ("presentation", atmosphere));
        }

        private static Sprite ImportMenuSprite(string name, int size, bool transparency)
        {
            string path = MenuArt + name + ".png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new InvalidOperationException("Missing generated menu image " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = size;
            importer.alphaIsTransparency = transparency;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void StyleMenuChoice(Button button, Sprite feather, TMP_FontAsset font, string text, float x, float y)
        {
            PlaceMenu((RectTransform)button.transform, x, y, 276f, 43f);
            button.transition = Selectable.Transition.None;
            var hitSurface = button.GetComponent<Image>();
            hitSurface.color = Color.clear;
            hitSurface.raycastTarget = true;
            var label = MenuType((RectTransform)button.transform, "Label", font, 24f, 0f, 0f, 276f, 43f,
                text, StageOneTypography.Paper);
            label.characterSpacing = 7f;
            var marker = FigmaImage((RectTransform)button.transform, "Selection Feather");
            marker.sprite = feather;
            marker.preserveAspect = true;
            PlaceMenu(marker.rectTransform, -18f, 0f, 24f, 20f);
            marker.rectTransform.pivot = new Vector2(1f, .5f);
            marker.enabled = false;
            if (!button.TryGetComponent(out MainMenuChoice view))
                view = button.gameObject.AddComponent<MainMenuChoice>();
            Assign(view, ("label", label), ("marker", marker));
        }

        private static TMP_Text MenuType(RectTransform parent, string name, TMP_FontAsset font, float size,
            float x, float y, float width, float height, string copy, Color tint)
        {
            var text = ConvertLabel(parent.Find(name).gameObject);
            text.font = font;
            text.fontSharedMaterial = font.material;
            text.text = copy;
            text.fontSize = size;
            text.color = tint;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            PlaceMenu(text.rectTransform, x, y, width, height);
            return text;
        }

        private static CanvasGroup MenuFade(RectTransform root)
        {
            if (!root.TryGetComponent(out CanvasGroup group))
                group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            return group;
        }

        private static void MenuRule(RectTransform root, float x, float y, float width)
        {
            var rule = FigmaImage(root, "Gold Rule");
            rule.color = new Color32(251, 185, 84, 135);
            PlaceMenu(rule.rectTransform, x, y, width, 1f);
        }

        private static void MenuRegion(RectTransform root, float anchor, Vector2 size)
        {
            root.anchorMin = root.anchorMax = new Vector2(anchor, .5f);
            root.pivot = new Vector2(0f, .5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = size;
        }

        private static void PlaceMenu(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, .5f);
            rect.pivot = new Vector2(0f, .5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
