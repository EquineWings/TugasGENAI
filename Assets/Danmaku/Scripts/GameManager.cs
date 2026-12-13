using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-100)]
    public sealed class GameManager : MonoBehaviour
    {
        public const int PixelsPerUnit = 32;
        public const int ReferenceWidth = 480;
        public const int ReferenceHeight = 640;
        public const float HalfWidth = ReferenceWidth / (2f * PixelsPerUnit);
        public const float HalfHeight = ReferenceHeight / (2f * PixelsPerUnit);

        [SerializeField] private Camera playfieldCamera;
        [SerializeField] private MaskableGraphic livesText;
        [SerializeField] private MaskableGraphic grazeText;
        [SerializeField] private MaskableGraphic gameOverText;
        [SerializeField] private StageResultsView finalResults;
        [SerializeField] private bool stageTwo;
        [SerializeField, Min(1)] private int initialLives = 3;
        [SerializeField, Min(0f)] private float hitCooldown = 1.25f;

        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private ScoreTuning scoring = new ScoreTuning();

        public event System.Action Grazed;
        internal event System.Action<bool> BossEncounterEnded;

        private int lives;
        private static (int Lives, int Points, int Damage, int Efficiency, int Graze, ScoreManager.Checkpoint Score)? stageTwoEntry;
        internal bool IsStageTwo => stageTwo;
        private bool leavingScene;
        private int grazes;
        private float nextHitTime;
        private int lastWidth;
        private int lastHeight;
        private double presentationStarted;
        private double presentationSeconds;
        private float presentationStartedScaled;
        private int presentationEndFrame = -1;
        private double pauseStarted, pauseSeconds, pauseStartedScaled, pauseScaledSeconds;
        private int pauseEndFrame = -1;

        public bool PresentationActive { get; private set; }
        public bool IsPaused { get; private set; }
        internal bool PauseBlockedThisFrame => IsPaused || pauseEndFrame == Time.frameCount;
        internal bool PresentationEndedThisFrame => presentationEndFrame == Time.frameCount;
        internal double VisualTime => (IsPaused ? pauseStarted : Time.unscaledTimeAsDouble) - pauseSeconds;
        internal double GameplayScaledTime => (IsPaused ? pauseStartedScaled : Time.timeAsDouble) - pauseScaledSeconds;
        internal double CombatRealTime =>
            (PresentationActive ? presentationStarted : VisualTime) - presentationSeconds;

        public int GrazeCount => grazes;
        public ScoreManager Score { get; private set; }
        internal int LivesRemaining => lives;
        public bool Victory { get; private set; }
        public bool TimedOut { get; private set; }
        public bool StageComplete { get; private set; }
        internal bool ResultsVisible => finalResults != null && finalResults.gameObject.activeSelf;
        public bool IsPlaying => lives > 0 && !Victory && !TimedOut && !StageComplete;

        internal void CompleteStage()
        {
            if (StageComplete)
                return;
            StageComplete = true;
            if (stageTwo)
                Score.StageTwoCleared();
            else
                Score.StageOneCleared();
            StageOneBalanceTelemetry.Current?.Finish("stage clear");
            if (finalResults != null)
                ShowFinalResults(stageCleared: true);
            else
                ShowScoredResult("STAGE 1 CLEAR");
            StageAudioManager.PlayStageClear(stageTwo);
        }

        internal void CompleteRun(bool timedOut, string bossName = StageOneFlow.BossName)
        {
            TimedOut = timedOut;
            Victory = !timedOut;
            StageOneBalanceTelemetry.Current?.RecordFinalSpellResult(timedOut);
            ShowResult(timedOut ? "TIMED OUT CLEAR" : "VICTORY", $"{bossName}\nR  Restart");
            gameOverText.enabled = true;
            StageAudioManager.FadeMusicOut();
            BossEncounterEnded?.Invoke(timedOut);
        }
        internal void HideResult() => gameOverText.enabled = false;

        private void ShowFinalResults(bool stageCleared)
        {
            HideResult();
            StageAudioManager.FadeMusicOut();
            finalResults.Show(stageCleared);
        }

        private void ShowScoredResult(string heading)
        {
            if (gameOverText is Text legacy)
            {
                legacy.resizeTextMaxSize = legacy.fontSize;
                legacy.resizeTextForBestFit = true;
            }
            ShowResult(heading, $"Score  {Score.CurrentScore:N0}\nR  Restart");
        }

        private void ShowResult(string heading, string details)
        {
            gameOverText.SetCopy(gameOverText is TMP_Text
                ? StageOneTypography.Result(heading, details)
                : $"{heading}\n{details}");
            gameOverText.enabled = true;
        }

        public bool CombatActive => IsPlaying && !leavingScene && !PauseBlockedThisFrame && !PresentationActive && !PresentationEndedThisFrame &&
            !upgrades.IsSelecting && upgrades.SelectionFrame != Time.frameCount;
        public bool IsInvulnerable => (PresentationActive ? presentationStartedScaled : GameplayScaledTime) < nextHitTime;

        internal bool SetPaused(bool paused)
        {
            if (paused == IsPaused || (paused && (!CombatActive || ResultsVisible)))
                return false;
            if (paused)
            {
                pauseStarted = Time.unscaledTimeAsDouble;
                pauseStartedScaled = Time.timeAsDouble;
            }
            else
            {
                pauseSeconds += Time.unscaledTimeAsDouble - pauseStarted;
                pauseScaledSeconds += Time.timeAsDouble - pauseStartedScaled;
                pauseEndFrame = Time.frameCount;
            }
            IsPaused = paused;
            return true;
        }

        internal void SetPresentation(bool active)
        {
            if (active == PresentationActive)
                return;

            if (active)
            {
                presentationStarted = VisualTime;
                presentationStartedScaled = (float)GameplayScaledTime;
            }
            else
            {
                presentationSeconds += VisualTime - presentationStarted;
                if (nextHitTime > presentationStartedScaled)
                    nextHitTime += (float)GameplayScaledTime - presentationStartedScaled;
                presentationEndFrame = Time.frameCount;
            }

            PresentationActive = active;
        }

        private void Awake()
        {
            Score = ScoreManager.GetRun(scoring);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            lives = initialLives;
            if (stageTwo && stageTwoEntry.HasValue)
            {
                var entry = stageTwoEntry.Value;
                Score.Restore(entry.Score);
                lives = entry.Lives;
                grazes = (int)System.Math.Min(int.MaxValue, Score.TotalGrazes);
                skills.GetComponent<SkillPoints>().Restore(entry.Points);
                upgrades.Restore(entry.Damage, entry.Efficiency, entry.Graze);
            }
            if (!stageTwo)
                stageTwoEntry = null;
            livesText.SetCopy($"Lives  {lives}");
            grazeText.SetCopy($"Graze  {grazes}");
            gameOverText.enabled = false;
            FitCamera();
        }

        private void Start()
        {
            if (gameObject.scene.name is MainMenuController.StageScene or StageTwoFlow.SceneName)
                PauseMenuView.Install(this, finalResults);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStageEntry() => stageTwoEntry = null;

        internal void ContinueToStageTwo()
        {
            if (leavingScene || stageTwo || !StageComplete || !Application.CanStreamedLevelBeLoaded(StageTwoFlow.SceneName))
                return;
            leavingScene = true;
            stageTwoEntry = (lives, skills.GetComponent<SkillPoints>().Current, upgrades.Level(RunUpgrades.Branch.Damage),
                upgrades.Level(RunUpgrades.Branch.Efficiency), upgrades.Level(RunUpgrades.Branch.GrazeRange), Score.Capture());
            SceneManager.LoadScene(StageTwoFlow.SceneName);
        }

        private void Update()
        {
            if (leavingScene)
                return;

            if (!PauseBlockedThisFrame && !ResultsVisible && Keyboard.current?.rKey.wasPressedThisFrame == true)
            {
                RetryRun();
                return;
            }

            if (Screen.width != lastWidth || Screen.height != lastHeight)
                FitCamera();
        }

        internal void RetryRun()
        {
            if (leavingScene)
                return;
            leavingScene = true;
            StageOneBalanceTelemetry.Current?.Finish("retry");
            ScoreManager.EndRun();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(gameObject.scene.buildIndex);
#endif
        }

        internal void ReturnToMenu()
        {
            if (leavingScene)
                return;
            leavingScene = true;
            StageOneBalanceTelemetry.Current?.Finish("returned to menu");
            stageTwoEntry = null;
            ScoreManager.EndRun();
            SceneManager.LoadScene(MainMenuController.MenuScene);
        }

        private void FitCamera()
        {
            lastWidth = Mathf.Max(1, Screen.width);
            lastHeight = Mathf.Max(1, Screen.height);
            float aspect = (float)lastWidth / lastHeight;
            playfieldCamera.orthographicSize = Mathf.Max(HalfHeight, HalfWidth / aspect);
        }

        public bool TryTakeHit()
        {
            if (!CombatActive || IsInvulnerable || skills.GraceActive)
                return false;

            lives--;
            Score.RegisterHit();
            nextHitTime = (float)GameplayScaledTime + hitCooldown;
            livesText.SetCopy($"Lives  {lives}");
            StageOneBalanceTelemetry.Current?.Hit();
            if (lives == 0)
            {
                if (finalResults != null)
                {
                    ShowFinalResults(stageCleared: false);
                }
                else
                    ShowScoredResult("GAME OVER");
                StageOneBalanceTelemetry.Current?.Finish("game over");
            }
            else
                gameOverText.enabled = false;
            StageAudioManager.Play(StageAudioSettings.Cue.PlayerDamaged);
            return true;
        }

        public void AddGraze()
        {
            if (PauseBlockedThisFrame)
                return;
            grazes++;
            grazeText.SetCopy($"Graze  {grazes}");
            Grazed?.Invoke();
            Score.RegisterGraze();
        }
    }
}
