using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageResultsView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private EventSystem resultsEventSystem;
        [SerializeField] private Image dim;
        [SerializeField] private Image emblem;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text score;
        [SerializeField] private TMP_Text[] metrics;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private CanvasGroup headingReveal;
        [SerializeField] private CanvasGroup scoreReveal;
        [SerializeField] private CanvasGroup metricsReveal;
        [SerializeField] private Button retry;
        [SerializeField] private Button menu;
        [SerializeField, Min(.01f)] private float revealDuration = .35f;

        private static readonly Color ClearAccent = new Color32(251, 185, 84, 255);
        private static readonly Color ClearData = new Color32(139, 229, 255, 255);
        private static readonly Color LossAccent = new Color32(246, 129, 129, 255);
        private static readonly Color LossData = new Color32(155, 171, 178, 255);
        private static readonly Color LossDim = new Color32(46, 34, 47, 255);
        private static readonly Color ClearDim = new Color32(20, 24, 46, 255);
        private bool cleared;
        private bool canContinue;
        private bool leaving;
        private int openedFrame;
        private float elapsed;
        internal EventSystem SharedEventSystem => resultsEventSystem;
        internal Sprite RoyalEmblem => emblem != null ? emblem.sprite : null;

        private void Awake()
        {
            retry.onClick.AddListener(() => Depart(retryRun: true));
            menu.onClick.AddListener(() => Depart(retryRun: false));
        }

        internal void Show(bool stageCleared)
        {
            if (gameObject.activeSelf)
                return;
            cleared = stageCleared;
            canContinue = cleared && !game.IsStageTwo && Application.CanStreamedLevelBeLoaded(StageTwoFlow.SceneName);
            openedFrame = Time.frameCount;
            Color accent = cleared ? ClearAccent : LossAccent;
            heading.text = cleared ? "STAGE CLEAR" : "GAME OVER";
            heading.color = emblem.color = accent;
            subtitle.gameObject.SetActive(cleared);
            if (game.IsStageTwo)
                subtitle.text = "THE CLOCKWORK PASSAGE";
            if (canContinue)
                retry.GetComponentInChildren<TMP_Text>(true).text = "CONTINUE";

            string digits = game.Score.CurrentScore.ToString("D8", CultureInfo.InvariantCulture);
            score.SetText(digits);
            score.fontSize = Mathf.Min(37, 595 / digits.Length);
            score.color = cleared ? ClearData : StageOneTypography.Paper;

            metrics[0].text = cleared ? Metric("REMAINING LIVES", game.LivesRemaining.ToString(CultureInfo.InvariantCulture))
                : Metric("STAGE REACHED", game.IsStageTwo ? "STAGE 02" : "STAGE 01", numeric: false);
            metrics[1].text = Metric("TOTAL GRAZE", game.Score.TotalGrazes.ToString("N0", CultureInfo.InvariantCulture));
            metrics[2].text = Metric("MULTIPLIER", $"×{game.Score.Multiplier.ToString("0.0", CultureInfo.InvariantCulture)}");
            metrics[2].gameObject.SetActive(cleared);
            foreach (var metric in metrics)
                metric.color = cleared ? StageOneTypography.Paper : LossData;
            MenuButtons(cleared && !canContinue);
            hint.text = canContinue ? "Enter  Continue     ·     Esc  Main Menu" :
                cleared ? "Enter / Esc  Main Menu" : "R  Retry     ·     Esc  Main Menu";
            ApplyReveal();

            if (resultsEventSystem != null)
                resultsEventSystem.gameObject.SetActive(true);
            gameObject.SetActive(true);
            var events = EventSystem.current;
            events.sendNavigationEvents = false;
            events.SetSelectedGameObject((cleared && !canContinue ? menu : retry).gameObject);
        }

        private void MenuButtons(bool onlyMenu)
        {
            retry.gameObject.SetActive(!onlyMenu);
            var rect = (RectTransform)menu.transform;
            rect.anchoredPosition = new Vector2(onlyMenu ? 0f : 115f, rect.anchoredPosition.y);
            ((RectTransform)metrics[0].transform).anchoredPosition = new Vector2(cleared ? -158f : -106f, 0f);
            ((RectTransform)metrics[1].transform).anchoredPosition = new Vector2(cleared ? 0f : 106f, 0f);
        }

        private static string Metric(string label, string value, bool numeric = true)
        {
            int valueSize = Mathf.Min(22, 236 / value.Length);
            string copy = numeric ? StageOneTypography.Number(value) : value;
            return $"<size=13>{label}</size>\n<size={valueSize}>{copy}</size>";
        }

        private void Update()
        {
            if (elapsed < revealDuration + .18f)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyReveal();
            }

            var keyboard = Keyboard.current;
            if (keyboard == null || leaving || Time.frameCount == openedFrame)
                return;
            if (keyboard.escapeKey.wasPressedThisFrame)
                Depart(retryRun: false);
            else if (!cleared && keyboard.rKey.wasPressedThisFrame)
                Depart(retryRun: true);
            else if ((!cleared || canContinue) && (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame ||
                keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame ||
                keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame))
            {
                var events = EventSystem.current;
                var next = events.currentSelectedGameObject == retry.gameObject ? menu : retry;
                events.SetSelectedGameObject(next.gameObject);
                StageAudioManager.Play(StageAudioSettings.Cue.MenuNavigation);
            }
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.spaceKey.wasPressedThisFrame)
                Depart(retryRun: (!cleared || canContinue) && EventSystem.current.currentSelectedGameObject != menu.gameObject);
        }

        private void ApplyReveal()
        {
            Color background = cleared ? ClearDim : LossDim;
            background.a = .86f * Mathf.SmoothStep(0f, 1f, elapsed / .23f);
            dim.color = background;
            headingReveal.alpha = Mathf.SmoothStep(0f, 1f, elapsed / revealDuration);
            scoreReveal.alpha = Mathf.SmoothStep(0f, 1f, (elapsed - .09f) / revealDuration);
            metricsReveal.alpha = Mathf.SmoothStep(0f, 1f, (elapsed - .18f) / revealDuration);
        }

        private void Depart(bool retryRun)
        {
            if (leaving || Time.frameCount == openedFrame || (retryRun && cleared && !canContinue))
                return;
            leaving = true;
            retry.interactable = menu.interactable = false;
            StageAudioManager.Play(StageAudioSettings.Cue.DialogueConfirm);
            StartCoroutine(Leave(retryRun));
        }

        private IEnumerator Leave(bool retryRun)
        {
            yield return new WaitForSecondsRealtime(.10f);
            if (retryRun && canContinue)
                game.ContinueToStageTwo();
            else if (retryRun)
                game.RetryRun();
            else
                game.ReturnToMenu();
        }
    }
}
