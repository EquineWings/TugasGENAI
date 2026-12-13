using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageOneBossArt : MonoBehaviour
    {
        [SerializeField] private BossTarget target;
        [SerializeField] private SangkaraBossController encounter;
        [SerializeField] private MinaEncounter mina;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite idleSecond;
        [SerializeField] private Sprite moveLeft;
        [SerializeField] private Sprite moveRight;
        [SerializeField] private Sprite cast;
        [SerializeField] private BulletEmitter emitter;
        [SerializeField] private Sprite hit;
        [SerializeField] private SpriteRenderer crest;
        [SerializeField] private SpriteRenderer spellAccent;

        private float previousHealth;
        private float previousX;
        private double hitUntil;
        private double castUntil;
        private string activeSpell;
        private double accentStarted;
        private double defeatStarted = -1d;
        private GameManager game;

        private void Awake() => game = FindFirstObjectByType<GameManager>();

        private void OnEnable()
        {
            previousHealth = target.Health;
            previousX = transform.position.x;
            hitUntil = 0d;
            castUntil = 0d;
            activeSpell = null;
            defeatStarted = -1d;
            body.color = Color.white;
            body.sprite = idle;
            SetSpellVisible(false);
        }

        private void OnDisable() => SetSpellVisible(false);

        internal void FadeDefeat() => defeatStarted = game.GameplayScaledTime;

        private void LateUpdate()
        {
            if (game.PauseBlockedThisFrame)
                return;
            double now = game.VisualTime;
            if (target.Health < previousHealth)
                hitUntil = now + 0.12d;
            previousHealth = target.Health;
            float dx = transform.position.x - previousX;
            previousX = transform.position.x;
            if (emitter != null && emitter.LastEmissionFrame == Time.frameCount)
                castUntil = now + 0.16d;
            Sprite idleFrame = idleSecond != null && (int)(now * 3d) % 2 != 0 ? idleSecond : idle;
            body.sprite = now < hitUntil ? hit : cast != null && now < castUntil ? cast :
                dx < -0.0001f && moveLeft != null ? moveLeft : dx > 0.0001f && moveRight != null ? moveRight : idleFrame;
            if (defeatStarted >= 0d)
                body.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((float)((game.GameplayScaledTime - defeatStarted) / 0.38d)));

            if (encounter == null && mina == null)
                return;

            string spell = mina != null ? (mina.IsSpell ? mina.Attack : null) :
                (encounter.IsSpell ? encounter.SpellName : null);
            if (spell != activeSpell)
            {
                activeSpell = spell;
                accentStarted = now;
            }

            bool show = spell != null && !target.IsDefeated;
            // Mina already presents her mechanical clock face on this layer.
            crest.enabled = mina == null && show && now - accentStarted < 0.65d;
            float progress = (float)((now - accentStarted) / 0.35d);
            spellAccent.enabled = show && progress < 1f;
            if (spellAccent.enabled)
            {
                Color tint = mina != null ? StageTwoFire.Green : StageOneTypography.Gold;
                tint.a = .60f * (1f - progress);
                spellAccent.color = tint;
                spellAccent.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 2f, progress);
            }
        }

        private void SetSpellVisible(bool visible)
        {
            if (crest != null)
                crest.enabled = visible;
            if (spellAccent != null)
                spellAccent.enabled = visible;
        }
    }
}
