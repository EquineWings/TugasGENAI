using UnityEngine;
using Kind = CrownOfFeathers.Danmaku.SmallEnemy.Kind;
using FlightPath = CrownOfFeathers.Danmaku.SmallEnemy.FlightPath;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-20)]
    public sealed class StageOneWaves : MonoBehaviour
    {
        private enum Shape { Arc, V, SideSwoop, DownArc }

        [System.Serializable]
        private struct Group
        {
            public Kind kind;
            public Shape shape;
            [Min(1)] public int count;
            [Min(0)] public int shooters;
            public float centerX;
            [Min(0f)] public float spacing;
            [Min(0.1f)] public float speed;
            [Min(0f)] public float curve;
            [Min(0f)] public float entryDelay;
            [Min(0f)] public float stagger;

            public Group(Kind kind, Shape shape, int count, int shooters, float centerX,
                float spacing, float speed, float curve, float entryDelay, float stagger)
            {
                this.kind = kind;
                this.shape = shape;
                this.count = count;
                this.shooters = shooters;
                this.centerX = centerX;
                this.spacing = spacing;
                this.speed = speed;
                this.curve = curve;
                this.entryDelay = entryDelay;
                this.stagger = stagger;
            }
        }

        [System.Serializable]
        private sealed class Wave
        {
            public string name;
            [Min(0f)] public float minimumDuration;
            [Min(0f)] public float maximumDuration;
            public Group[] groups;
            public Wave(params Group[] groups) => this.groups = groups;

            public Wave(string name, float minimumDuration, float maximumDuration, params Group[] groups)
                : this(groups)
            {
                this.name = name;
                this.minimumDuration = minimumDuration;
                this.maximumDuration = maximumDuration;
            }
        }

        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private SmallEnemyPool enemies;
        [SerializeField] private SangkaraMidboss midboss;
        [SerializeField, Min(0f)] private float minimumWaveTime = 4.5f;
        [SerializeField, Min(0f)] private float maximumWaitAfterLastSpawn = 7f;
        [SerializeField] private Wave[] wavePlan =
        {
            new Wave(null, 4.5f, 7.5f,
                Sprites(6, Shape.Arc, -2.15f, 0.64f, 2.75f, 7.4f, 0.35f, 0.20f),
                Sprites(6, Shape.V, 2.1f, 0.63f, 2.7f, 8f, 0.45f, 0.20f)),
            new Wave(null, 5.7f, 8.7f,
                Sprites(8, Shape.SideSwoop, -2.55f, 0.52f, 2.8f, 7f, 0.35f, 0.19f, 2),
                Patrol(Kind.FeatherWisp, 2, 0.9f, 2.9f, 1.7f, 0.22f, 0.70f),
                Sprites(8, Shape.Arc, 1.85f, 0.54f, 2.8f, 7.6f, 0.32f, 0.19f, 1)),
            new Wave("Feather Dance", 6.5f, 8.3f,
                Sprites(6, Shape.Arc, -2.5f, 0.52f, 2.8f, 7.6f, 0.30f, 0.19f, 2),
                Patrol(Kind.FeatherWisp, 1, -3.7f, 0f, 1.7f, 0.27f, 0f),
                Sprites(6, Shape.V, 2.5f, 0.52f, 2.8f, 7.6f, 0.55f, 0.19f, 2),
                Patrol(Kind.FeatherWisp, 1, 3.7f, 0f, 1.7f, 0.28f, 0f)),
            new Wave(null, 7.1f, 9f,
                Sprites(6, Shape.V, 0f, 0.83f, 2.95f, 8.4f, 0.24f, 0.17f, 1),
                Patrol(Kind.FeatherWisp, 1, -0.8f, 0f, 1.7f, 0.24f, 0f),
                Patrol(Kind.CrownSentinel, 2, 0f, 4.9f, 2.0f, 0.34f, 1.35f),
                Sprites(6, Shape.SideSwoop, 2.45f, 0.62f, 2.95f, 7.5f, 0.29f, 0.18f, 1)),
            new Wave(null, 6.8f, 8.2f,
                Sprites(9, Shape.SideSwoop, 2.45f, 0.54f, 3.05f, 7.8f, 0.42f, 0.17f),
                Patrol(Kind.RoyalFeather, 3, -0.1f, 2.55f, 1.95f, 0.32f, 0.53f, 2),
                Sprites(9, Shape.V, -1.6f, 0.55f, 3f, 8.5f, 0.32f, 0.17f, 1)),
            new Wave("Crossing Feathers", 7.6f, 9.2f,
                Sprites(7, Shape.SideSwoop, -2.6f, 0.52f, 3.05f, 7.2f, 0.25f, 0.18f, 3),
                Patrol(Kind.RoyalFeather, 3, 0f, 4.7f, 1.95f, 0.27f, 0.63f),
                Sprites(7, Shape.SideSwoop, 2.6f, 0.52f, 3.05f, 8.3f, 0.52f, 0.18f, 3)),
            new Wave(null, 7.5f, 9.6f,
                Sprites(7, Shape.Arc, -2.1f, 0.62f, 3.05f, 8.5f, 0.25f, 0.17f, 2),
                Patrol(Kind.FeatherWisp, 2, -0.4f, 5.7f, 1.7f, 0.26f, 0.64f),
                Patrol(Kind.CrownSentinel, 1, 1.35f, 0f, 2.0f, 0.40f, 0f),
                Patrol(Kind.RoyalFeather, 1, -3.1f, 0f, 1.95f, 0.32f, 0f),
                Sprites(7, Shape.SideSwoop, 2.4f, 0.58f, 3.05f, 8f, 0.30f, 0.17f, 2)),
            new Wave("Gate Defense", 8.9f, 10.6f,
                Sprites(5, Shape.Arc, -2.4f, 0.62f, 3.05f, 8.1f, 0.24f, 0.19f, 2),
                Patrol(Kind.FeatherWisp, 2, 0f, 6.1f, 1.7f, 0.27f, 0.82f),
                Patrol(Kind.CrownSentinel, 2, 0f, 3.5f, 2f, 0.63f, 1.65f),
                Sprites(5, Shape.V, 2.4f, 0.62f, 3.05f, 8.1f, 0.33f, 0.19f, 2),
                Sprites(4, Shape.SideSwoop, -1.65f, 0.61f, 3.05f, 7.7f, 0.40f, 0.19f))
        };

        private const int MidbossAfterWave = 4;
        private const float EntryHeight = GameManager.HalfHeight + 0.72f;

        public event System.Action Completed;
        internal event System.Action<System.Action> MidbossIntro;

        private bool finished;
        private bool waitingForMidboss;
        private int waveIndex;
        private int groupIndex;
        private int memberIndex;
        private float elapsed;
        private float nextSpawnTime;

        public int WaveNumber => Mathf.Min(waveIndex + 1, wavePlan.Length);
        public int WaveCount => wavePlan.Length;
        public int ActiveEnemies => enemies.ActiveCount;
        public SangkaraMidboss CurrentMidboss => waitingForMidboss ? midboss : null;

        private void Start() => BeginWave();

        private void Update()
        {
            if (finished || !game.CombatActive || skills.EnemyDeltaTime <= 0f)
                return;
            if (waitingForMidboss)
            {
                if (midboss.IsFinished)
                {
                    waitingForMidboss = false;
                    BeginWave();
                }
                return;
            }

            if (waveIndex == wavePlan.Length)
            {
                finished = true;
                enemies.RetireAll();
                if (Completed == null)
                    game.CompleteStage();
                else
                    Completed.Invoke();
                return;
            }

            elapsed += skills.EnemyDeltaTime;
            Wave wave = wavePlan[waveIndex];
            Group[] groups = wave.groups;
            while (groupIndex < groups.Length && elapsed >= nextSpawnTime)
            {
                Group group = groups[groupIndex];
                int count = Mathf.Max(1, group.count);
                SpawnMember(group, memberIndex, count);
                memberIndex++;
                if (memberIndex < count)
                {
                    nextSpawnTime += Mathf.Max(0f, group.stagger);
                }
                else
                {
                    memberIndex = 0;
                    groupIndex++;
                    if (groupIndex < groups.Length)
                        nextSpawnTime += Mathf.Max(0f, groups[groupIndex].entryDelay);
                }
            }

            if (groupIndex < groups.Length || elapsed < Mathf.Max(minimumWaveTime, wave.minimumDuration))
                return;
            bool enemiesRemain = enemies.HasEnemiesFrom(waveIndex);
            float waitLimit = nextSpawnTime + maximumWaitAfterLastSpawn;
            if (wave.maximumDuration > 0f)
                waitLimit = Mathf.Min(waitLimit, wave.maximumDuration);
            if (enemiesRemain && elapsed < waitLimit)
                return;

            StageOneBalanceTelemetry.Current?.End(enemiesRemain ? "wave wait cap" : "enemies cleared or escaped");
            waveIndex++;
            if (waveIndex == MidbossAfterWave && midboss != null)
            {
                waitingForMidboss = true;
                enemies.RetireAll();
                if (MidbossIntro == null)
                    midboss.BeginEncounter();
                else
                    MidbossIntro.Invoke(midboss.BeginEncounter);
                return;
            }
            BeginWave();
        }

        private void SpawnMember(Group group, int member, int count)
        {
            float lane = member - (count - 1) * 0.5f;
            if (group.kind == Kind.FeatherSprite && group.shape == Shape.V)
            {
                float rank = count % 2 == 0 ? member / 2 + 0.5f : (member + 1) / 2;
                lane = member % 2 == 0 ? rank : -rank;
            }

            float edge = GameManager.HalfWidth - 0.48f;
            var position = new Vector2(Mathf.Clamp(group.centerX + lane * group.spacing, -edge, edge), EntryHeight);
            int shooters = Mathf.Clamp(group.shooters, 0, count);
            bool shoots = (member + 1) * shooters / count != member * shooters / count;
            FlightPath? path = group.kind == Kind.FeatherSprite ? MakePath(group, position, lane) : null;
            enemies.Spawn(group.kind, position, waveIndex, shoots, group.speed, path);
        }

        private static FlightPath MakePath(Group group, Vector2 start, float lane)
        {
            float side = group.centerX < 0f ? -1f : 1f;
            float depth = Mathf.Max(1f, group.curve);
            float turnY = start.y - depth;
            Vector2 first = new Vector2(start.x, turnY);
            Vector2 second;
            Vector2 end;
            switch (group.shape)
            {
                case Shape.V:
                    first.y += Mathf.Abs(lane) * 0.65f;
                    end = new Vector2(Mathf.Clamp(group.centerX + lane * group.spacing * 1.26f, -5f, 5f), EntryHeight + 0.3f);
                    second = new Vector2(end.x, first.y);
                    break;
                case Shape.SideSwoop:
                    end = new Vector2(-side * (GameManager.HalfWidth + 1f), Mathf.Max(1.8f, turnY + 1.2f) + lane * 0.12f);
                    second = new Vector2(end.x + side * 2.15f, end.y - 0.95f);
                    break;
                case Shape.DownArc:
                    end = new Vector2(side * (GameManager.HalfWidth + 1.25f), -GameManager.HalfHeight - 0.8f);
                    second = new Vector2(end.x, -0.7f);
                    break;
                default:
                    end = new Vector2(Mathf.Clamp(start.x - side * 2.1f, -5f, 5f), EntryHeight + 0.3f);
                    second = new Vector2(end.x, turnY + 0.7f);
                    break;
            }
            return new FlightPath(start, first, second, end, group.speed);
        }

        private void BeginWave()
        {
            elapsed = 0f;
            groupIndex = 0;
            memberIndex = 0;
            nextSpawnTime = waveIndex < wavePlan.Length && wavePlan[waveIndex].groups.Length > 0
                ? Mathf.Max(0f, wavePlan[waveIndex].groups[0].entryDelay)
                : 0f;
            if (waveIndex > 0 && waveIndex < wavePlan.Length)
            {
                string waveName = wavePlan[waveIndex].name;
                StageOneBalanceTelemetry.Current?.Begin(string.IsNullOrEmpty(waveName)
                    ? $"Wave {waveIndex + 1}"
                    : $"Wave {waveIndex + 1} / {waveName}");
            }
        }

        private static Group Sprites(int count, Shape shape, float x, float spacing, float speed,
            float curve, float delay, float stagger, int shooters = 0) =>
            new Group(Kind.FeatherSprite, shape, count, shooters, x, spacing, speed, curve, delay, stagger);

        private static Group Patrol(Kind kind, int count, float x, float spacing, float speed,
            float delay, float stagger, int shooters = -1) =>
            new Group(kind, Shape.Arc, count, shooters < 0 ? count : shooters, x, spacing, speed, 0f, delay, stagger);
    }
}
