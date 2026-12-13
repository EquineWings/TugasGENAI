using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-60)]
    public sealed class GrazeDetector : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField, Min(0f)] private float hitRadius = 3f / GameManager.PixelsPerUnit;
        [SerializeField, Min(0f)] private float grazeRadius = 19.5f / GameManager.PixelsPerUnit;

        [SerializeField] private RunUpgrades upgrades;

        private Vector2 previousPlayerPosition;
        internal event System.Action<Bullet> ContactBlocked;
        internal event System.Action<Vector2> ProjectileGrazed;

        private void Update()
        {
            previousPlayerPosition = transform.position;
        }

        public bool CheckBullet(Bullet bullet, Vector2 previousBulletPosition)
        {
            if (!game.CombatActive)
                return false;

            // Sweep relative to the player to catch contacts between rendered frames.
            Vector2 start = previousBulletPosition - previousPlayerPosition;
            Vector2 end = bullet.Position - (Vector2)transform.position;
            float distanceSquared = Bullet.SweptDistanceSquared(start, end);
            float contactRadius = hitRadius + bullet.Radius;
            if (distanceSquared <= contactRadius * contactRadius)
            {
                bool hit = game.TryTakeHit();
                if (!hit)
                    ContactBlocked?.Invoke(bullet);
                return hit;
            }

            float nearRadius = grazeRadius * upgrades.GrazeMultiplier + bullet.Radius;
            if (!bullet.WasGrazed && distanceSquared <= nearRadius * nearRadius)
            {
                bullet.MarkGrazed();
                game.AddGraze();
                ProjectileGrazed?.Invoke(bullet.Position);
            }

            return false;
        }
    }
}
