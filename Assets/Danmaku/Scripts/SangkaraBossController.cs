using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class SangkaraBossController : MonoBehaviour
    {
        private enum Section { Fan, Rain, Waltz, PhaseTwoReward, PhaseTwo, FinalSpell, Finished }

        private const float SpellDuration = 30f;
        private const float FinalSpellDuration = 40f;
        private const string FinalSpellName = "Crown of a Thousand Feathers";
        private const float WaltzCadence = 0.9f;
        private const float FeatherWindup = 0.72f;
        private const int RingsPerAimedVolley = 4;

        [SerializeField] private BossTarget health;
        [SerializeField] private BulletEmitter emitter;
        [SerializeField] private BulletPool playerShots;
        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private Transform player;
        [SerializeField] private SpriteRenderer aimMarker;
        [SerializeField, Min(1f)] private float spellHealth = 540f;

        [Header("Movement")]
        [SerializeField] private SangkaraMotion.Tuning movement = new SangkaraMotion.Tuning();

        [Header("Phase 2")]
        [SerializeField, Min(1f)] private float phaseTwoHealth = 900f;
        [SerializeField, Min(0f), Tooltip("Enemy-time seconds. Zero disables the timeout.")]
        private float phaseTwoTimeout;
        [SerializeField] private SangkaraPhaseTwo.Tuning phaseTwoTuning = new SangkaraPhaseTwo.Tuning();
        [SerializeField] private LineRenderer phaseTwoAimLine;

        [Header("Final Spell")]
        [SerializeField, Min(1f)] private float finalSpellHealth = 1200f;
        [SerializeField, Range(4, 8)] private int mandalaPetals = 6;

        private SangkaraPhaseTwo phaseTwo;
        private SangkaraFinalSpell finalSpell;
        private bool phaseTwoRewardOffered;
        private Section section;
        private int wave;
        private float elapsed;
        private float untilVolley;
        private SangkaraMotion motion;
        private float nonSpellHealth;
        private double spellDeadline;
        private bool spellAnchored;

        private bool aimPending;
        private float aimRemaining;
        private Vector2 lockedTarget;
        private Color aimStartColor;
        private Color aimEndColor;
        private Color aimMarkerColor;

        public string AttackName => section switch
        {
            Section.Fan => "Feather Fan",
            Section.Rain => "Peacock Rain",
            Section.Waltz => "Emerald Crown Waltz",
            Section.PhaseTwoReward => "Upgrade reward",
            Section.PhaseTwo => phaseTwo.AttackName,
            Section.FinalSpell => finalSpell.SequenceName,
            _ => FinalSpellName
        };

        public int Phase => (int)section >= (int)Section.PhaseTwoReward ? 2 : 1;
        public bool IsInPhaseTwo => section == Section.PhaseTwo;
        public bool IsFinalSpell => section == Section.FinalSpell;
        public string SpellName => IsFinalSpell ? FinalSpellName : AttackName;
        public float PhaseTwoSecondsRemaining => IsInPhaseTwo && phaseTwoTimeout > 0f
            ? Mathf.Max(0f, phaseTwoTimeout - elapsed)
            : 0f;
        public bool IsSpell => section == Section.Waltz || IsFinalSpell;
        public float SecondsRemaining => IsSpell
            ? Mathf.Max(0f, (float)(spellDeadline - game.CombatRealTime))
            : 0f;

        private void Start()
        {
            motion = new SangkaraMotion(movement, transform.position);
            nonSpellHealth = health.MaxHealth;
            aimStartColor = phaseTwoAimLine.startColor;
            aimEndColor = phaseTwoAimLine.endColor;
            aimMarkerColor = aimMarker.color;
            SetAttack(Section.Fan);
            StageOneBalanceTelemetry.Current?.Begin("Phase 1 / Feather Fan", health, AttackName);
        }

        private void Update()
        {
            if (game.PauseBlockedThisFrame)
                return;
            health.CapturePosition();
            if (IsInPhaseTwo)
                UpdateAimCue(phaseTwo.ShowAim, phaseTwo.LockedTarget);
            else if (IsFinalSpell)
                UpdateAimCue(finalSpell.AimPending, finalSpell.LockedTarget);
            else if (section == Section.Waltz)
                UpdateAimCue(aimPending, lockedTarget);

            if (!game.IsPlaying)
                return;

            if (section == Section.PhaseTwoReward)
            {
                AdvancePhaseTwoReward();
                return;
            }

            if (IsFinalSpell)
            {
                AdvanceFinalSpell();
                return;
            }

            if (section == Section.Waltz && (health.IsDefeated || SecondsRemaining <= 0f))
            {
                game.Score.ResolveSpell(health.IsDefeated);
                StageOneBalanceTelemetry.Current?.End(health.IsDefeated ? "HP depleted" : "timeout");
                EnterSection(Section.PhaseTwoReward);
                health.StopTakingDamage();
                AdvancePhaseTwoReward();
                return;
            }

            float delta = skills.EnemyDeltaTime;
            if (delta <= 0f || !game.CombatActive)
                return;

            elapsed += delta;
            if (IsInPhaseTwo)
            {
                AdvancePhaseTwo(delta);
                return;
            }
            if (section == Section.Fan && (elapsed >= 9f || health.IsDefeated))
            {
                game.Score.ResolveNormalEncounter(ScoreManager.Encounter.FeatherFan, health.IsDefeated);
                StageOneBalanceTelemetry.Current?.End(health.IsDefeated ? "HP depleted" : "timeout");
                SetAttack(Section.Rain);
                health.BeginHealthPool(nonSpellHealth);
                StageOneBalanceTelemetry.Current?.Begin("Phase 1 / Peacock Rain", health, AttackName);
                return;
            }
            if (section == Section.Rain && (elapsed >= 10f || health.IsDefeated))
            {
                game.Score.ResolveNormalEncounter(ScoreManager.Encounter.PeacockRain, health.IsDefeated);
                StageOneBalanceTelemetry.Current?.End(health.IsDefeated ? "HP depleted" : "timeout");
                EnterSection(Section.Waltz);
                health.BeginHealthPool(spellHealth);
                spellDeadline = game.CombatRealTime + SpellDuration;
                game.Score.BeginSpell(ScoreManager.Encounter.EmeraldWaltz);
                StageOneBalanceTelemetry.Current?.Begin("Spell 1 / Emerald Crown Waltz", health, AttackName);
                return;
            }

            if (section == Section.Waltz)
            {
                AdvanceWaltz(delta);
                return;
            }

            AdvanceMovement(delta);
            untilVolley -= delta;
            if (untilVolley > 0f || skills.NovaFrame == Time.frameCount)
                return;

            switch (section)
            {
                case Section.Fan:
                    SangkaraPatterns.FeatherFan(emitter, transform.position, player.position, wave);
                    untilVolley += wave % 3 == 2 ? 1.1f : 0.43f;
                    break;
                case Section.Rain:
                    SangkaraPatterns.PeacockRain(emitter, wave, transform.position.x);
                    untilVolley += 1.04f;
                    break;
            }

            wave++;
        }

        private void AdvanceWaltz(float delta)
        {
            if (!ReachSpellAnchor(delta))
                return;

            bool allowFire = skills.NovaFrame != Time.frameCount;
            if (aimPending)
            {
                aimRemaining -= delta;
                if (aimRemaining <= 0f && allowFire)
                {
                    SangkaraPatterns.AimedFeathers(emitter, transform.position, lockedTarget, waltzAccent: true);
                    aimPending = false;
                }
            }

            untilVolley -= delta;
            if (untilVolley <= 0f && allowFire)
            {
                SangkaraPatterns.EmeraldCrownWaltz(emitter, transform.position, wave);
                if (wave % RingsPerAimedVolley == 1 && !aimPending)
                {
                    lockedTarget = player.position;
                    aimRemaining = FeatherWindup;
                    aimPending = true;
                }
                wave++;
                untilVolley += WaltzCadence;
            }

            UpdateAimCue(aimPending, lockedTarget);
        }

        private void AdvancePhaseTwoReward()
        {
            // Let any existing debug reward finish before offering the phase reward.
            if (upgrades.IsSelecting)
                return;
            if (!phaseTwoRewardOffered)
            {
                phaseTwoRewardOffered = true;
                if (upgrades.TryOpenReward())
                    return;
            }

            health.BeginHealthPool(phaseTwoHealth);
            phaseTwo = new SangkaraPhaseTwo(phaseTwoTuning, player.position);
            SetAttack(Section.PhaseTwo);
            StageOneBalanceTelemetry.Current?.Begin("Phase 2", health, AttackName, isPhaseTwo: true);
        }

        private void AdvancePhaseTwo(float delta)
        {
            if (health.IsDefeated || (phaseTwoTimeout > 0f && elapsed >= phaseTwoTimeout))
            {
                // Phase Two rotates attacks within one HP pool.
                game.Score.ResolveNormalEncounter(ScoreManager.Encounter.PhaseTwo, health.IsDefeated);
                StageOneBalanceTelemetry.Current?.End(health.IsDefeated ? "HP depleted" : "timeout");
                finalSpell = new SangkaraFinalSpell(mandalaPetals);
                EnterSection(Section.FinalSpell);
                health.BeginHealthPool(finalSpellHealth);
                spellDeadline = game.CombatRealTime + FinalSpellDuration;
                game.Score.BeginSpell(ScoreManager.Encounter.FinalSpell);
                StageOneBalanceTelemetry.Current?.Begin("Final Spell / Crown of a Thousand Feathers", health, AttackName);
                return;
            }

            bool reachedSpearPosition = false;
            if (phaseTwo.MovingToSpearPosition)
            {
                Vector3 position = transform.position;
                Vector2 target = motion.ArenaPoint(phaseTwo.SpearDestination);
                Vector2 next = motion.ApproachSpearPosition(position, target, delta);
                transform.position = new Vector3(next.x, next.y, position.z);
                reachedSpearPosition = (target - next).sqrMagnitude <= 0.08f * 0.08f;
            }
            else if (phaseTwo.HoldPosition)
                motion.Hold();
            else
                AdvanceMovement(delta);

            string previousAttack = phaseTwo.AttackName;
            phaseTwo.Advance(delta, skills.NovaFrame != Time.frameCount, emitter, transform.position,
                player.position, reachedSpearPosition);
            if (emitter.LastEmissionFrame == Time.frameCount)
                StageOneBalanceTelemetry.Current?.PhaseTwoEmission(previousAttack);
            if (phaseTwo.AttackName != previousAttack)
            {
                motion.Reposition();
                StageOneBalanceTelemetry.Current?.Pattern(phaseTwo.AttackName);
            }
            UpdateAimCue(phaseTwo.ShowAim, phaseTwo.LockedTarget);
        }

        private void AdvanceFinalSpell()
        {
            if (health.IsDefeated || SecondsRemaining <= 0f)
            {
                bool timedOut = !health.IsDefeated;
                game.Score.ResolveSpell(!timedOut);
                StageOneBalanceTelemetry.Current?.End(timedOut ? "timeout" : "HP depleted");
                SetAttack(Section.Finished);
                health.StopTakingDamage();
                aimMarker.enabled = false;
                phaseTwoAimLine.enabled = false;
                emitter.Clear();
                playerShots.Clear();
                game.CompleteRun(timedOut);
                return;
            }

            float delta = skills.EnemyDeltaTime;
            if (delta <= 0f || !game.CombatActive || !ReachSpellAnchor(delta))
                return;

            finalSpell.Advance(delta, skills.NovaFrame != Time.frameCount, emitter, transform.position,
                player.position, health.Health / health.MaxHealth);
            StageOneBalanceTelemetry.Current?.Pattern(finalSpell.SequenceName);
            UpdateAimCue(finalSpell.AimPending, finalSpell.LockedTarget);
        }

        private bool ReachSpellAnchor(float delta)
        {
            if (!spellAnchored)
            {
                Vector3 position = transform.position;
                Vector2 anchor = motion.SpellAnchor;
                Vector2 next = motion.ApproachSpellAnchor(position, anchor, delta);
                transform.position = new Vector3(next.x, next.y, position.z);
                spellAnchored = next.Equals(anchor);
                if (spellAnchored)
                    motion.Hold();
            }
            return spellAnchored;
        }

        private void AdvanceMovement(float delta)
        {
            Vector3 position = transform.position;
            Vector2 next = motion.Advance(position, delta);
            transform.position = new Vector3(next.x, next.y, position.z);
        }

        private void UpdateAimCue(bool showAim, Vector2 target)
        {
            bool visible = showAim && game.CombatActive;
            phaseTwoAimLine.enabled = visible;
            aimMarker.enabled = visible;
            if (!visible)
                return;

            phaseTwoAimLine.startColor = aimStartColor;
            phaseTwoAimLine.endColor = aimEndColor;
            phaseTwoAimLine.positionCount = 2;
            aimMarker.color = aimMarkerColor;
            Vector2 center = transform.position;
            Vector2 direction = (target - center).normalized;
            if (direction == Vector2.zero)
                direction = Vector2.down;
            aimMarker.transform.position = target;
            phaseTwoAimLine.SetPosition(0, center + direction * 0.7f);
            phaseTwoAimLine.SetPosition(1, center + direction * 2.6f);
        }

        private void SetAttack(Section next)
        {
            section = next;
            motion.Reposition();
            elapsed = 0f;
            wave = 0;
            untilVolley = 0.65f;
        }

        private void EnterSection(Section next)
        {
            SetAttack(next);
            spellAnchored = false;
            aimPending = false;
            aimMarker.enabled = false;
            phaseTwoAimLine.enabled = false;
            emitter.Dissolve();
            playerShots.Clear();
        }
    }
}
