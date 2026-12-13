using System.Collections.Generic;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class BulletPool : MonoBehaviour
    {
        [SerializeField] private Bullet prefab;
        [SerializeField] private Material patternPalette;
        [SerializeField] private Sprite clockNeedle;
        [SerializeField, Min(0)] private int prewarmCount = 128;
        [SerializeField] private GrazeDetector playerDetector;

        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private BossTarget shotTarget;
        [SerializeField] private SmallEnemyPool smallEnemyTargets;
        [SerializeField] private StageTwoWaves stageTwoTargets;

        private readonly Stack<Bullet> available = new Stack<Bullet>();
        private readonly List<Bullet> active = new List<Bullet>();
        private readonly List<Bullet> dissolving = new List<Bullet>();
        private const float DissolveDuration = 0.20f;
        private double dissolveStarted;
        private int observedPeak;
        internal bool MeasureHostilePeak { get; set; }
        internal int ActiveCount => active.Count;
        internal event System.Action<float> TemporalReleased;

        internal int TakeHostilePeak()
        {
            int result = observedPeak;
            observedPeak = active.Count;
            return result;
        }

        private void TrackLaunch(Bullet bullet)
        {
            active.Add(bullet);
            if (playerDetector == null)
                return;
            if (MeasureHostilePeak)
                observedPeak = Mathf.Max(observedPeak, active.Count);
            StageOneBalanceTelemetry.Current?.ObserveHostileCount(active.Count);
        }

        internal void SetBossTarget(BossTarget target) => shotTarget = target;

        private void Awake()
        {
            active.Capacity = prewarmCount;
            if (playerDetector != null)
                dissolving.Capacity = prewarmCount;
            for (int i = 0; i < prewarmCount; i++)
            {
                Bullet bullet = CreateBullet();
                bullet.gameObject.SetActive(false);
                available.Push(bullet);
            }
        }

        public void Spawn(Vector2 position, Vector2 velocity, float damage = 0f, Color32? tint = null)
        {
            Bullet bullet = Rent();
            bullet.Launch(position, velocity, damage, tint, patternPalette);
            TrackLaunch(bullet);
        }

        internal void SpawnPolar(Vector2 center, float initialRadius, float radialSpeed, float initialAngle,
            float angularSpeed, Color32? tint = null)
        {
            Bullet bullet = Rent();
            bullet.LaunchPolar(center, initialRadius, radialSpeed, initialAngle, angularSpeed, tint, patternPalette);
            TrackLaunch(bullet);
        }

        private Bullet Rent() => available.Count > 0 ? available.Pop() : CreateBullet();

        private Bullet CreateBullet()
        {
            Bullet bullet = Instantiate(prefab, transform);
            if (playerDetector != null)
                bullet.GetComponent<SpriteRenderer>().sortingOrder++;
            return bullet;
        }

        internal void SpawnTemporal(Vector2 origin, Vector2 velocity, Color32 tint, BulletTemporal temporal)
        {
            var bullet = Rent();
            bullet.Launch(origin, velocity, 0f, tint, patternPalette);
            bullet.SetTemporal(temporal);
            TrackLaunch(bullet);
        }

        internal void SpawnClockNeedle(Vector2 origin, Vector2 velocity, Color32 tint)
        {
            var bullet = Rent();
            bullet.Launch(origin, velocity, 0f, tint, patternPalette);
            if (clockNeedle != null)
                bullet.SetNeedleVisual(clockNeedle, velocity);
            TrackLaunch(bullet);
        }

        private void LateUpdate()
        {
            if (playerDetector != null)
                StageOneBalanceTelemetry.Current?.ObserveHostileCount(active.Count);
            if (game.PauseBlockedThisFrame)
                return;
            if (!game.IsPlaying)
            {
                Clear();
                return;
            }
            UpdateDissolve();
            if (!game.CombatActive)
                return;

            float delta = playerDetector != null ? skills.EnemyDeltaTime : Time.deltaTime;
            float temporalClock = Mathf.Min(.10f, Time.unscaledDeltaTime);
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Bullet bullet = active[i];
                Vector2 previous = bullet.Advance(playerDetector != null ?
                    bullet.TemporalDelta(delta, temporalClock, TemporalReleased) : delta);
                bool hit = playerDetector != null
                    ? playerDetector.CheckBullet(bullet, previous)
                    : CheckPlayerShot(bullet, previous);

                if (hit || bullet.HasExpired())
                    ReleaseAt(i);
            }
        }

        private bool CheckPlayerShot(Bullet bullet, Vector2 previous)
        {
            if (shotTarget != null && shotTarget.isActiveAndEnabled && shotTarget.CheckShot(bullet, previous))
                return true;
            return (smallEnemyTargets != null && smallEnemyTargets.CheckShot(bullet, previous)) ||
                (stageTwoTargets != null && stageTwoTargets.CheckShot(bullet, previous));
        }

        internal void Dissolve()
        {
            FinishDissolve();
            dissolveStarted = game.VisualTime;
            foreach (Bullet bullet in active)
            {
                // Fading bullets are removed from collision and graze immediately.
                if (bullet.IsVisible)
                {
                    bullet.SetDissolve(0f);
                    dissolving.Add(bullet);
                }
                else
                {
                    Return(bullet);
                }
            }
            active.Clear();
        }

        private void UpdateDissolve()
        {
            if (dissolving.Count == 0)
                return;

            float progress = (float)(game.VisualTime - dissolveStarted) / DissolveDuration;
            if (progress >= 1f)
            {
                FinishDissolve();
                return;
            }
            foreach (Bullet bullet in dissolving)
                bullet.SetDissolve(progress);
        }

        private void FinishDissolve()
        {
            foreach (Bullet bullet in dissolving)
                Return(bullet);
            dissolving.Clear();
        }

        internal void Clear()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                ReleaseAt(i);
            FinishDissolve();
        }

        private void ReleaseAt(int index)
        {
            Return(active[index]);
            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);
        }

        private void Return(Bullet bullet)
        {
            bullet.gameObject.SetActive(false);
            available.Push(bullet);
        }
    }
}
