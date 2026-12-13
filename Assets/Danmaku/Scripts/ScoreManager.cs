using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [Serializable]
    public sealed class ScoreTuning
    {
        [Min(0)] public int featherSprite = 100;
        [Min(0)] public int featherWisp = 300;
        [Min(0)] public int royalFeather = 250;
        [Min(0)] public int crownSentinel = 500;
        [Min(0)] public int graze = 50;
        [Min(0)] public int midboss = 2500;
        [Min(0)] public int normalPattern = 1000;
        [Min(0)] public int emeraldCrownWaltz = 10000;
        [Min(0)] public int crownOfAThousandFeathers = 15000;
        [Min(0)] public int stageClear = 10000;
        [Range(0, 100)] public int skillAssistedPercent = 50;
        [Min(1)] public int grazesPerMultiplierStep = 10;
        [Min(0)] public int multiplierStepTenths = 1;
        [Min(10)] public int maximumMultiplierTenths = 20;
    }

    public sealed class ScoreManager
    {
        internal enum Encounter { Midboss, FeatherFan, PeacockRain, PhaseTwo, EmeraldWaltz, FinalSpell, StageOne,
            MinaMidboss, Pendulum, Hourglass, MinaPhaseTwo, ThirteenthHour, Midnight, StageTwo }
        private static ScoreManager run;
        private readonly ScoreTuning tuning;
        private readonly HashSet<Encounter> completed = new HashSet<Encounter>();
        private Encounter? activeSpell;
        private bool hitDuringSpell;
        private bool usedSkillDuringSpell;
        private int multiplierTenths = 10;

        private ScoreManager(ScoreTuning tuning) => this.tuning = tuning;

        // A managed run service has no scene GameObject to duplicate or keep alive.
        internal static ScoreManager GetRun(ScoreTuning tuning) => run ??= new ScoreManager(tuning);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void EndRun() => run = null;

        public long CurrentScore { get; private set; }
        public long TotalGrazes { get; private set; }
        public float Multiplier => multiplierTenths / 10f;
        public event Action<long> ScoreChanged;

        internal sealed class Checkpoint
        {
            internal readonly long Points, Grazes;
            internal readonly int Multiplier;
            internal readonly Encounter[] Completed;

            internal Checkpoint(ScoreManager score)
            {
                Points = score.CurrentScore;
                Grazes = score.TotalGrazes;
                Multiplier = score.multiplierTenths;
                Completed = new Encounter[score.completed.Count];
                score.completed.CopyTo(Completed);
            }
        }

        internal Checkpoint Capture() => new Checkpoint(this);

        internal void Restore(Checkpoint checkpoint)
        {
            CurrentScore = checkpoint.Points;
            TotalGrazes = checkpoint.Grazes;
            multiplierTenths = checkpoint.Multiplier;
            completed.Clear();
            completed.UnionWith(checkpoint.Completed);
            activeSpell = null;
            hitDuringSpell = usedSkillDuringSpell = false;
        }

        internal void RegisterGraze()
        {
            if (TotalGrazes < long.MaxValue)
                TotalGrazes++;
            int cap = Math.Max(10, tuning.maximumMultiplierTenths);
            long steps = Math.Min(cap - 10L, TotalGrazes / Math.Max(1, tuning.grazesPerMultiplierStep));
            int earnedMultiplier = (int)Math.Min(cap, 10L + steps * Math.Max(0, tuning.multiplierStepTenths));
            multiplierTenths = Math.Max(multiplierTenths, earnedMultiplier);
            Award(tuning.graze);
        }

        internal void EnemyDefeated(SmallEnemy.Kind kind)
        {
            int amount = kind switch
            {
                SmallEnemy.Kind.FeatherSprite => tuning.featherSprite,
                SmallEnemy.Kind.FeatherWisp => tuning.featherWisp,
                SmallEnemy.Kind.RoyalFeather => tuning.royalFeather,
                SmallEnemy.Kind.CrownSentinel => tuning.crownSentinel,
                _ => 0
            };
            AwardMultiplied(amount);
        }

        internal void ResolveNormalEncounter(Encounter encounter, bool hpCleared)
        {
            if (completed.Add(encounter) && hpCleared)
                AwardMultiplied(encounter is Encounter.Midboss or Encounter.MinaMidboss ? tuning.midboss : tuning.normalPattern);
        }

        internal void BeginSpell(Encounter spell)
        {
            activeSpell = spell;
            hitDuringSpell = usedSkillDuringSpell = false;
        }

        internal void RegisterHit()
        {
            if (activeSpell.HasValue)
                hitDuringSpell = true;
        }

        internal void RegisterSkillCast()
        {
            if (activeSpell.HasValue)
                usedSkillDuringSpell = true;
        }

        internal void ResolveSpell(bool hpCleared)
        {
            if (!activeSpell.HasValue)
                return;

            Encounter spell = activeSpell.Value;
            activeSpell = null;
            if (!completed.Add(spell) || !hpCleared || hitDuringSpell)
                return;

            long bonus = spell is Encounter.EmeraldWaltz or Encounter.ThirteenthHour ?
                tuning.emeraldCrownWaltz : tuning.crownOfAThousandFeathers;
            if (usedSkillDuringSpell)
                bonus = bonus * Mathf.Clamp(tuning.skillAssistedPercent, 0, 100) / 100;
            Award(bonus);
        }

        internal void StageOneCleared() => StageCleared(Encounter.StageOne);
        internal void StageTwoCleared() => StageCleared(Encounter.StageTwo);

        private void StageCleared(Encounter stage)
        {
            if (completed.Add(stage))
                Award(tuning.stageClear);
        }

        private void AwardMultiplied(int amount) => Award((long)amount * multiplierTenths / 10);

        private void Award(long amount)
        {
            if (amount <= 0 || CurrentScore == long.MaxValue)
                return;
            CurrentScore += Math.Min(amount, long.MaxValue - CurrentScore);
            ScoreChanged?.Invoke(CurrentScore);
        }
    }
}
