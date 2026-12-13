using TMPro;
using UnityEngine;
using Sound = CrownOfFeathers.Danmaku.StageAudioSettings.Cue;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageOneCombatFeedback : MonoBehaviour
    {
        private const int Capacity = 32;
        private const int AccentCapacity = 8;
        private const float TitleDuration = 1.05f;
        private static readonly int FlashOpacity = Shader.PropertyToID("_FlashOpacity");
        private static readonly Color Cyan = new Color32(143, 211, 255, 255);
        private static readonly Color Gold = new Color32(251, 185, 84, 255);
        private static readonly Color Emerald = new Color32(48, 225, 185, 255);
        private static readonly Color Violet = new Color32(168, 132, 243, 255);

        [SerializeField] private GameManager game;
        [SerializeField] private RunUpgrades upgrades;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private PlayerShooter shooter;
        [SerializeField] private GrazeDetector detector;
        [SerializeField] private SmallEnemyPool enemies;
        [SerializeField] private StageTwoWaves stageTwoEnemies;
        [SerializeField] private MinaEncounter mina;
        [SerializeField] private GameObject focusMarker;
        [SerializeField] private SangkaraBossController mainBoss;
        [SerializeField] private SangkaraMidboss midboss;
        [SerializeField] private SpriteRenderer mainVisual;
        [SerializeField] private SpriteRenderer midVisual;
        [SerializeField] private SpriteRenderer playerVisual;
        [SerializeField] private SpriteRenderer focusAura;
        [SerializeField] private SpriteRenderer graceAura;
        [SerializeField] private SpriteRenderer chronoTint;
        [SerializeField] private TMP_Text spellTitle;
        [SerializeField] private Shader silhouetteShader;
        [SerializeField] private Sprite muzzle;
        [SerializeField] private Sprite impact;
        [SerializeField] private Sprite burst;
        [SerializeField] private Sprite pulse;
        [SerializeField] private Sprite featherArc;
        [SerializeField] private Sprite phaseSpark;

        [Header("Optional combat audio")]
        [SerializeField] private AudioClip shotSound;
        [SerializeField] private AudioClip impactSound;
        [SerializeField] private AudioClip defeatSound;
        [SerializeField] private AudioClip grazeSound;
        [SerializeField] private AudioClip skillSound;
        [SerializeField] private AudioClip spellSound;

        private struct Cue
        {
            public SpriteRenderer Renderer;
            public Transform Follow;
            public Vector3 Scale;
            public Color Color;
            public float Age;
            public float Duration;
            public float Expansion;
            public bool Silhouette;
        }

        private readonly Cue[] cues = new Cue[Capacity];
        private Material silhouetteMaterial;
        private MaterialPropertyBlock properties;
        private int cursor;
        private int accentCursor;
        private int seenShot = -1;
        private int lastPhase = 1;
        private string lastSpell;
        private float titleRemaining;
        private double mainFlashAt;
        private double midFlashAt;
        private bool focusWasActive;
        private bool chronoWasActive;
        private Color focusTint;
        private Color chronoColor;
        private float focusOpacity, chronoOpacity;

        private void Awake()
        {
            if (silhouetteShader != null)
                silhouetteMaterial = new Material(silhouetteShader);
            focusTint = focusAura.color;
            chronoColor = chronoTint.color;
            properties = new MaterialPropertyBlock();
            for (int i = 0; i < cues.Length; i++)
            {
                var renderer = new GameObject("Combat Cue", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                renderer.transform.SetParent(transform, false);
                renderer.sortingLayerID = playerVisual.sortingLayerID;
                renderer.sortingOrder = 3;
                renderer.enabled = false;
                cues[i].Renderer = renderer;
            }
        }

        private void OnEnable()
        {
            game.BossEncounterEnded += OnBossEncounterEnded;
            detector.ProjectileGrazed += OnGraze;
            skills.Activated += OnSkill;
            detector.ContactBlocked += OnBlocked;
            if (enemies != null) enemies.EnemyDefeated += OnEnemyDefeated;
            if (stageTwoEnemies != null) stageTwoEnemies.EnemyDefeated += OnEnemyDefeated;
            BossTarget.Damaged += OnDamage;
            BossTarget.ProjectileImpacted += OnImpact;
        }

        private void OnDisable()
        {
            game.BossEncounterEnded -= OnBossEncounterEnded;
            detector.ProjectileGrazed -= OnGraze;
            skills.Activated -= OnSkill;
            detector.ContactBlocked -= OnBlocked;
            if (enemies != null) enemies.EnemyDefeated -= OnEnemyDefeated;
            if (stageTwoEnemies != null) stageTwoEnemies.EnemyDefeated -= OnEnemyDefeated;
            BossTarget.Damaged -= OnDamage;
            BossTarget.ProjectileImpacted -= OnImpact;
            if (focusAura != null)
                focusAura.enabled = false;
            if (graceAura != null)
                graceAura.enabled = false;
            if (chronoTint != null)
                chronoTint.enabled = false;
            ClearTransient();
        }

        private void OnDestroy()
        {
            if (silhouetteMaterial != null)
                Destroy(silhouetteMaterial);
        }

        private void LateUpdate()
        {
            if (game.PauseBlockedThisFrame)
                return;
            bool paused = game.PresentationActive || upgrades.IsSelecting;
            bool combat = game.CombatActive;
            bool focused = combat && focusMarker.activeSelf;
            bool chrono = skills.Remaining(PlayerSkills.Skill.ChronoVeil) > 0f;
            graceAura.enabled = combat && skills.GraceActive;
            if (combat)
            {
                if (focused && !focusWasActive)
                    StageAudioManager.Play(Sound.FocusOn);
                if (!chrono && chronoWasActive)
                {
                    Spawn(pulse, playerVisual.transform.position, .22f, .86f, 1.52f, Violet, accent: true);
                    StageAudioManager.Play(Sound.ChronoEnd);
                }
                focusWasActive = focused;
                chronoWasActive = chrono;
            }
            FadeAura(focusAura, focusTint, ref focusOpacity, focused, combat);
            FadeAura(chronoTint, chronoColor, ref chronoOpacity, combat && chrono, combat);
            if (paused)
            {
                ClearTransient();
                return;
            }

            if (combat && shooter.LastShotFrame == Time.frameCount && seenShot != Time.frameCount)
            {
                seenShot = Time.frameCount;
                Spawn(muzzle, shooter.LastShotOrigin, .055f, .42f, 1.10f, new Color(1f, 1f, 1f, .62f));
                StageAudioManager.Play(Sound.PlayerShot, shotSound);
            }

            if (combat && ((mina != null && mina.Fighting) || (mainBoss != null && mainBoss.isActiveAndEnabled)))
                UpdateBossPresentation();
            if (titleRemaining > 0f)
            {
                titleRemaining -= Time.unscaledDeltaTime;
                spellTitle.enabled = titleRemaining > 0f;
                spellTitle.alpha = Mathf.Clamp01(Mathf.Min((TitleDuration - titleRemaining) / .16f, titleRemaining / .28f));
            }
            for (int i = 0; i < cues.Length; i++)
                Tick(ref cues[i], Time.deltaTime);
        }

        private static void FadeAura(SpriteRenderer aura, Color tint, ref float opacity, bool target, bool combat)
        {
            opacity = combat ? Mathf.MoveTowards(opacity, target ? 1f : 0f, Time.unscaledDeltaTime * 11f) : 0f;
            aura.enabled = opacity > 0f;
            tint.a *= opacity;
            aura.color = tint;
        }

        private void ClearTransient()
        {
            if (spellTitle != null)
                spellTitle.enabled = false;
            titleRemaining = 0f;
            for (int i = 0; i < cues.Length; i++)
            {
                if (cues[i].Renderer != null)
                    cues[i].Renderer.enabled = false;
            }
        }

        private void UpdateBossPresentation()
        {
            int phase = mina != null ? mina.Phase : mainBoss.Phase;
            if ((mina != null ? phase == 2 : mainBoss.IsInPhaseTwo) && lastPhase != phase)
            {
                lastPhase = phase;
                Spawn(phaseSpark, (mina != null ? mina.transform : mainBoss.transform).position, .32f, 1.3f, 1.65f,
                    mina != null ? Violet : Gold, accent: true);
                StageAudioManager.Play(Sound.BossPhaseTransition);
            }
            string spell = mina != null ? (mina.IsSpell ? mina.Attack : null) :
                (mainBoss.IsSpell ? mainBoss.SpellName : null);
            if (spell == lastSpell)
                return;

            lastSpell = spell;
            if (spell == null)
                return;
            spellTitle.text = spell;
            spellTitle.color = mina != null ? Violet : Gold;
            spellTitle.alpha = 0f;
            spellTitle.enabled = true;
            titleRemaining = TitleDuration;
            StageAudioManager.Play(Sound.SpellActivation, spellSound);
        }

        private void OnImpact(BossTarget target, Vector2 point)
        {
            if (target.gameObject.scene != gameObject.scene)
                return;
            Spawn(impact, point, .10f, .37f, 1.2f, new Color(1f, 1f, 1f, .72f));
            bool boss = (mina != null && target == mina.Target) || (mainBoss != null && target.transform == mainBoss.transform) ||
                (midboss != null && target.transform == midboss.transform);
            StageAudioManager.Play(boss ? Sound.BossImpact : Sound.ShotImpact, impactSound);
        }

        private void OnDamage(BossTarget target)
        {
            if (target.gameObject.scene != gameObject.scene)
                return;
            bool minaTarget = mina != null && target == mina.Target;
            bool main = minaTarget || (mainBoss != null && target.transform == mainBoss.transform);
            bool mid = midboss != null && target.transform == midboss.transform;
            if (main || mid)
            {
                if (target.IsDefeated && (minaTarget ? mina.IsMidboss : mid && midboss.IsFighting))
                {
                    Spawn(burst, target.transform.position, .32f, 1.5f, 2.2f, minaTarget ? Gold : Cyan, accent: true);
                    StageAudioManager.Play(Sound.BossDefeat);
                    return;
                }

                ref double next = ref (main ? ref mainFlashAt : ref midFlashAt);
                if (game.GameplayScaledTime < next)
                    return;
                next = game.GameplayScaledTime + .17d;
                Flash(main ? mainVisual : midVisual, .065f);
            }
            else if (!target.IsDefeated)
            {
                var enemy = target.GetComponent<SmallEnemy>();
                if (enemy != null)
                {
                    Flash(enemy.GetComponentInChildren<SpriteRenderer>(), .07f);
                    StageAudioManager.Play(Sound.EnemyDamage);
                }
                else if (stageTwoEnemies != null && target.transform.parent == stageTwoEnemies.transform)
                {
                    Flash(target.GetComponent<SpriteRenderer>(), .07f);
                    StageAudioManager.Play(Sound.EnemyDamage);
                }
            }
        }

        private void OnBossEncounterEnded(bool timedOut)
        {
            SpriteRenderer visual = mainVisual;
            Transform boss = mina != null ? mina.transform : mainBoss != null ? mainBoss.transform : null;
            if (boss == null)
                return;

            Color accent = mina != null ? Emerald : Gold;
            Spawn(burst, boss.position, .32f, timedOut ? .90f : 1.5f, 2.1f, accent, accent: true);
            Spawn(mina != null ? pulse : featherArc, boss.position, .38f, 1.3f, 2.1f, accent, accent: true);
            StageAudioManager.Play(timedOut ? Sound.BossPhaseTransition : Sound.BossDefeat);
            if (!timedOut && visual != null && boss.TryGetComponent<StageOneBossArt>(out var art))
                art.FadeDefeat();
        }

        private void OnEnemyDefeated(SmallEnemy.Kind kind, Vector2 point)
        {
            bool elite = kind == SmallEnemy.Kind.CrownSentinel;
            Spawn(burst, point, elite ? .23f : .15f, elite ? .84f : .50f, 1.65f,
                stageTwoEnemies != null ? Emerald : Cyan);
            if (elite)
                Spawn(phaseSpark, point, .24f, .72f, 1.25f, Gold);
            StageAudioManager.Play(Sound.EnemyDefeat, defeatSound);
        }

        private void OnGraze(Vector2 point)
        {
            Vector2 origin = detector.transform.position;
            Vector2 side = point - origin;
            Vector2 offset = side.sqrMagnitude > .0001f ? side.normalized * .30f : Vector2.right * .30f;
            Spawn(impact, origin + offset, .13f, .30f, 1.3f, Cyan);
            StageAudioManager.Play(Sound.Graze, grazeSound);
        }

        private void OnSkill(PlayerSkills.Skill skill)
        {
            Vector2 origin = detector.transform.position;
            if (skill == PlayerSkills.Skill.ChronoVeil)
                Spawn(pulse, origin, .26f, .85f, 2.35f, Violet, accent: true);
            else if (skill == PlayerSkills.Skill.FeatherNova)
                Spawn(featherArc, origin, .30f, 1.2f, 4.2f, new Color(1f, .76f, .51f, .76f), accent: true);
            else
                Spawn(graceAura.sprite, origin, .20f, 1.03f, 1.24f, Cyan, accent: true);
            StageAudioManager.Play(skill switch
            {
                PlayerSkills.Skill.ChronoVeil => Sound.ChronoVeil,
                PlayerSkills.Skill.FeatherNova => Sound.FeatherNova,
                _ => Sound.GuardiansGrace
            }, skillSound);
        }

        private void OnBlocked(Bullet bullet)
        {
            if (skills.GraceActive && bullet.TryMarkGraceBlock())
            {
                Spawn(impact, bullet.Position, .11f, .45f, 1.4f, Cyan);
                StageAudioManager.Play(Sound.GraceBlock);
            }
        }

        private void Flash(SpriteRenderer source, float duration)
        {
            if (source == null || !source.enabled || silhouetteMaterial == null)
                return;
            Spawn(source.sprite, source.transform.position, duration, 1f, 1f,
                new Color(1f, 1f, 1f, .55f), source);
        }

        private void Spawn(Sprite sprite, Vector2 point, float duration, float scale, float expansion, Color tint,
            SpriteRenderer silhouette = null, bool accent = false)
        {
            if (sprite == null)
                return;
            int slot = accent ? Capacity - AccentCapacity + accentCursor : cursor;
            if (accent)
                accentCursor = (accentCursor + 1) % AccentCapacity;
            else
                cursor = (cursor + 1) % (Capacity - AccentCapacity);
            ref Cue cue = ref cues[slot];
            var renderer = cue.Renderer;
            if (cue.Silhouette)
                renderer.SetPropertyBlock(null);
            cue.Follow = silhouette != null ? silhouette.transform : null;
            cue.Scale = cue.Follow != null ? cue.Follow.lossyScale : Vector3.one * scale;
            cue.Color = tint;
            cue.Age = 0f;
            cue.Duration = duration;
            cue.Expansion = expansion;
            cue.Silhouette = silhouette != null;
            renderer.sprite = sprite;
            renderer.sharedMaterial = cue.Silhouette ? silhouetteMaterial : playerVisual.sharedMaterial;
            renderer.transform.position = point;
            renderer.transform.rotation = cue.Follow != null ? cue.Follow.rotation : Quaternion.identity;
            renderer.transform.localScale = cue.Scale;
            renderer.flipX = silhouette != null && silhouette.flipX;
            renderer.flipY = silhouette != null && silhouette.flipY;
            renderer.enabled = true;
            ApplyTint(ref cue, 1f);
        }

        private void Tick(ref Cue cue, float delta)
        {
            var renderer = cue.Renderer;
            if (!renderer.enabled)
                return;
            cue.Age += delta;
            float progress = cue.Age / cue.Duration;
            if (progress >= 1f || (cue.Follow != null && !cue.Follow.gameObject.activeInHierarchy))
            {
                renderer.enabled = false;
                return;
            }
            if (cue.Follow != null)
                renderer.transform.position = cue.Follow.position;
            renderer.transform.localScale = cue.Scale * Mathf.Lerp(1f, cue.Expansion, progress);
            ApplyTint(ref cue, 1f - progress);
        }

        private void ApplyTint(ref Cue cue, float alpha)
        {
            Color color = cue.Color;
            color.a *= alpha;
            cue.Renderer.color = color;
            if (cue.Silhouette)
            {
                properties.SetFloat(FlashOpacity, color.a);
                cue.Renderer.SetPropertyBlock(properties);
            }
        }

    }
}
