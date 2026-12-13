using System.Text;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;
using Line = CrownOfFeathers.Danmaku.DialoguePresenter.Line;
using Section = CrownOfFeathers.Danmaku.MinaEncounter.Section;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageTwoFlow : MonoBehaviour
    {
        internal const string SceneName = "Stage2Debug";
        [SerializeField] private GameManager game;
        [SerializeField] private StageTwoWaves waves;
        [SerializeField] private MinaEncounter mina;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private GameObject title;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private BulletPool friendly, hostile;
        [SerializeField] private Line[] opening, beforeMidboss, afterMidboss, beforeBoss, afterBoss, ending;
        [SerializeField] private bool telemetry;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField, Range(1, 8)] private int debugStartWave = 1;
        [SerializeField] private bool debugStartAtBoss;
#endif
        private float titleRemaining, outcomeRemaining;
        private bool awaitingUpgrade;
        private bool reportSent;
        private StringBuilder report;
        private double startedAt;
        private double sectionAt, sectionCombatAt, lastCombatAt;
        private string segment;
        private int initialLives, entryLives, entrySp, stagePeak;
        private long initialGraze, entryGraze;
        private readonly int[] casts = new int[3];
        private readonly int[] segmentCasts = new int[3];
        private SkillPoints points;
        private bool recordingWave;
        private string finalActName;
        private int reachedActs, actReleases, observedWarnings;
        private double actStartedAt;
        private float actStartHp, minWarning, maxWarning;
        private static readonly string[] ActNumbers = { "I", "II", "III" };

        private void Awake()
        {
            game.SetPresentation(true);
            title.SetActive(false);
        }

        private void OnEnable()
        {
            waves.Started += WaveStarted;
            waves.Finished += WaveFinished;
            mina.Finished += EncounterFinished;
            mina.Segment += RecordSegment;
            skills.Activated += CountCast;
        }

        private void OnDisable()
        {
            waves.Started -= WaveStarted;
            waves.Finished -= WaveFinished;
            mina.Finished -= EncounterFinished;
            mina.Segment -= RecordSegment;
            skills.Activated -= CountCast;
            hostile.TemporalReleased -= RecordRelease;
            Report("scene unloaded");
        }

        private void Start()
        {
            startedAt = WallTime;
            initialLives = game.LivesRemaining;
            initialGraze = game.Score.TotalGrazes;
            if (telemetry)
            {
                report = new StringBuilder("[BalanceTelemetry] Stage 2 balancing playtest\n" +
                    "Quiet samples require zero on-field enemies and zero active hostile bullets. " +
                    "Release counts are per bullet. Warning time measures simulated time from the visible warning state to release.");
                points = skills.GetComponent<SkillPoints>();
                hostile.MeasureHostilePeak = true;
                hostile.TemporalReleased += RecordRelease;
                waves.MeasurePacing = true;
            }
            dialogue.Play(opening, () =>
            {
                title.SetActive(true);
                game.SetPresentation(true);
                titleRemaining = 1.85f;
            }, solo: true);
        }

        private void Update()
        {
            if (report != null)
                lastCombatAt = game.CombatRealTime;
            if (game.PauseBlockedThisFrame)
                return;
            if (game.ResultsVisible)
            {
                Report(game.StageComplete ? "clear" : "game over");
                return;
            }
            if (titleRemaining > 0f)
            {
                titleRemaining -= Mathf.Min(.1f, Time.unscaledDeltaTime);
                if (titleRemaining <= 0f)
                {
                    title.SetActive(false);
                    game.SetPresentation(false);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (debugStartAtBoss) { StartBossDialogue(); return; }
                    waves.Begin(debugStartWave - 1);
#else
                    waves.Begin(0);
#endif
                }
            }
            if (awaitingUpgrade && !upgrades.IsSelecting)
            {
                awaitingUpgrade = false;
                mina.Begin(Section.PhaseTwo);
            }
            if (outcomeRemaining > 0f)
            {
                outcomeRemaining -= Time.unscaledDeltaTime;
                if (outcomeRemaining <= 0f)
                {
                    game.HideResult();
                    dialogue.Play(afterBoss, () => dialogue.Play(ending, () => game.CompleteStage(), solo: true));
                }
            }
        }

        private void WaveStarted(int index, string name)
        {
            if (report == null) return;
            RecordSegment($"Wave {index + 1} / {name}", "start");
            recordingWave = true;
        }

        private void WaveFinished(int index)
        {
            RecordSegment(segment, "complete");
            if (index == 3)
                Talk(beforeMidboss, () => mina.Begin(Section.Midboss));
            else if (index == 7)
                StartBossDialogue();
            else
                waves.Begin(index + 1);
        }

        private void Talk(Line[] lines, System.Action next)
        {
            friendly.Clear();
            hostile.Dissolve();
            dialogue.Play(lines, next);
        }

        private void StartBossDialogue() => Talk(beforeBoss, () => dialogue.PlayBossIntro(MinaEncounter.BossName, () =>
        {
            StageAudioManager.SelectMusic(StageAudioSettings.Music.LadyMina);
            mina.Begin(Section.Pendulum);
        }, "Keeper of the Astronomical Clock"));

        private void EncounterFinished(Section ended)
        {
            switch (ended)
            {
                case Section.Midboss:
                    Talk(afterMidboss, () => waves.Begin(4));
                    break;
                case Section.Pendulum: mina.Begin(Section.Hourglass); break;
                case Section.Hourglass: mina.Begin(Section.ThirteenthHour); break;
                case Section.ThirteenthHour:
                    awaitingUpgrade = upgrades.TryOpenReward();
                    if (!awaitingUpgrade) mina.Begin(Section.PhaseTwo);
                    break;
                case Section.PhaseTwo: mina.Begin(Section.Final); break;
                case Section.Final: outcomeRemaining = 1.8f; break;
            }
        }

        private void CountCast(PlayerSkills.Skill skill)
        {
            if (report == null) return;
            casts[(int)skill]++;
            if (segment != null) segmentCasts[(int)skill]++;
        }

        private void RecordSegment(string label, string result)
        {
            if (report == null) return;
            if (result == "start")
            {
                CloseSegment("transition");
                segment = label;
                sectionAt = WallTime;
                sectionCombatAt = game.CombatRealTime;
                entryLives = game.LivesRemaining;
                entrySp = points.Current;
                entryGraze = game.Score.TotalGrazes;
                System.Array.Clear(segmentCasts, 0, segmentCasts.Length);
                if (mina.IsFinal)
                {
                    reachedActs = 0;
                    BeginFinalAct("The Winding Clock");
                }
            }
            else if (result == "act")
            {
                CloseFinalAct();
                BeginFinalAct(label);
            }
            else
                CloseSegment(result);
        }

        private void CloseSegment(string result)
        {
            if (segment == null) return;
            bool final = finalActName != null;
            CloseFinalAct();
            int peak = hostile != null ? hostile.TakeHostilePeak() : 0;
            stagePeak = Mathf.Max(stagePeak, peak);
            double combatEnd = System.Math.Max(lastCombatAt, game.CombatRealTime);
            report.AppendLine().Append(segment).Append($" | {result} | " +
                $"{combatEnd - sectionCombatAt:0.00}s combat / {WallTime - sectionAt:0.00}s wall | " +
                $"lives {entryLives}→{game.LivesRemaining} | SP {entrySp}→{points.Current} | " +
                $"graze +{game.Score.TotalGrazes - entryGraze} | casts {segmentCasts[0]}/{segmentCasts[1]}/{segmentCasts[2]} | hostile peak {peak}");
            if (recordingWave)
            {
                var pacing = waves.Pacing;
                string spawns = pacing.FirstSpawn < 0 ? "none" : $"{pacing.FirstSpawn:0.00}–{pacing.LastSpawn:0.00}s combat";
                report.AppendLine().Append($"  Spawn window {spawns} | {pacing.EnemyTime:0.00}s enemy time | " +
                    $"cap {(pacing.RetiredAtCap ? "retired survivors" : pacing.ReachedCap ? "reached" : "not reached")} | " +
                    $"quiet {pacing.QuietSeconds:0.00}s total / {pacing.LongestQuiet:0.00}s longest");
                recordingWave = false;
            }
            if (final)
                report.Append($" | Final Spell acts reached {reachedActs}/3");
            segment = null;
        }

        private void BeginFinalAct(string label)
        {
            finalActName = label;
            reachedActs++;
            actStartedAt = game.CombatRealTime;
            actStartHp = mina.Target.Health;
            actReleases = observedWarnings = 0;
            minWarning = float.PositiveInfinity;
            maxWarning = 0f;
        }

        private void CloseFinalAct()
        {
            if (finalActName == null) return;
            double combatEnd = System.Math.Max(lastCombatAt, game.CombatRealTime);
            report.AppendLine().Append($"  Act {ActNumbers[reachedActs - 1]} / {finalActName} | " +
                $"{combatEnd - actStartedAt:0.00}s combat | boss HP {actStartHp:0.#}→{mina.Target.Health:0.#} | " +
                $"released bullets {actReleases}");
            if (observedWarnings > 0)
                report.Append($" | observed warning {minWarning:0.00}–{maxWarning:0.00}s across {observedWarnings} released bullets");
            finalActName = null;
        }

        private void RecordRelease(float warningSeconds)
        {
            if (finalActName == null) return;
            actReleases++;
            if (float.IsNaN(warningSeconds)) return;
            observedWarnings++;
            minWarning = Mathf.Min(minWarning, warningSeconds);
            maxWarning = Mathf.Max(maxWarning, warningSeconds);
        }

        private void Report(string reason)
        {
            if (report == null || reportSent) return;
            reportSent = true;
            CloseSegment(reason);
            if (hostile != null)
                stagePeak = Mathf.Max(stagePeak, hostile.TakeHostilePeak());
            report.Append("\nOutcome ").Append(reason).Append(" | elapsed ").Append((WallTime - startedAt).ToString("0.0"))
                .Append("s | lives lost ").Append(initialLives - game.LivesRemaining)
                .Append($" | casts Chrono/Nova/Grace {casts[0]}/{casts[1]}/{casts[2]} | graze gained {game.Score.TotalGrazes - initialGraze} | hostile peak {stagePeak}");
            Debug.Log(report.ToString());
        }

        private static double WallTime => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
    }
}
