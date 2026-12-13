using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageOnePlayerArt : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private GameObject focusMarker;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite idleSecond;
        [SerializeField] private PlayerShooter shooter;
        [SerializeField] private Sprite shoot;
        [SerializeField] private Sprite moveLeft;
        [SerializeField] private Sprite moveRight;
        [SerializeField] private Sprite focus;
        [SerializeField] private Sprite hit;
        [SerializeField] private SpriteRenderer effect;
        [SerializeField] private Sprite hitFlash;

        private float previousX;
        private int previousLives;
        private double hitUntil;
        private double shootUntil;
        private double effectStarted;
        private float effectDuration;
        private double recoveryStarted;
        private Color bodyTint;

        private void OnEnable()
        {
            previousX = transform.position.x;
            previousLives = game.LivesRemaining;
            hitUntil = 0d;
            shootUntil = 0d;
            recoveryStarted = game.VisualTime;
            bodyTint = body.color;
            effect.enabled = false;
        }

        private void OnDisable()
        {
            effect.enabled = false;
            body.color = bodyTint;
        }

        private void LateUpdate()
        {
            if (game.PauseBlockedThisFrame)
                return;
            double now = game.VisualTime;
            float dx = transform.position.x - previousX;
            previousX = transform.position.x;
            if (game.LivesRemaining < previousLives)
            {
                hitUntil = now + 0.22d;
                recoveryStarted = now;
                StartEffect();
            }
            previousLives = game.LivesRemaining;

            if (shooter != null && shooter.LastShotFrame == Time.frameCount)
                shootUntil = now + 0.065d;
            Sprite idleFrame = idleSecond != null && (int)(now * 4d) % 2 != 0 ? idleSecond : idle;
            body.sprite = now < hitUntil ? hit : focusMarker.activeSelf ? focus :
                shoot != null && game.CombatActive && now < shootUntil ? shoot :
                dx < -0.0001f ? moveLeft : dx > 0.0001f ? moveRight : idleFrame;
            float hitLight = .16f + .13f * Mathf.Cos((float)(now - recoveryStarted) * 22f);
            body.color = game.CombatActive && game.IsInvulnerable
                ? Color.Lerp(bodyTint, new Color32(246, 129, 129, 255), hitLight)
                : bodyTint;

            if (game.PresentationActive)
                effect.enabled = false;
            if (!effect.enabled)
                return;

            float progress = (float)((now - effectStarted) / effectDuration);
            effect.enabled = progress < 1f;
            effect.color = new Color(1f, 1f, 1f, 0.75f * Mathf.Clamp01(1f - progress));
            effect.transform.localScale = Vector3.one * Mathf.Lerp(0.7f, 1.6f, progress);
        }

        private void StartEffect()
        {
            effectStarted = game.VisualTime;
            effectDuration = 0.18f;
            effect.sprite = hitFlash;
            effect.color = new Color(1f, 1f, 1f, 0.75f);
            effect.transform.localScale = Vector3.one * 0.7f;
            effect.enabled = true;
        }
    }
}
