using UnityEngine;
using Line = CrownOfFeathers.Danmaku.DialoguePresenter.Line;
using Side = CrownOfFeathers.Danmaku.DialoguePresenter.Side;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageOneFlow : MonoBehaviour
    {
        internal const string BossName = "Hime-sama";

        private enum Beat { Prologue, Title, Waves, PreBoss, BossIntro, Boss, Result, Closing, Clear }

        [SerializeField] private GameManager game;
        [SerializeField] private StageOneWaves waves;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private GameObject titleCard;
        [SerializeField] private SangkaraBossController mainBoss;
        [SerializeField] private BossTarget mainTarget;
        [SerializeField] private BulletPool playerShots;
        [SerializeField] private PlayerSkills skills;
        [SerializeField, Min(0f)] private float titleDuration = 2f;
        [SerializeField, Min(0f)] private float resultDuration = 2f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField, Tooltip("Record this run once enabled. For complete section metrics, enable before the Stage 1 title ends.")]
        private bool enableBalancingTelemetry = false;
        private StageOneBalanceTelemetry telemetry;
#endif
        [Header("Nadia prologue portraits")]
        [SerializeField] private Sprite nadiaNeutral;
        [SerializeField] private Sprite nadiaWorried;
        [SerializeField] private Sprite nadiaSmile;
        [SerializeField] private Sprite nadiaSurprised;

        [Header("Stage dialogue")]
        [SerializeField] private Line[] midbossIntro;
        [SerializeField] private Line[] preBoss;
        [SerializeField] private Line[] closing;
        [SerializeField] private Line[] ending;

        private Beat beat;
        private double nextBeatAt;
        private float titleRemaining;

        private void OnEnable()
        {
            waves.MidbossIntro += BeginMidbossIntro;
            waves.Completed += BeginPreBoss;
        }
        private void OnDisable()
        {
            waves.MidbossIntro -= BeginMidbossIntro;
            waves.Completed -= BeginPreBoss;
        }

        private void Awake() => game.SetPresentation(true);

        private void Start()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            StartTelemetryIfEnabled();
#endif
            if (!MainMenuController.ConsumePrologue())
            {
                BeginTitle();
                return;
            }

            titleCard.SetActive(false);
            dialogue.Play(new[]
            {
                new Line("Nadia", Side.Left, "Hawa dingin di tengah musim seperti ini... aneh juga, ya.", nadiaNeutral),
                new Line("Nadia", Side.Left, "Kata Guru, suhu di wilayah barat turun drastis hanya dalam beberapa hari.", nadiaWorried),
                new Line("Nadia", Side.Left, "Beberapa desa bahkan mulai tertutup embun beku. Kalau dibiarkan, ini bisa berbahaya.", nadiaNeutral),
                new Line("Nadia", Side.Left, "Yah, sebagai murid teladan, masa aku menolak tugas lapangan pertamaku?", nadiaSmile),
                new Line("Nadia", Side.Left, "Eh? Itu... bulu yang terbang terbawa angin?", nadiaSurprised),
                new Line("Nadia", Side.Left, "Hehe. Sepertinya perjalanan ini bakal lebih menarik daripada yang kukira.", nadiaSmile)
            }, BeginTitle, solo: true);
        }

        private void BeginTitle()
        {
            beat = Beat.Title;
            game.SetPresentation(true);
            titleCard.SetActive(true);
            titleRemaining = titleDuration;
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            StartTelemetryIfEnabled();
#endif
            if (game.ResultsVisible || game.PauseBlockedThisFrame)
                return;
            if (beat == Beat.Title)
            {
                // Keep the title visible across scene initialization or a long first frame.
                titleRemaining -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (titleRemaining > 0f)
                    return;

                beat = Beat.Waves;
                titleCard.SetActive(false);
                game.SetPresentation(false);
                StageOneBalanceTelemetry.Current?.Begin("Wave 1");
            }
            else if (beat == Beat.Boss && (game.Victory || game.TimedOut))
            {
                beat = Beat.Result;
                nextBeatAt = Time.unscaledTimeAsDouble + resultDuration;
            }
            else if (beat == Beat.Result && Time.unscaledTimeAsDouble >= nextBeatAt)
            {
                beat = Beat.Closing;
                game.HideResult();
                dialogue.Play(closing, BeginEnding);
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void StartTelemetryIfEnabled()
        {
            if (telemetry != null || !game.IsPlaying)
                return;

            bool enabledForRun = enableBalancingTelemetry;
#if UNITY_EDITOR
            enabledForRun |= StageOneBalanceTelemetry.EditorOptIn;
#endif
            if (enabledForRun)
                telemetry = new StageOneBalanceTelemetry(game, skills.GetComponent<SkillPoints>(),
                    skills.transform, mainBoss);
        }

        private void OnDestroy() => telemetry?.Finish("scene unloaded or play stopped");
#endif

        private void BeginMidbossIntro(System.Action beginEncounter)
        {
            playerShots.Clear();
            dialogue.Play(midbossIntro, beginEncounter);
        }

        private void BeginPreBoss()
        {
            if (beat != Beat.Waves)
                return;

            beat = Beat.PreBoss;
            playerShots.Clear();
            dialogue.Play(preBoss, BeginBossIntro);
        }

        private void BeginBossIntro()
        {
            if (beat != Beat.PreBoss)
                return;

            beat = Beat.BossIntro;
            dialogue.PlayBossIntro(BossName, BeginMainBoss);
        }

        private void BeginMainBoss()
        {
            if (beat != Beat.BossIntro)
                return;

            beat = Beat.Boss;
            playerShots.SetBossTarget(mainTarget);
            skills.SetBossTarget(mainTarget);
            mainBoss.gameObject.SetActive(true);
            StageAudioManager.SelectMusic(StageAudioSettings.Music.HimeSama);
        }

        private void BeginEnding() => dialogue.Play(ending, FinishStage, solo: true);

        private void FinishStage()
        {
            if (beat != Beat.Closing)
                return;

            beat = Beat.Clear;
            game.CompleteStage();
        }
    }
}
