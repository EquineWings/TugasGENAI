using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace CrownOfFeathers.Danmaku
{
    internal sealed class StageOneBalanceTelemetry
    {
        internal static StageOneBalanceTelemetry Current { get; private set; }

#if UNITY_EDITOR
        private const string EditorOptInKey = "CrownOfFeathers.StageOneBalanceTelemetry";
        private const string EditorMenuPath = "Danmaku/Debug/Record Stage 1 Balancing Telemetry";
        internal static bool EditorOptIn => UnityEditor.SessionState.GetBool(EditorOptInKey, false);

        [UnityEditor.MenuItem(EditorMenuPath)]
        private static void ToggleEditorOptIn() => UnityEditor.SessionState.SetBool(EditorOptInKey, !EditorOptIn);

        [UnityEditor.MenuItem(EditorMenuPath, true)]
        private static bool ShowEditorOptIn()
        {
            UnityEditor.Menu.SetChecked(EditorMenuPath, EditorOptIn);
            return true;
        }
#endif

        private readonly GameManager game;
        private readonly SkillPoints points;
        private readonly Transform player;
        private readonly SangkaraBossController boss;
        private readonly StringBuilder report = new StringBuilder("[BalanceTelemetry] Stage 1 balancing playtest\nTimes are wall seconds from recording start. DPS is HP lost / wall seconds.\n");
        private readonly List<string> observations = new List<string>();
        private readonly List<string> enteredPatterns = new List<string>(3);
        private readonly List<string> firedPatterns = new List<string>(3);
        private readonly int[] casts = new int[3];
        private readonly long startTicks = Stopwatch.GetTimestamp();
        private double sectionStart;
        private string section;
        private string pattern;
        private double patternStart;
        private float patternHp;
        private bool phaseTwo;
        private int rotations;
        private int entryLives, entrySp, hits, grazes, creditedSp;
        private int sectionPeak, stagePeak;
        private BossTarget target;
        private float entryHp;
        private string finalSpellResult;

        internal StageOneBalanceTelemetry(GameManager game, SkillPoints points, Transform player,
            SangkaraBossController boss)
        {
            this.game = game;
            this.points = points;
            this.player = player;
            this.boss = boss;
            Current = this;
            Debug.Log("[BalanceTelemetry] Enabled — recording Stage 1.");
        }

        private double Now => (Stopwatch.GetTimestamp() - startTicks) / (double)Stopwatch.Frequency;
        private int Sp => points != null ? points.Current : 0;

        internal void Begin(string name, BossTarget health = null, string firstPattern = null, bool isPhaseTwo = false)
        {
            End("transition");
            section = name;
            sectionStart = Now;
            entryLives = game.LivesRemaining;
            entrySp = Sp;
            target = health;
            entryHp = target != null ? target.Health : 0f;
            hits = grazes = creditedSp = rotations = sectionPeak = 0;
            phaseTwo = isPhaseTwo;
            System.Array.Clear(casts, 0, casts.Length);
            observations.Clear();
            enteredPatterns.Clear();
            firedPatterns.Clear();
            if (firstPattern != null)
                Pattern(firstPattern);
        }

        internal void Pattern(string name)
        {
            if (section == null || pattern == name)
                return;
            if (phaseTwo && pattern == "Crossfeather Burst" && name == "Royal Spiral")
                rotations++;
            ClosePattern();
            pattern = name;
            if (phaseTwo && !enteredPatterns.Contains(name))
                enteredPatterns.Add(name);
            patternStart = Now;
            patternHp = target != null ? target.Health : 0f;
        }

        internal void PhaseTwoEmission(string name)
        {
            if (phaseTwo && section != null && !firedPatterns.Contains(name))
                firedPatterns.Add(name);
        }

        private void ClosePattern()
        {
            if (pattern == null)
                return;
            string hp = target != null ? $", HP {patternHp:0.#}→{target.Health:0.#}" : string.Empty;
            observations.Add($"  {patternStart:0.00}–{Now:0.00}s {pattern}{hp}");
            pattern = null;
        }

        internal void Graze(int sp)
        {
            if (section == null)
                return;
            grazes++;
            creditedSp += sp;
        }

        internal void Cast(PlayerSkills.Skill skill)
        {
            if (section != null)
                casts[(int)skill]++;
        }

        internal void ObserveHostileCount(int count)
        {
            stagePeak = Mathf.Max(stagePeak, count);
            if (section != null)
                sectionPeak = Mathf.Max(sectionPeak, count);
        }

        internal void Hit()
        {
            if (section == null)
                return;
            hits++;
            if (phaseTwo && pattern == "Crossfeather Burst" && player != null)
            {
                Vector3 position = player.position;
                observations.Add($"  Hit at {Now:0.00}s with Crossfeather active, position ({position.x:0.00}, {position.y:0.00})");
            }
            if (boss != null && boss.IsFinalSpell && target != null)
            {
                observations.Add($"  Hit at {Now - sectionStart:0.00}s into Final Spell ({boss.SecondsRemaining:0.00}s left), " +
                    $"HP {100f * target.Health / target.MaxHealth:0.0}%, {pattern}");
            }
        }

        internal void End(string reason)
        {
            if (section == null)
                return;
            ClosePattern();
            double end = Now;
            double duration = end - sectionStart;
            report.AppendLine($"{sectionStart:0.00}–{end:0.00}s  {section} ({duration:0.00}s, {reason})");
            report.Append($"  Lives {entryLives}→{(game != null ? game.LivesRemaining.ToString() : "?")}; " +
                $"SP {entrySp}→{(points != null ? Sp.ToString() : "?")}; hits {hits}; graze {grazes} (+{creditedSp} SP); " +
                $"casts Chrono/Nova/Grace {casts[0]}/{casts[1]}/{casts[2]}; hostile peak {sectionPeak}");
            if (target != null)
            {
                float damage = Mathf.Max(0f, entryHp - target.Health);
                report.Append($"; boss damage {damage:0.#}, DPS {damage / System.Math.Max(0.001, duration):0.0}");
            }
            if (phaseTwo)
                report.Append($"; completed rotations {rotations}; entered [{string.Join(", ", enteredPatterns)}]; " +
                    $"emitted [{string.Join(", ", firedPatterns)}]");
            report.AppendLine();
            foreach (string observation in observations)
                report.AppendLine(observation);
            section = null;
            target = null;
        }

        internal void Finish(string result)
        {
            if (Current != this)
                return;
            End(result);
            Current = null;
            if (finalSpellResult != null)
                report.AppendLine($"Final Spell: {finalSpellResult}");
            report.Append($"Result: {result} | elapsed {Now:0.00}s | hostile peak {stagePeak}");
            Debug.Log(report.ToString());
        }

        internal void RecordFinalSpellResult(bool timedOut) =>
            finalSpellResult = timedOut ? "timeout clear" : "HP clear";
    }
}
