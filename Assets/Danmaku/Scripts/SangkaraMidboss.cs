using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [RequireComponent(typeof(BossTarget))]
    public sealed class SangkaraMidboss : MonoBehaviour
    {
        private enum State { Inactive, Entering, Fighting, Retreating, Finished }

        private const double Limit = 20d;
        private const float VolleyInterval = 1.18f;

        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private BulletEmitter emitter;
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float travelSpeed = 5.5f;

        private BossTarget target;
        private State state;
        private float spawnHeight;
        private float fightHeight;
        private double deadline;
        private float shotDelay;
        private int volley;

        public BossTarget Target => target;
        public bool IsFighting => state == State.Fighting;
        public bool IsRetreating => state == State.Retreating;
        public bool IsFinished => state == State.Finished;
        public float SecondsRemaining => IsFighting
            ? Mathf.Max(0f, (float)(deadline - game.CombatRealTime))
            : 0f;

        private void Awake()
        {
            target = GetComponent<BossTarget>();
            fightHeight = transform.position.y;
            spawnHeight = GameManager.HalfHeight + 1f;
        }

        internal void BeginEncounter()
        {
            if (state != State.Inactive)
                return;

            gameObject.SetActive(true);
            target.ResetHealth();
            target.StopTakingDamage();
            MoveToHeight(spawnHeight);
            target.CapturePosition();
            state = State.Entering;
        }

        private void Update()
        {
            if (!game.IsPlaying || game.PauseBlockedThisFrame)
                return;

            target.CapturePosition();
            if (IsFighting && (target.IsDefeated || SecondsRemaining <= 0f))
            {
                game.Score.ResolveNormalEncounter(ScoreManager.Encounter.Midboss, target.IsDefeated);
                StageOneBalanceTelemetry.Current?.End(target.IsDefeated ? "HP depleted" : "timeout");
                state = State.Retreating;
                target.StopTakingDamage();
                emitter.Dissolve();
            }

            float delta = skills.EnemyDeltaTime;
            if (!game.CombatActive || delta <= 0f)
                return;

            switch (state)
            {
                case State.Entering:
                    if (TravelTo(fightHeight, delta))
                    {
                        target.ResetHealth();
                        deadline = game.CombatRealTime + Limit;
                        shotDelay = 0.55f;
                        volley = 0;
                        state = State.Fighting;
                        StageOneBalanceTelemetry.Current?.Begin("Midboss (fight)", target, "Guardian’s Warning");
                    }
                    break;
                case State.Fighting:
                    shotDelay -= delta;
                    if (shotDelay <= 0f && skills.NovaFrame != Time.frameCount)
                    {
                        SangkaraPatterns.GuardiansWarning(emitter, transform.position, player.position, volley++);
                        shotDelay += VolleyInterval;
                    }
                    break;
                case State.Retreating:
                    if (TravelTo(spawnHeight, delta))
                    {
                        state = State.Finished;
                        gameObject.SetActive(false);
                    }
                    break;
            }
        }

        private bool TravelTo(float height, float delta)
        {
            float position = Mathf.MoveTowards(transform.position.y, height, travelSpeed * delta);
            MoveToHeight(position);
            return position == height;
        }

        private void MoveToHeight(float height)
        {
            Vector3 position = transform.position;
            position.y = height;
            transform.position = position;
        }
    }
}
