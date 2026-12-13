using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class BulletEmitter : MonoBehaviour
    {
        [SerializeField] private BulletPool pool;
        internal int LastEmissionFrame { get; private set; } = -1;

        public void Fire(Vector2 origin, Vector2 direction, float speed, Color32? tint = null)
        {
            pool.Spawn(origin, direction.normalized * speed, tint: tint);
            LastEmissionFrame = Time.frameCount;
        }

        public void FirePolar(Vector2 center, float initialRadius, float radialSpeed, float initialAngle,
            float angularSpeed, Color32? tint = null)
        {
            pool.SpawnPolar(center, initialRadius, radialSpeed, initialAngle, angularSpeed, tint);
            LastEmissionFrame = Time.frameCount;
        }

        public void Dissolve() => pool.Dissolve();
        public void Clear() => pool.Clear();
    }
}
