using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Cue = CrownOfFeathers.Danmaku.StageAudioSettings.Cue;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-120)]
    internal sealed class PauseMenuView : MonoBehaviour
    {
        private enum Page { Pause, Settings, Confirm }

        private static readonly Color Ink = new Color32(46, 34, 47, 255);
        private static readonly Color Line = new Color32(98, 85, 101, 255);
        private static readonly Color Surface = new Color32(62, 53, 70, 255);
        private static readonly Color Teal = new Color32(48, 225, 185, 255);

        private readonly RectTransform[] pages = new RectTransform[3];
        private readonly Selectable[][] choices = new Selectable[3][];
        private readonly Slider[] sliders = new Slider[3];
        private readonly TMP_Text[] values = new TMP_Text[3];
        private GameManager game;
        private EventSystem events;
        private TMP_FontAsset ui, display, numbers;
        private Canvas canvas;
        private CanvasGroup fade;
        private RectTransform window, selection;
        private TMP_Text heading, question;
        private GameObject previousSelection, shownSelection;
        private Page page;
        private bool eventSystemWasActive, navigationWasEnabled, retry, departing;

        internal static void Install(GameManager manager, StageResultsView results)
        {
            var shared = results != null ? results.SharedEventSystem : null;
            if (shared == null)
                shared = FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            var host = new GameObject("Pause Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster), typeof(CanvasGroup));
            SceneManager.MoveGameObjectToScene(host, manager.gameObject.scene);
            host.AddComponent<PauseMenuView>().Initialize(manager, shared, results != null ? results.RoyalEmblem : null);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (!departing && keyboard != null)
            {
                if (keyboard.escapeKey.wasPressedThisFrame)
                    Escape();
                else if (game.IsPaused)
                    Navigate(keyboard);
            }

            float target = game.IsPaused && !departing ? 1f : 0f;
            fade.alpha = Mathf.MoveTowards(fade.alpha, target, Time.unscaledDeltaTime / .16f);
            window.anchoredPosition = Vector2.down * (8f * (1f - fade.alpha));
            canvas.enabled = target > 0f || fade.alpha > 0f;
            if (game.IsPaused && !departing)
                UpdateSelection();
        }

        private void Escape()
        {
            if (game.IsPaused)
            {
                if (page == Page.Pause)
                {
                    StageAudioManager.Play(Cue.DialogueConfirm);
                    Resume();
                }
                else
                    Show(Page.Pause);
                return;
            }

            if (events == null || !game.SetPaused(true)) return;
            eventSystemWasActive = events.gameObject.activeSelf;
            navigationWasEnabled = events.sendNavigationEvents;
            previousSelection = events.currentSelectedGameObject;
            events.gameObject.SetActive(true);
            events.sendNavigationEvents = false; // The Input System module still handles pointer events.
            canvas.enabled = true;
            fade.blocksRaycasts = fade.interactable = true;
            Show(Page.Pause);
            StageAudioManager.Play(Cue.MenuNavigation);
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && game != null && !departing && !game.IsPaused)
                Escape();
        }
#endif

        private void Navigate(Keyboard keyboard)
        {
            var row = choices[(int)page];
            var selected = events.currentSelectedGameObject;
            int index = System.Array.FindIndex(row, item => item.gameObject == selected);
            if (index < 0)
            {
                events.SetSelectedGameObject(row[0].gameObject);
                return;
            }

            int vertical = (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame ? 1 : 0) -
                (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame ? 1 : 0);
            if (vertical != 0)
            {
                events.SetSelectedGameObject(row[(index + vertical + row.Length) % row.Length].gameObject);
                return;
            }
            if (row[index] is Slider slider)
            {
                int horizontal = (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame ? 1 : 0) -
                    (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame ? 1 : 0);
                if (horizontal != 0)
                    slider.value = Mathf.Clamp(slider.value + horizontal * 5f, slider.minValue, slider.maxValue);
            }
            else if (row[index] is Button button &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.zKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                button.onClick.Invoke();
        }

        private void Show(Page next)
        {
            if (page == Page.Settings && next != Page.Settings)
                PlayerPrefs.Save();
            page = next;
            for (int i = 0; i < pages.Length; i++)
                pages[i].gameObject.SetActive(i == (int)page);
            heading.text = page == Page.Settings ? "SETTINGS" : page == Page.Confirm ? "CONFIRM" : "PAUSED";
            if (page == Page.Settings)
            {
                Vector3 volume = StageAudioManager.Volumes;
                for (int i = 0; i < sliders.Length; i++)
                {
                    sliders[i].SetValueWithoutNotify(Mathf.RoundToInt(volume[i] * 100f));
                    values[i].text = $"{sliders[i].value:0}%";
                }
            }
            var row = choices[(int)page];
            events.SetSelectedGameObject(row[page == Page.Confirm ? row.Length - 1 : 0].gameObject);
            shownSelection = null;
        }

        private void UpdateSelection()
        {
            var current = events.currentSelectedGameObject;
            if (current == shownSelection || current == null) return;
            if (shownSelection != null)
                StageAudioManager.Play(Cue.MenuNavigation);
            shownSelection = current;
            var rect = (RectTransform)current.transform;
            selection.SetParent(rect, false);
            selection.anchorMin = selection.anchorMax = new Vector2(0f, .5f);
            selection.anchoredPosition = new Vector2(5f, 0f);
            selection.SetAsLastSibling();
        }

        private void Resume() => ReleaseInput();

        private void OnDisable()
        {
            if (game == null || !game.IsPaused) return;
            if (page == Page.Settings)
                PlayerPrefs.Save();
            ReleaseInput();
        }

        private void Confirm(bool isRetry)
        {
            retry = isRetry;
            question.text = retry ? "Restart this stage from its entry checkpoint?" : "End this run and return to Main Menu?";
            Show(Page.Confirm);
        }

        private void Depart()
        {
            if (departing) return;
            departing = true;
            ReleaseInput();
            if (retry)
                game.RetryRun();
            else
                game.ReturnToMenu();
        }

        private void ReleaseInput()
        {
            fade.blocksRaycasts = fade.interactable = false;
            if (events != null)
            {
                events.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
                events.sendNavigationEvents = navigationWasEnabled;
                if (!eventSystemWasActive)
                    events.gameObject.SetActive(false);
            }
            game.SetPaused(false);
        }

        private void Initialize(GameManager manager, EventSystem shared, Sprite crown)
        {
            game = manager;
            events = shared;
            ui = LoadFont(StageOneTypography.UiFontName);
            display = LoadFont(StageOneTypography.DisplayFontName);
            numbers = LoadFont(StageOneTypography.NumberFontName);
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            canvas.pixelPerfect = true;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            fade = GetComponent<CanvasGroup>();
            fade.alpha = 0f;
            fade.blocksRaycasts = fade.interactable = false;

            var dim = Art((RectTransform)transform, "Backdrop", Vector2.zero, Vector2.zero, new Color32(20, 24, 46, 180));
            dim.rectTransform.anchorMin = Vector2.zero;
            dim.rectTransform.anchorMax = Vector2.one;
            dim.raycastTarget = true;
            window = Art((RectTransform)transform, "Pause Panel", new Vector2(426, 338), Vector2.zero, Line).rectTransform;
            Art(window, "Panel Interior", new Vector2(422, 334), Vector2.zero, Ink);
            Art(window, "Gold Rule", new Vector2(322, 1), new Vector2(0, 70), StageOneTypography.Gold);
            if (crown != null)
            {
                var emblem = Art(window, "Royal Crest", new Vector2(27, 20), new Vector2(0, 140), StageOneTypography.Gold);
                emblem.sprite = crown;
                emblem.preserveAspect = true;
            }
            heading = Label(window, "PAUSED", display, 26, new Vector2(340, 40), new Vector2(0, 101));
            heading.color = StageOneTypography.Gold;

            for (int i = 0; i < pages.Length; i++)
                pages[i] = Box(window, ((Page)i).ToString(), new Vector2(360, 230), new Vector2(0, -48));
            choices[0] = new Selectable[]
            {
                MakeButton(pages[0], "RESUME", 78, Resume),
                MakeButton(pages[0], "SETTINGS", 28, () => Show(Page.Settings)),
                MakeButton(pages[0], "RETRY STAGE", -22, () => Confirm(true)),
                MakeButton(pages[0], "MAIN MENU", -72, () => Confirm(false))
            };
            string[] captions = { "MASTER VOLUME", "BGM VOLUME", "SFX VOLUME" };
            choices[1] = new Selectable[4];
            for (int i = 0; i < captions.Length; i++)
                choices[1][i] = sliders[i] = MakeSlider(pages[1], captions[i], i, 78 - i * 52);
            choices[1][3] = MakeButton(pages[1], "BACK", -78, () => Show(Page.Pause));
            question = Label(pages[2], "", ui, 20, new Vector2(320, 68), new Vector2(0, 55));
            question.textWrappingMode = TextWrappingModes.Normal;
            choices[2] = new Selectable[]
            {
                MakeButton(pages[2], "CONFIRM", -20, Depart),
                MakeButton(pages[2], "CANCEL", -70, () => Show(Page.Pause))
            };
            selection = Art(window, "Selection", new Vector2(3, 20), Vector2.zero, StageOneTypography.Gold).rectTransform;
            canvas.enabled = false;
        }

        private Button MakeButton(RectTransform parent, string title, float y, UnityEngine.Events.UnityAction action)
        {
            var image = Art(parent, title, new Vector2(290, 37), new Vector2(0, y), Surface);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Label(image.rectTransform, title, ui, 21, new Vector2(266, 34), Vector2.zero);
            button.onClick.AddListener(() =>
            {
                if (!game.IsPaused || departing) return;
                StageAudioManager.Play(Cue.DialogueConfirm);
                action();
            });
            HookPointer(button);
            return button;
        }

        private Slider MakeSlider(RectTransform parent, string title, int channel, float y)
        {
            var row = Box(parent, title, new Vector2(310, 49), new Vector2(0, y));
            Label(row, title, ui, 17, new Vector2(200, 20), new Vector2(-46, 11)).alignment = TextAlignmentOptions.MidlineLeft;
            values[channel] = Label(row, "100%", numbers, 15, new Vector2(70, 22), new Vector2(109, 11));
            values[channel].color = Teal;
            var track = Art(row, "Track", new Vector2(276, 10), new Vector2(0, -11), Surface);
            track.raycastTarget = true;
            var fill = Art(track.rectTransform, "Level", Vector2.zero, Vector2.zero, Teal);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            var handle = Art(track.rectTransform, "Handle", new Vector2(10, 16), Vector2.zero, StageOneTypography.Gold);
            handle.raycastTarget = true;
            var slider = row.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.onValueChanged.AddListener(value =>
            {
                StageAudioManager.SetVolume(channel, value / 100f);
                values[channel].text = $"{value:0}%";
            });
            HookPointer(slider);
            return slider;
        }

        private void HookPointer(Selectable item)
        {
            var trigger = item.gameObject.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ =>
            {
                if (game.IsPaused && !departing)
                    events.SetSelectedGameObject(item.gameObject);
            });
            trigger.triggers.Add(entry);
        }

        private static TMP_FontAsset LoadFont(string name) =>
            Resources.Load<TMP_FontAsset>("Fonts & Materials/" + name) ?? TMP_Settings.defaultFontAsset;

        private static Image Art(RectTransform parent, string name, Vector2 size, Vector2 position, Color color)
        {
            var item = Box(parent, name, size, position).gameObject.AddComponent<Image>();
            item.color = color;
            item.raycastTarget = false;
            return item;
        }

        private static TMP_Text Label(RectTransform parent, string copy, TMP_FontAsset font, float size, Vector2 dimensions, Vector2 position)
        {
            var label = Box(parent, "Text", dimensions, position).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.fontSize = size;
            label.text = copy;
            label.alignment = TextAlignmentOptions.Center;
            label.color = StageOneTypography.Paper;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        private static RectTransform Box(RectTransform parent, string name, Vector2 size, Vector2 position)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }
    }
}
