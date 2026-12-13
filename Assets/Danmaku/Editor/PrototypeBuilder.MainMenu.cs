using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku.Editor
{
    public static partial class PrototypeBuilder
    {
        private const string MenuPath = Root + "/Scenes/MainMenu.unity";
        private static readonly Color MenuIvory = new Color32(244, 244, 255, 255);
        private static readonly Color MenuGold = new Color32(241, 207, 154, 255);
        private static readonly Color MenuBackground = new Color32(17, 23, 47, 255);

        [MenuItem("Danmaku/Build Main Menu")]
        public static void BuildMainMenu()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) == null
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene)
                : EditorSceneManager.OpenScene(MenuPath);

            if (scene.GetRootGameObjects().Length == 0)
                CreateMainMenu();

            EnsureMenuCamera(scene);
            if (!EditorSceneManager.SaveScene(scene, MenuPath))
                throw new InvalidOperationException("Could not save MainMenu.");

            var otherScenes = EditorBuildSettings.globalScenes.Where(entry =>
                entry.path != MenuPath && entry.path != StageOnePath);
            EditorBuildSettings.globalScenes = new[]
            {
                new EditorBuildSettingsScene(MenuPath, true),
                new EditorBuildSettingsScene(StageOnePath, true)
            }.Concat(otherScenes).ToArray();
            Debug.Log("PASS MainMenu saved and registered before Stage 1.");
        }

        private static void EnsureMenuCamera(Scene scene)
        {
            if (scene.GetRootGameObjects().Any(root => root.GetComponentInChildren<Camera>(true) != null))
                return;

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = MenuBackground;
            camera.cullingMask = 0; // The screen-space overlay draws the menu independently.
            cameraObject.GetComponent<UniversalAdditionalCameraData>().renderType = CameraRenderType.Base;
        }

        private static void CreateMainMenu()
        {
            var controller = new GameObject("Main Menu").AddComponent<MainMenuController>();
            var events = new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().deselectOnBackgroundClick = false;

            var canvas = new GameObject("Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)canvas.transform;
            var backdrop = Panel(root, "Background", Vector2.zero, Vector2.zero, MenuBackground);
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;

            var artFrame = Panel(root, "Illustration Frame", new Vector2(321, 0), new Vector2(460, 566),
                new Color32(36, 49, 81, 255));
            var art = Panel(artFrame.rectTransform, "Character Illustration Slot", Vector2.zero,
                new Vector2(418, 524), MenuIvory);
            art.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "/Sprites/Guardian.png");
            art.preserveAspect = true;
            art.rectTransform.sizeDelta = new Vector2(256, 370);

            var menu = Panel(root, "Options", new Vector2(-270, 0), new Vector2(598, 570), Color.clear);
            MenuLabel(menu.rectTransform, "Title", "Crown of Feathers", 171, 68, 60).fontStyle = FontStyle.Bold;
            MenuLabel(menu.rectTransform, "Subtitle", "The Unseasonal Frost", 106, 40, 26).color = MenuGold;
            var start = MenuButton(menu.rectTransform, "Start Game", 20);
            var openControls = MenuButton(menu.rectTransform, "Controls", -52);
            var quit = MenuButton(menu.rectTransform, "Quit", -124);

            var controls = Panel(root, "Controls Panel", new Vector2(-270, 0), new Vector2(598, 570), Color.clear);
            MenuLabel(controls.rectTransform, "Heading", "Controls", 218, 56, 42).color = MenuGold;
            var bindings = MenuLabel(controls.rectTransform, "Bindings", string.Empty, 5, 348, 22);
            bindings.lineSpacing = 1.18f;
            var back = MenuButton(controls.rectTransform, "Back", -222);
            controls.gameObject.SetActive(false);
            Assign(controller, ("options", menu.gameObject), ("controls", controls.gameObject),
                ("startButton", start), ("controlsButton", openControls), ("quitButton", quit),
                ("backButton", back), ("bindings", bindings));
        }

        private static Text MenuLabel(RectTransform parent, string name, string value, float y, float height, int size) =>
            HudText(parent, name, value, new Vector2(0, y), new Vector2(580, height), size);

        private static Button MenuButton(RectTransform parent, string label, float y)
        {
            var image = Panel(parent, label, new Vector2(0, y), new Vector2(350, 54), Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color32(48, 60, 91, 255);
            colors.highlightedColor = colors.selectedColor = new Color32(90, 106, 150, 255);
            colors.pressedColor = new Color32(64, 79, 118, 255);
            button.colors = colors;
            HudText(image.rectTransform, "Label", label, Vector2.zero, new Vector2(336, 50), 25).color = MenuIvory;
            return button;
        }
    }

    internal sealed class NadiaSpriteImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Danmaku/Sprites/Nadia/", StringComparison.Ordinal))
                return;

            var settings = (TextureImporter)assetImporter;
            settings.textureType = TextureImporterType.Sprite;
            settings.spritePixelsPerUnit = 32;
            settings.filterMode = FilterMode.Point;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.mipmapEnabled = false;
        }
    }
}
