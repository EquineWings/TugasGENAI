using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed class MainMenuController : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        internal const string StageScene = "Stage1Debug";
        private static bool prologueRequested;
        private Button[] menuButtons;
        private bool starting;
        private bool controlsOpen;

        [SerializeField] private GameObject options;
        [SerializeField] private GameObject controls;
        [SerializeField] private Button startButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button backButton;
        [SerializeField] private MaskableGraphic bindings;
        [SerializeField] private MainMenuAtmosphere presentation;

        internal static bool ConsumePrologue()
        {
            bool requested = prologueRequested;
            prologueRequested = false;
            return requested;
        }

        private void Start()
        {
            prologueRequested = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            // The hosting page owns the browser tab.
            quitButton.gameObject.SetActive(false);
            menuButtons = new[] { startButton, controlsButton };
#else
            menuButtons = new[] { startButton, controlsButton, quitButton };
            quitButton.onClick.AddListener(() => { if (CanUseOptions) Quit(); });
#endif
            EventSystem.current.sendNavigationEvents = false;
            startButton.onClick.AddListener(StartGame);
            controlsButton.onClick.AddListener(() => ShowControls(true));
            backButton.onClick.AddListener(() => ShowControls(false));
            string keys = bindings is TMP_Text ? "<pos=205>" : "    ";
            bindings.SetCopy($"Move{keys}WASD / Arrow keys\nFocus{keys}Shift\nShoot{keys}J / Z\n" +
                $"Chrono Veil{keys}{PlayerSkills.BindingLabel(PlayerSkills.Skill.ChronoVeil)}\n" +
                $"Feather Nova{keys}{PlayerSkills.BindingLabel(PlayerSkills.Skill.FeatherNova)}\n" +
                $"Guardian's Grace{keys}{PlayerSkills.BindingLabel(PlayerSkills.Skill.GuardiansGrace)}\n" +
                $"Dialogue{keys}Z / Enter\nChoose upgrade{keys}1 / 2 / 3\nQuick retry{keys}R\nPause / resume{keys}Esc");
            ShowControls(false);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || starting)
                return;

            if (controlsOpen)
            {
                if (keyboard.escapeKey.wasPressedThisFrame || SubmitPressed(keyboard))
                    ShowControls(false);
                return;
            }

            if (!CanUseOptions)
                return;

            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                MoveSelection(-1);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                MoveSelection(1);
            else if (SubmitPressed(keyboard))
                menuButtons[Mathf.Max(0, SelectedIndex())].onClick.Invoke();
        }

        private int SelectedIndex() => System.Array.FindIndex(menuButtons,
            button => button.gameObject == EventSystem.current.currentSelectedGameObject);

        private void MoveSelection(int direction)
        {
            int selected = SelectedIndex();
            int next = selected < 0 ? 0 : (selected + direction + menuButtons.Length) % menuButtons.Length;
            EventSystem.current.SetSelectedGameObject(menuButtons[next].gameObject);
            StageAudioManager.Play(StageAudioSettings.Cue.MenuNavigation);
        }

        private static bool SubmitPressed(Keyboard keyboard) => keyboard.enterKey.wasPressedThisFrame ||
            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame;

        private bool CanUseOptions => !starting && !controlsOpen &&
            (presentation == null || presentation.CanUseOptions);

        private void ShowControls(bool visible)
        {
            if (starting || (visible && !CanUseOptions))
                return;
            if (visible != controlsOpen)
            {
                var pressed = visible ? controlsButton : backButton;
                if (pressed.TryGetComponent(out MainMenuChoice look))
                    look.Confirm();
                StageAudioManager.Play(StageAudioSettings.Cue.DialogueConfirm);
            }
            controlsOpen = visible;
            if (presentation != null)
                presentation.SetControls(visible);
            else
            {
                options.SetActive(!visible);
                controls.SetActive(visible);
            }
            EventSystem.current.SetSelectedGameObject((visible ? backButton : startButton).gameObject);
        }

        private void StartGame()
        {
            if (!CanUseOptions)
                return;
            starting = true;
            StageAudioManager.Play(StageAudioSettings.Cue.DialogueConfirm);
            if (startButton.TryGetComponent(out MainMenuChoice look))
                look.Confirm();
            StartCoroutine(BeginStage());
        }

        private IEnumerator BeginStage()
        {
            if (presentation != null)
                yield return presentation.FadeToDark();
            yield return null; // Present the completed fade before beginning scene activation.
            prologueRequested = true;
            yield return SceneManager.LoadSceneAsync(StageScene);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
