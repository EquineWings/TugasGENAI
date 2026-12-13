using UnityEngine;
using UnityEngine.InputSystem;

namespace CrownOfFeathers.Danmaku
{
    public sealed class PlayerShooter : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private BulletPool pool;
        [SerializeField, Min(0.01f)] private float shotInterval = 0.1f;
        [SerializeField, Min(0.01f)] private float shotSpeed = 18f;

        [SerializeField] private RunUpgrades upgrades;
        [SerializeField, Min(0f)] private float baseDamage = 5f;

        private float shotCooldown;
        private bool needsRelease;
        internal int LastShotFrame { get; private set; } = -1;
        internal Vector2 LastShotOrigin { get; private set; }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            bool shooting = keyboard != null && (keyboard.jKey.isPressed || keyboard.zKey.isPressed);
            if (game.PauseBlockedThisFrame || game.PresentationActive || game.PresentationEndedThisFrame)
            {
                needsRelease = shooting;
                return;
            }

            if (!shooting)
                needsRelease = false;
            if (!game.CombatActive)
                return;

            shotCooldown -= Time.deltaTime;
            if (!shooting || needsRelease || shotCooldown > 0f)
                return;

            Vector2 origin = (Vector2)transform.position + Vector2.up * 0.35f;
            pool.Spawn(origin, Vector2.up * shotSpeed, baseDamage * upgrades.DamageMultiplier);
            LastShotOrigin = origin;
            LastShotFrame = Time.frameCount;
            shotCooldown = shotInterval;
        }
    }
}
