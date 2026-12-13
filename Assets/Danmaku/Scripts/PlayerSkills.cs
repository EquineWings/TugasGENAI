using UnityEngine;
using UnityEngine.InputSystem;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-80)]
    public sealed class PlayerSkills : MonoBehaviour
    {
        public enum Skill { ChronoVeil, FeatherNova, GuardiansGrace }
        internal enum ActivationState { Ready, CombatInactive, AlreadyActive, TimedSkillActive, InsufficientSp, Activated }

        private const double FeedbackDuration = 0.75d;
        private readonly (ActivationState State, double Expires)[] feedback = new (ActivationState, double)[3];

        [SerializeField] private GameManager game;
        [SerializeField] private SkillPoints points;
        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private BulletPool hostilePool;
        [SerializeField] private BossTarget bossTarget;
        [SerializeField] private SmallEnemyPool smallEnemyTargets;
        [SerializeField] private StageTwoWaves stageTwoTargets;
        [SerializeField, Min(0f)] private float novaDamage = 50f;

        private Skill? timedSkill;
        private double endTime;

        public float Remaining(Skill skill) => timedSkill == skill
            ? Mathf.Max(0f, (float)(endTime - game.CombatRealTime))
            : 0f;

        public int NovaFrame { get; private set; } = -1;

        public bool GraceActive => Remaining(Skill.GuardiansGrace) > 0f;
        public float EnemyDeltaTime { get; private set; }
        internal event System.Action<Skill> Activated;

        internal void SetBossTarget(BossTarget target) => bossTarget = target;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && !game.PauseBlockedThisFrame && !game.PresentationActive)
            {
                for (int i = 0; i < feedback.Length; i++)
                {
                    var skill = (Skill)i;
                    var (primary, alternate) = Bindings(skill);
                    if (keyboard[primary].wasPressedThisFrame || keyboard[alternate].wasPressedThisFrame)
                        TryActivate(skill);
                }
            }

            EnemyDeltaTime = game.CombatActive
                ? Time.deltaTime * (Remaining(Skill.ChronoVeil) > 0f ? 0.4f : 1f)
                : 0f;
        }

        public static string BindingLabel(Skill skill)
        {
            var (primary, alternate) = Bindings(skill);
            return $"{primary} / {alternate}";
        }

        private static (Key Primary, Key Alternate) Bindings(Skill skill) => skill switch
        {
            Skill.ChronoVeil => (Key.K, Key.C),
            Skill.FeatherNova => (Key.L, Key.X),
            Skill.GuardiansGrace => (Key.Space, Key.V),
            _ => throw new System.ArgumentOutOfRangeException(nameof(skill))
        };

        public int Cost(Skill skill)
        {
            int baseCost = skill switch
            {
                Skill.ChronoVeil => 35,
                Skill.FeatherNova => 50,
                Skill.GuardiansGrace => 45,
                _ => throw new System.ArgumentOutOfRangeException(nameof(skill))
            };
            return upgrades.DiscountedCost(baseCost);
        }

        public bool CanActivate(Skill skill) => Availability(skill) == ActivationState.Ready;

        internal ActivationState Availability(Skill skill)
        {
            if (!game.CombatActive)
                return ActivationState.CombatInactive;
            if (skill != Skill.FeatherNova && timedSkill.HasValue && Remaining(timedSkill.Value) > 0f)
                return timedSkill.Value == skill ? ActivationState.AlreadyActive : ActivationState.TimedSkillActive;
            return points.Current >= Cost(skill) ? ActivationState.Ready : ActivationState.InsufficientSp;
        }

        internal bool TryGetActivationFeedback(Skill skill, out ActivationState state)
        {
            var result = feedback[(int)skill];
            state = result.State;
            return game.VisualTime < result.Expires;
        }

        public bool TryActivate(Skill skill)
        {
            if (game.PauseBlockedThisFrame)
                return false;
            ActivationState state = Availability(skill);
            if (state != ActivationState.Ready)
                return ReportActivation(skill, state);
            if (!points.TrySpend(Cost(skill)))
                return ReportActivation(skill, ActivationState.InsufficientSp);

            StageOneBalanceTelemetry.Current?.Cast(skill);
            game.Score.RegisterSkillCast();
            if (skill == Skill.FeatherNova)
            {
                NovaFrame = Time.frameCount;
                hostilePool.Clear();
                if (bossTarget != null && bossTarget.isActiveAndEnabled)
                    bossTarget.TakeDamage(novaDamage);
                else if (smallEnemyTargets != null)
                    smallEnemyTargets.DamageAll(novaDamage);
                else if (stageTwoTargets != null)
                    stageTwoTargets.DamageAll(novaDamage);
            }
            else
            {
                timedSkill = skill;
                endTime = game.CombatRealTime + (skill == Skill.ChronoVeil ? 3d : 2d);
            }
            bool activated = ReportActivation(skill, ActivationState.Activated);
            Activated?.Invoke(skill);
            return activated;
        }

        private bool ReportActivation(Skill skill, ActivationState state)
        {
            feedback[(int)skill] = (state, game.VisualTime + FeedbackDuration);
            return state == ActivationState.Activated;
        }
    }
}
