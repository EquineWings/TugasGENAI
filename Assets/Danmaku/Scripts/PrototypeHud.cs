using UnityEngine;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed class PrototypeHud : MonoBehaviour
    {
        [SerializeField] private SkillPoints points;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private BossTarget boss;
        [SerializeField] private MaskableGraphic spLabel;
        [SerializeField] private Image spFill;
        [SerializeField] private MaskableGraphic bossLabel;
        [SerializeField] private RectTransform compactBossStrip;
        [SerializeField] private Image bossFill;
        [SerializeField] private SangkaraBossController encounter;
        [SerializeField] private StageOneWaves stageOne;
        [SerializeField] private StageTwoWaves stageTwo;
        [SerializeField] private MinaEncounter mina;
        [SerializeField] private MaskableGraphic spellBanner;
        [SerializeField] private GameManager game;
        [SerializeField] private MaskableGraphic scoreLabel;
        [SerializeField] private MaskableGraphic multiplierLabel;
        [SerializeField] private MaskableGraphic stageLabel;
        [SerializeField] private MaskableGraphic levelsLabel;
        [SerializeField] private MaskableGraphic[] skillLabels;
        [SerializeField] private CanvasGroup[] skillCards;
        [SerializeField] private MaskableGraphic minimalLivesLabel;
        [SerializeField] private Image[] lifeIcons;
        [SerializeField] private GameObject upgradePanel;
        [SerializeField] private Text[] upgradeLabels;

        private static readonly string[] SkillNames = { "Chrono Veil", "Feather Nova", "Guardian’s Grace" };
        private static readonly string[] ShortSkillNames = { "Chrono", "Nova", "Grace" };
        private static readonly string[] UpgradeNames = { "Damage", "Skill Efficiency", "Graze Range" };
        private static readonly string[] UpgradeDetails = { "shot damage", "SP cost", "graze radius" };

        private string[] skillBindings;
        private int[] displayedSkillCosts;
        private Color[] skillTextColors;
        private ScoreManager score;
        private int shownLives = -1;
        private bool MinimalSidebar => minimalLivesLabel != null;

        private void Awake()
        {
            skillBindings = new string[skillLabels.Length];
            displayedSkillCosts = new int[skillLabels.Length];
            skillTextColors = new Color[skillLabels.Length];
            for (int i = 0; i < skillLabels.Length; i++)
            {
                displayedSkillCosts[i] = -1;
                skillBindings[i] = PlayerSkills.BindingLabel((PlayerSkills.Skill)i);
                if (MinimalSidebar)
                    skillBindings[i] = skillBindings[i].Substring(skillBindings[i].LastIndexOf('/') + 1).Trim();
                skillTextColors[i] = skillLabels[i].color;
            }
        }

        private void OnEnable()
        {
            score = game.Score;
            score.ScoreChanged += UpdateScore;
            UpdateScore(score.CurrentScore);
        }

        private void OnDisable()
        {
            if (score != null)
                score.ScoreChanged -= UpdateScore;
        }

        private void UpdateScore(long value)
        {
            scoreLabel.SetCopy(compactBossStrip != null
                ? StageOneTypography.Score(value)
                : multiplierLabel == null
                ? $"Score  {value:N0}   ×{score.Multiplier:0.0}"
                : $"SCORE  {value:N0}");
            if (multiplierLabel != null)
                multiplierLabel.SetCopy(MinimalSidebar ? StageOneTypography.Number($"×{score.Multiplier:0.0}") :
                    $"Multiplier  ×{score.Multiplier:0.0}");
        }

        private void LateUpdate()
        {
            string sp = $"{points.Current} / {SkillPoints.Maximum}";
            spLabel.SetCopy($"SP  {(MinimalSidebar ? StageOneTypography.Number(sp) : sp)}");
            float spRatio = points.Current / (float)SkillPoints.Maximum;
            spFill.fillAmount = spRatio;
            if (MinimalSidebar)
            {
                spFill.rectTransform.anchorMax = new Vector2(spRatio, 1f);
                if (shownLives != game.LivesRemaining)
                {
                    shownLives = game.LivesRemaining;
                    minimalLivesLabel.SetCopy("LIVES");
                    for (int i = 0; i < lifeIcons.Length; i++)
                        lifeIcons[i].enabled = i < shownLives;
                }
            }
            UpdateEncounterStatus();
            bool compact = compactBossStrip != null;
            if (stageLabel != null && stageOne != null)
            {
                string wave = $"WAVE {stageOne.WaveNumber} / {stageOne.WaveCount}";
                stageLabel.SetCopy(MinimalSidebar ? $"STAGE 01 — WAVE {stageOne.WaveNumber}/{stageOne.WaveCount}" :
                    compact ? wave : $"STAGE 1  ·  {wave}\nEnemies  {stageOne.ActiveEnemies}");
            }
            if (stageLabel != null && stageTwo != null)
                stageLabel.SetCopy($"STAGE 02 — WAVE {stageTwo.WaveNumber}/{StageTwoWaves.WaveCount}");
            int damage = upgrades.Level(RunUpgrades.Branch.Damage);
            int efficiency = upgrades.Level(RunUpgrades.Branch.Efficiency);
            int graze = upgrades.Level(RunUpgrades.Branch.GrazeRange);
            int max = RunUpgrades.MaxLevel;
            levelsLabel.SetCopy(compact
                ? $"DMG {damage}/{max}   EFF {efficiency}/{max}   GRZ {graze}/{max}"
                : $"Damage  {damage}/{max}\nSkill Efficiency  {efficiency}/{max}\nGraze Range  {graze}/{max}");

            for (int i = 0; i < skillLabels.Length; i++)
            {
                UpdateSkillCard(i);
            }

            bool showUpgradePanel = game.IsPlaying && upgrades.IsSelecting;
            if (upgradePanel.activeSelf != showUpgradePanel)
                upgradePanel.SetActive(showUpgradePanel);
            if (!showUpgradePanel)
                return;

            for (int i = 0; i < upgradeLabels.Length; i++)
            {
                int level = upgrades.Level((RunUpgrades.Branch)i);
                string detail = level < RunUpgrades.MaxLevel
                    ? $"{(i == 0 ? "+" : i == 1 ? "−" : "+")}{(i == 0 ? 15 : 10)}% {UpgradeDetails[i]} per level"
                    : "Maximum level";
                upgradeLabels[i].text = $"{i + 1}  {UpgradeNames[i]}  [{level}/{RunUpgrades.MaxLevel}]\n{detail}";
            }
        }

        private void UpdateEncounterStatus()
        {
            if (stageTwo != null)
            {
                var target = mina != null && mina.Active ? mina.Target : null;
                UpdateBossMeter(target);
                if (target != null && game.CombatActive)
                {
                    string phase = mina.IsMidboss ? "MIDBOSS" : $"PHASE {mina.Phase}";
                    UpdateCompactBossText(phase, CompactHp(target),
                        mina.Fighting ? $"{mina.Attack}\n{CompactTimer(mina.Seconds)}" : "Retreating");
                    bossLabel.SetCopy($"{MinaEncounter.BossName}  ·  {phase}   HP  {Mathf.CeilToInt(target.Health)} / {Mathf.CeilToInt(target.MaxHealth)}");
                }
                return;
            }
            if (bossLabel == null || spellBanner == null)
            {
                UpdateBossMeter(null);
                if (bossLabel != null)
                    bossLabel.SetCopy(string.Empty);
                if (spellBanner != null)
                    spellBanner.enabled = false;
                return;
            }

            if (stageOne != null && game.StageComplete)
            {
                UpdateBossMeter(null);
                bossLabel.SetCopy("STAGE 1 CLEAR");
                spellBanner.enabled = false;
                return;
            }

            if (stageOne != null && (encounter == null || !encounter.gameObject.activeInHierarchy))
            {
                if (TryUpdateMidbossStatus(stageOne.CurrentMidboss))
                    return;

                UpdateBossMeter(null);
                bossLabel.SetCopy(stageLabel != null ? string.Empty :
                    $"STAGE 1 · WAVE {stageOne.WaveNumber} / {stageOne.WaveCount}\nEnemies  {stageOne.ActiveEnemies}");
                spellBanner.enabled = false;
                return;
            }

            if (boss == null || encounter == null || !encounter.isActiveAndEnabled)
            {
                UpdateBossMeter(null);
                bossLabel.SetCopy(string.Empty);
                spellBanner.enabled = false;
                return;
            }

            UpdateBossMeter(boss);
            string healthText = $"HP  {Mathf.CeilToInt(boss.Health)} / {Mathf.CeilToInt(boss.MaxHealth)}";
            if (encounter.PhaseTwoSecondsRemaining > 0f)
                healthText += $"  ·  {Mathf.CeilToInt(encounter.PhaseTwoSecondsRemaining)}s";
            if (compactBossStrip != null)
            {
                string attack = encounter.IsSpell
                    ? $"{encounter.SpellName}\n{CompactTimer(encounter.SecondsRemaining)}"
                    : encounter.AttackName;
                string compactHealth = CompactHp(boss);
                if (encounter.PhaseTwoSecondsRemaining > 0f)
                    compactHealth += $"  ·  {CompactTimer(encounter.PhaseTwoSecondsRemaining)}";
                UpdateCompactBossText($"PHASE {encounter.Phase}", compactHealth, attack);
                return;
            }

            string sectionDetails = game.Victory ? "Victory" : game.TimedOut ? "Timed out clear"
                : encounter.Phase == 2 && !encounter.IsInPhaseTwo && !encounter.IsFinalSpell
                    ? encounter.AttackName
                    : $"{healthText}\n{encounter.AttackName}";
            bossLabel.SetCopy($"{StageOneFlow.BossName}  ·  PHASE {encounter.Phase}\n{sectionDetails}");
            spellBanner.enabled = game.IsPlaying && encounter.IsSpell && !upgrades.IsSelecting && !game.PresentationActive;
            if (spellBanner.enabled)
            {
                spellBanner.SetCopy($"{encounter.SpellName}\n{healthText}  ·  {Mathf.CeilToInt(encounter.SecondsRemaining)}s");
            }
        }

        private bool TryUpdateMidbossStatus(SangkaraMidboss midboss)
        {
            // The wave scheduler exposes the pending encounter before its inactive object runs Awake.
            if (midboss == null || !midboss.isActiveAndEnabled || midboss.IsFinished || game.PresentationActive)
                return false;
            BossTarget target = midboss.Target;
            if (target == null)
                return false;

            UpdateBossMeter(target);
            string hp = $"HP  {Mathf.CeilToInt(target.Health)} / {Mathf.CeilToInt(target.MaxHealth)}";
            string status = midboss.IsFighting ? "Guardian’s Warning" :
                midboss.IsRetreating ? $"{StageOneFlow.BossName} retreats" : $"{StageOneFlow.BossName} approaches";
            if (compactBossStrip != null)
            {
                string attack = midboss.IsFighting ? $"{status}  ·  {CompactTimer(midboss.SecondsRemaining)}" : status;
                UpdateCompactBossText("MIDBOSS", CompactHp(target), attack);
                return true;
            }

            bossLabel.SetCopy($"{StageOneFlow.BossName}  ·  MIDBOSS\n{hp}\n{status}");
            spellBanner.enabled = game.IsPlaying && !upgrades.IsSelecting;
            if (spellBanner.enabled)
            {
                spellBanner.SetCopy(midboss.IsFighting
                    ? $"{status}\n{hp}  ·  {Mathf.CeilToInt(midboss.SecondsRemaining)}s"
                    : status);
            }
            return true;
        }

        private void UpdateCompactBossText(string section, string health, string attack)
        {
            bossLabel.SetCopy($"{StageOneFlow.BossName}  ·  {section}   {health}");
            spellBanner.enabled = compactBossStrip.gameObject.activeSelf;
            if (spellBanner.enabled)
                spellBanner.SetCopy(attack);
        }

        private static string CompactHp(BossTarget target) =>
            $"HP  {StageOneTypography.Number($"{Mathf.CeilToInt(target.Health)} / {Mathf.CeilToInt(target.MaxHealth)}")}";

        private static string CompactTimer(float seconds) => StageOneTypography.Number($"{Mathf.CeilToInt(seconds)}s");

        private void UpdateBossMeter(BossTarget target)
        {
            if (bossFill == null)
                return;

            bool visible = target != null && game.IsPlaying && !game.PresentationActive;
            if (compactBossStrip != null)
            {
                visible &= !upgrades.IsSelecting;
                if (compactBossStrip.gameObject.activeSelf != visible)
                    compactBossStrip.gameObject.SetActive(visible);
            }
            GameObject meter = bossFill.transform.parent.gameObject;
            if (meter.activeSelf != visible)
                meter.SetActive(visible);
            if (visible)
                bossFill.fillAmount = Mathf.Clamp01(target.Health / target.MaxHealth);
        }

        private void UpdateSkillCard(int index)
        {
            var skill = (PlayerSkills.Skill)index;
            int cost = skills.Cost(skill);
            float remaining = skills.Remaining(skill);
            var availability = skills.Availability(skill);
            bool ready = availability == PlayerSkills.ActivationState.Ready;
            bool showFeedback = skills.TryGetActivationFeedback(skill, out var result);
            bool activated = result == PlayerSkills.ActivationState.Activated;

            if (MinimalSidebar)
            {
                var rowLabel = skillLabels[index];
                if (displayedSkillCosts[index] != cost)
                {
                    displayedSkillCosts[index] = cost;
                    rowLabel.SetCopy($"{ShortSkillNames[index]}<pos=82>{skillBindings[index]}<pos=111>{StageOneTypography.Number(cost.ToString())} SP");
                }
                rowLabel.color = remaining > 0f || (showFeedback && activated)
                    ? new Color32(251, 185, 84, 255)
                    : showFeedback ? new Color32(237, 128, 153, 255) : skillTextColors[index];
                skillCards[index].alpha = showFeedback || ready || remaining > 0f ? 1f : 0.64f;
                return;
            }

            string status;
            if (remaining > 0f)
            {
                float time = Mathf.Ceil(remaining * 10f) * 0.1f;
                string active = showFeedback && result == PlayerSkills.ActivationState.AlreadyActive
                    ? "Already active" : "Active";
                status = $"{active}  ·  {time:0.0}s";
            }
            else
            {
                status = availability switch
                {
                    PlayerSkills.ActivationState.Ready => "Ready",
                    PlayerSkills.ActivationState.InsufficientSp => $"Need {cost - points.Current} more SP",
                    PlayerSkills.ActivationState.TimedSkillActive => "Other timed skill active",
                    _ => game.IsPlaying ? "Combat paused" : "Combat ended"
                };

                if (showFeedback)
                {
                    if (activated)
                        status = $"Cast  ·  {status}";
                    else if (result != availability)
                        status = $"Blocked  ·  {status}";
                }
            }

            MaskableGraphic label = skillLabels[index];
            label.SetCopy(compactBossStrip != null
                ? $"<size=16><b>{SkillNames[index]}</b></size>\n{skillBindings[index]}  ·  {cost} SP\n{status}"
                : $"{SkillNames[index]}\n{skillBindings[index]}  ·  {cost} SP\n{status}");
            label.color = showFeedback
                ? activated ? new Color32(236, 255, 219, 255) : new Color32(255, 207, 151, 255)
                : skillTextColors[index];
            skillCards[index].alpha = showFeedback || ready || remaining > 0f ? 1f : 0.65f;
        }
    }
}
