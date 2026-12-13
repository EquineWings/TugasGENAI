using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageTwoWaves : MonoBehaviour
    {
        private enum Kind { Sprite, Wisp, Raven, Sentinel }
        private enum Shape { Arc, V, Cross }
        private const float MemberStagger = .22f;
        private static readonly float[] Health = { 8f, 24f, 18f, 55f };
        private static readonly float[] Lifetimes = { 3.45f, 5.5f, 4.8f, 6.4f };
        private static readonly float[] FirstShot = { .66f, .78f, .70f, .92f };
        private static readonly SmallEnemy.Kind[] ScoreKinds = { SmallEnemy.Kind.FeatherSprite, SmallEnemy.Kind.FeatherWisp,
            SmallEnemy.Kind.RoyalFeather, SmallEnemy.Kind.CrownSentinel };
        private sealed class Formation
        {
            internal readonly float Start;
            internal readonly int Side;
            internal readonly Shape Path;
            internal readonly Kind[] Members;

            internal Formation(float start, int side, Shape path, params Kind[] members)
            {
                Start = start;
                Side = side;
                Path = path;
                Members = members;
            }
        }

        private const Kind S = Kind.Sprite, W = Kind.Wisp, R = Kind.Raven, M = Kind.Sentinel;
        private const int Left = -1, Right = 1;
        private const Shape Arc = Shape.Arc, V = Shape.V, Cross = Shape.Cross;
        // Formation times are measured from wave start, independent of earlier formations' survival.
        private static readonly (string Name, float Duration, Formation[] Groups)[] Plan =
        {
            ("Tick-Tock Arrival", 12f, new Formation[]
            {
                new(.12f, Left, Arc, S, S), new(1.10f, Right, Arc, S, S),
                new(2.25f, Left, V, S, S, S), new(3.45f, Right, V, S, S, S),
                new(4.65f, Left, Arc, S, S), new(5.85f, Right, Arc, S, S),
                new(7.05f, Left, V, S, S), new(8.10f, Right, Arc, S, S)
            }),
            ("Pendulum Parade", 14f, new Formation[]
            {
                new(.12f, Left, V, S, S), new(1.20f, Right, Arc, W, S),
                new(2.40f, Left, Arc, S, S), new(3.60f, Right, V, S, S),
                new(4.80f, Left, Arc, W, S), new(6.00f, Right, V, S, S),
                new(7.20f, Left, Cross, S, S), new(8.40f, Right, Arc, W, S),
                new(9.60f, Left, V, S, S)
            }),
            ("Broken Rhythm", 15f, new Formation[]
            {
                new(.12f, Right, V, S, S), new(1.25f, Left, Cross, R, S),
                new(2.45f, Right, Cross, S, S), new(3.65f, Left, Arc, S, S),
                new(4.85f, Right, Cross, R, S), new(6.05f, Left, V, S, S),
                new(7.25f, Right, Arc, S, S), new(8.45f, Left, Cross, S, S),
                new(9.65f, Right, V, S, S), new(10.85f, Left, V, S, S)
            }),
            ("Stolen Seconds", 17f, new Formation[]
            {
                new(.12f, Left, Arc, S, S), new(1.20f, Right, V, S, S),
                new(2.40f, Left, Arc, M, S), new(3.60f, Right, Cross, S, S),
                new(4.80f, Left, V, S, S), new(6.00f, Right, Arc, S, S),
                new(7.20f, Right, Arc, M, S), new(8.40f, Left, Cross, S, S),
                new(9.60f, Right, V, S, S), new(10.80f, Left, Arc, S, S),
                new(12.00f, Right, V, S, S), new(13.10f, Left, Arc, S, S)
            }),
            ("Winding Down", 12f, new Formation[]
            {
                new(.12f, Right, Arc, S, S), new(1.20f, Left, V, S, S),
                new(2.40f, Left, Arc, W, S), new(3.60f, Right, Arc, S, S),
                new(4.80f, Left, V, S, S), new(6.00f, Right, Arc, W, S),
                new(7.20f, Left, Arc, S, S), new(8.25f, Right, V, S, S)
            }),
            ("Clockwork Crossfire", 16f, new Formation[]
            {
                new(.12f, Left, Cross, S, S), new(1.20f, Left, Cross, R, S),
                new(2.00f, Right, Cross, R, S), new(3.15f, Left, V, S, S),
                new(4.35f, Right, Arc, S, S), new(5.55f, Left, Cross, S, S),
                new(6.75f, Right, Cross, R, S), new(7.55f, Left, Cross, R, S),
                new(8.75f, Right, V, S, S), new(9.95f, Left, Cross, S, S),
                new(11.15f, Right, Cross, S, S), new(12.25f, Left, Arc, S, S)
            }),
            ("Mechanical Requiem", 18f, new Formation[]
            {
                new(.12f, Right, V, S, S), new(1.20f, Left, Arc, W, S),
                new(2.40f, Right, Arc, M, S), new(3.60f, Left, Cross, S, S),
                new(4.80f, Right, V, S, S), new(6.00f, Left, Cross, S, S),
                new(7.20f, Right, Arc, W, S), new(8.40f, Left, Arc, M, S),
                new(9.60f, Right, Cross, S, S), new(10.80f, Left, V, S, S),
                new(12.00f, Right, Arc, S, S), new(13.20f, Left, Cross, S, S),
                new(14.25f, Right, V, S, S)
            }),
            ("The Final Chime", 19f, new Formation[]
            {
                new(.12f, Left, V, S, S), new(1.20f, Right, Cross, R, S),
                new(2.40f, Left, Arc, M, S), new(3.60f, Right, V, S, S),
                new(4.80f, Left, Cross, S, S), new(6.00f, Right, Arc, S, S),
                new(7.20f, Left, Cross, R, S), new(8.40f, Right, V, S, S),
                new(9.60f, Left, Arc, W, S), new(10.80f, Right, Arc, M, S),
                new(12.00f, Left, Cross, S, S), new(13.20f, Right, Cross, S, S),
                new(14.40f, Left, V, S, S), new(15.40f, Right, Arc, S, S)
            })
        };

        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private Transform player;
        [SerializeField] private BulletPool hostile;
        [SerializeField] private Sprite[] sprites;
        private sealed class Actor
        {
            internal BossTarget Target;
            internal SpriteRenderer Visual;
            internal Kind Kind;
            internal Shape Path;
            internal Color Tint;
            internal float Age, EntryAge, NextShot, Lane, Depth;
            internal int Side, Shots, ShotLimit;
            internal bool Entered;
        }

        private readonly Actor[] pool = new Actor[18];
        private int wave, nextGroup, nextMember;
        private float elapsed;
        private bool running;
        internal struct WavePacing
        {
            internal double FirstSpawn, LastSpawn;
            internal float EnemyTime, QuietSeconds, LongestQuiet;
            internal bool ReachedCap, RetiredAtCap;
        }
        internal bool MeasurePacing { get; set; }
        internal WavePacing Pacing => pacing;
        private WavePacing pacing;
        private double pacingStarted;
        private float quietStreak;
        internal event System.Action<int> Finished;
        internal event System.Action<int, string> Started;
        internal event System.Action<SmallEnemy.Kind, Vector2> EnemyDefeated;
        internal int WaveNumber => wave + 1;
        internal const int WaveCount = 8;

        private void Awake()
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var item = new GameObject("Clockwork enemy", typeof(SpriteRenderer), typeof(BossTarget));
                item.transform.SetParent(transform, false);
                var target = item.GetComponent<BossTarget>();
                target.SetHitRadius(.32f);
                var visual = item.GetComponent<SpriteRenderer>();
                visual.sortingOrder = 2;
                pool[i] = new Actor { Target = target, Visual = visual };
                item.SetActive(false);
            }
        }

        internal void Begin(int index)
        {
            wave = index;
            nextGroup = nextMember = 0;
            elapsed = 0f;
            running = true;
            if (MeasurePacing)
            {
                pacing = new WavePacing { FirstSpawn = -1, LastSpawn = -1 };
                pacingStarted = game.CombatRealTime;
                quietStreak = 0f;
            }
            Started?.Invoke(index, Plan[wave].Name);
        }

        private void Update()
        {
            if (!running || !game.CombatActive) return;
            float delta = skills.EnemyDeltaTime;
            elapsed += delta;
            var plan = Plan[wave];
            while (nextGroup < plan.Groups.Length)
            {
                var group = plan.Groups[nextGroup];
                if (elapsed < group.Start + nextMember * MemberStagger || !TryLaunch(group, nextMember)) break;
                if (MeasurePacing)
                {
                    pacing.LastSpawn = game.CombatRealTime - pacingStarted;
                    if (pacing.FirstSpawn < 0)
                        pacing.FirstSpawn = pacing.LastSpawn;
                }
                if (++nextMember == group.Members.Length)
                {
                    nextGroup++;
                    nextMember = 0;
                }
            }

            bool activeThreat = false;
            bool enemyOnscreen = false;
            foreach (var actor in pool)
            {
                if (!actor.Target.gameObject.activeSelf) continue;
                Advance(actor, delta);
                activeThreat |= actor.Target.gameObject.activeSelf;
                if (MeasurePacing && actor.Target.gameObject.activeSelf)
                {
                    Vector2 position = actor.Target.transform.position;
                    enemyOnscreen |= Mathf.Abs(position.x) <= GameManager.HalfWidth &&
                        Mathf.Abs(position.y) <= GameManager.HalfHeight;
                }
            }
            if (MeasurePacing)
            {
                pacing.EnemyTime = elapsed;
                pacing.ReachedCap = elapsed >= plan.Duration;
                pacing.RetiredAtCap = pacing.ReachedCap && activeThreat;
                if (!enemyOnscreen && hostile.ActiveCount == 0)
                {
                    float sample = Mathf.Min(Time.unscaledDeltaTime, (float)(game.CombatRealTime - pacingStarted));
                    pacing.QuietSeconds += sample;
                    quietStreak += sample;
                    pacing.LongestQuiet = Mathf.Max(pacing.LongestQuiet, quietStreak);
                }
                else
                    quietStreak = 0f;
            }
            if (nextGroup < plan.Groups.Length || (elapsed < plan.Duration && activeThreat)) return;
            running = false;
            foreach (var actor in pool) actor.Target.gameObject.SetActive(false);
            Finished?.Invoke(wave);
        }

        private bool TryLaunch(Formation group, int member)
        {
            foreach (var actor in pool)
            {
                if (actor.Target.gameObject.activeSelf) continue;
                Kind kind = group.Members[member];
                actor.Kind = kind;
                actor.Path = group.Path;
                actor.Side = group.Side;
                float slot = member - (group.Members.Length - 1) * .5f;
                actor.Lane = group.Side * (3.3f + slot * 1.35f + nextGroup % 3 * .48f);
                actor.Depth = group.Path == V ? 1.15f * (1f - Mathf.Abs(slot)) : 0f;
                actor.Age = 0f;
                actor.Shots = 0;
                actor.ShotLimit = kind switch
                {
                    Kind.Sprite => wave == 4 && member == 1 ? 0 : 1,
                    Kind.Wisp => wave == 4 ? 2 : 3,
                    Kind.Raven => 2,
                    _ => 3
                };
                actor.Entered = false;
                actor.Visual.sprite = sprites[(int)kind];
                actor.Tint = kind == Kind.Sprite ? StageTwoFire.Gold : kind == Kind.Raven ? StageTwoFire.Violet : Color.white;
                actor.Visual.color = new Color(actor.Tint.r, actor.Tint.g, actor.Tint.b, .6f);
                var size = actor.Visual.sprite.bounds.size;
                actor.Target.transform.localScale = Vector3.one * ((kind == Kind.Sentinel ? 1.06f : .8f) / Mathf.Max(.01f, size.y));
                actor.Target.transform.position = Position(actor, 0f);
                actor.Target.gameObject.SetActive(true);
                actor.Target.BeginHealthPool(Health[(int)kind]);
                actor.Target.CapturePosition();
                return true;
            }
            return false;
        }

        private Vector2 Position(Actor actor, float t)
        {
            float p = Mathf.Clamp01(t / Lifetimes[(int)actor.Kind]);
            float arc = Mathf.Sin(Mathf.PI * p);
            switch (actor.Kind)
            {
                case Kind.Wisp:
                    return new Vector2(actor.Lane + 1.32f * Mathf.Sin(t * 2.45f), GameManager.HalfHeight + .25f - 5.1f * arc);
                case Kind.Raven:
                    float edge = GameManager.HalfWidth + .4f;
                    return new Vector2(actor.Side * Mathf.Lerp(edge, -edge, p), 8.45f - (actor.Side == Left ? 4.8f : 3.6f) * arc);
                case Kind.Sentinel:
                    return new Vector2(actor.Lane * (1f - .21f * arc), GameManager.HalfHeight + .25f - 4.7f * arc);
                default:
                    float x = actor.Path == Cross
                        ? Mathf.Lerp(actor.Lane, -actor.Lane, Mathf.SmoothStep(0f, 1f, p))
                        : actor.Lane - actor.Side * (actor.Path == V ? 1.2f : 2.7f) * arc;
                    return new Vector2(x, GameManager.HalfHeight + .25f - (5.6f + actor.Depth) * arc);
            }
        }

        private void Advance(Actor actor, float delta)
        {
            actor.Target.CapturePosition();
            actor.Age += delta;
            if (actor.Age >= Lifetimes[(int)actor.Kind])
            {
                actor.Target.gameObject.SetActive(false);
                return;
            }
            Vector2 origin = Position(actor, actor.Age);
            actor.Target.transform.position = origin;
            bool inField = Mathf.Abs(origin.x) <= GameManager.HalfWidth && origin.y <= GameManager.HalfHeight;
            if (!actor.Entered && inField)
            {
                actor.Entered = true;
                actor.EntryAge = actor.Age;
                actor.NextShot = actor.Age + FirstShot[(int)actor.Kind];
            }
            else if (actor.Entered && !inField && actor.Age > Lifetimes[(int)actor.Kind] * .5f)
            {
                // Retire on exit so offscreen flight cannot hold a wave open.
                actor.Target.gameObject.SetActive(false);
                return;
            }
            if (!actor.Entered) return;
            float sinceEntry = actor.Age - actor.EntryAge;
            if (sinceEntry < .13f + delta)
            {
                Color flash = new Color(.78f, .86f, .82f, .8f);
                actor.Visual.color = Color.Lerp(flash, actor.Tint, sinceEntry / .13f);
            }
            if (skills.NovaFrame == Time.frameCount || actor.Shots >= actor.ShotLimit || actor.Age < actor.NextShot ||
                Mathf.Abs(origin.x) > GameManager.HalfWidth - .65f || origin.y > GameManager.HalfHeight - .75f) return;
            float interval = actor.Kind == Kind.Wisp ? 1.23f : actor.Kind == Kind.Sentinel ? 1.66f : 1.46f;
            actor.NextShot = actor.Age + interval;
            actor.Shots++;
            if (actor.Kind == Kind.Sprite)
            {
                StageTwoFire.Shot(hostile, origin, player.position, -90f + actor.Side * 13f, 3.65f, StageTwoFire.Gold, needle: true);
            }
            else if (actor.Kind == Kind.Wisp)
            {
                StageTwoFire.Fan(hostile, origin, player.position, -90f + actor.Side * 9f, 3, 18f, 3.45f, StageTwoFire.Cyan);
            }
            else if (actor.Kind == Kind.Raven)
                StageTwoFire.Fan(hostile, origin, player.position, StageTwoFire.Aim(origin, player.position), 2, 12f, 4.05f, StageTwoFire.Pink);
            else
                for (int i = 0; i < 8; i++)
                    StageTwoFire.Shot(hostile, origin, player.position, 45f * i + actor.Shots * 19f, 3.55f, StageTwoFire.Green,
                        (i + actor.Shots) % 3 == 0 ? new BulletTemporal(.67f,
                            wave == 7 && actor.Shots == 2 && i == 4 ? .32f : 0f, .51f, i * .07f) : null);
        }

        internal bool CheckShot(Bullet bullet, Vector2 previous)
        {
            foreach (var actor in pool)
            {
                if (!actor.Target.gameObject.activeSelf || !actor.Target.CheckShot(bullet, previous)) continue;
                CheckDefeat(actor);
                return true;
            }
            return false;
        }

        internal void DamageAll(float damage)
        {
            foreach (var actor in pool)
            {
                if (!actor.Target.gameObject.activeSelf) continue;
                actor.Target.TakeDamage(damage);
                CheckDefeat(actor);
            }
        }

        private void CheckDefeat(Actor actor)
        {
            if (!actor.Target.IsDefeated) return;
            Vector2 point = actor.Target.transform.position;
            actor.Target.gameObject.SetActive(false);
            var scoreKind = ScoreKinds[(int)actor.Kind];
            game.Score.EnemyDefeated(scoreKind);
            EnemyDefeated?.Invoke(scoreKind, point);
        }
    }
}
