using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class BossTarget : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 300f;
        [SerializeField, Min(0.01f)] private float hitRadius = 0.55f;

        private bool acceptsDamage = true;
        internal static event System.Action<BossTarget> Damaged;
        internal static event System.Action<BossTarget, Vector2> ProjectileImpacted;

        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public bool IsDefeated => Health <= 0f;
        public Vector2 PreviousPosition { get; private set; }

        private void Awake()
        {
            ResetHealth();
            CapturePosition();
        }

        internal void CapturePosition() => PreviousPosition = transform.position;
        internal void SetHitRadius(float radius) => hitRadius = radius;

        internal void ResetHealth() => BeginHealthPool(maxHealth);

        internal void BeginHealthPool(float amount)
        {
            MaxHealth = amount;
            Health = amount;

            acceptsDamage = true;
        }

        internal void StopTakingDamage() => acceptsDamage = false;

        public void TakeDamage(float damage)
        {
            if (!acceptsDamage)
                return;

            float before = Health;
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, damage));
            if (Health < before)
                Damaged?.Invoke(this);
        }

        internal bool CheckShot(Bullet bullet, Vector2 previousBulletPosition)
        {
            if (!acceptsDamage || IsDefeated)
                return false;

            float contactRadius = hitRadius + bullet.Radius;
            float distanceSquared = Bullet.SweptDistanceSquared(
                previousBulletPosition - PreviousPosition, bullet.Position - (Vector2)transform.position);
            if (distanceSquared > contactRadius * contactRadius)
                return false;

            TakeDamage(bullet.Damage);
            ProjectileImpacted?.Invoke(this, (previousBulletPosition + bullet.Position) * 0.5f);
            return true;
        }
    }
}
