using UnityEngine;
using Encounter = CrownOfFeathers.Danmaku.ScoreManager.Encounter;

namespace CrownOfFeathers.Danmaku
{
    public sealed class MinaEncounter : MonoBehaviour
    {
        internal enum Section { Midboss, Pendulum, Hourglass, ThirteenthHour, PhaseTwo, Final, Inactive }
        public const string BossName = "Lady Mina";
        [SerializeField] private GameManager game;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private BulletPool hostile, friendly;
        [SerializeField] private Transform player;
        [SerializeField] private BossTarget target;
        [SerializeField] private LineRenderer aim;
        [SerializeField, Range(.5f, .9f)] private float slow = .72f;
        [SerializeField, Range(.25f, .5f)] private float stasis = .36f;
        [SerializeField, Min(.45f)] private float warning = .49f;
        [SerializeField] private float[] hp = { 480, 340, 360, 620, 1050, 1350 };
        [SerializeField] private float[] limits = { 28, 12, 14, 32, 46, 45 };
        private static readonly string[] Names = { "A Brief Interruption", "Pendulum Barrage", "Delayed Hourglass",
            "The Thirteenth Hour", "Clockhand Pursuit", "The Clock That Refused Midnight" };
        private static readonly string[] PhaseTwoNames = { "Clockhand Pursuit", "Reversed Pendulum", "Gearwheel Paradox" };
        private static readonly Encounter[] Scores = { Encounter.MinaMidboss, Encounter.Pendulum, Encounter.Hourglass,
            Encounter.ThirteenthHour, Encounter.MinaPhaseTwo, Encounter.Midnight };
        private static readonly Vector2 Anchor = new Vector2(0f, 6.35f);
        private Section section = Section.Inactive;
        private float elapsed, next, retreat;
        private double deadline;
        private int beat, part, finalAct;
        private MinaClockDisplay clock;
        private Vector2 lockOrigin, lockDirection;
        private float fireHandAt, nextHand, temporalClock;
        private bool handLocked;
        private int releaseCount;
        private readonly int[] releaseSectors = new int[3];
        private readonly float[] releaseTimes = new float[3];
        private readonly float[] releaseAngles = new float[3];

        internal BossTarget Target => target;
        internal bool Fighting => section != Section.Inactive;
        internal bool Active => Fighting || retreat > 0f;
        internal bool IsMidboss => section == Section.Midboss;
        internal bool IsFinal => section == Section.Final;
        internal bool IsSpell => section is Section.ThirteenthHour or Section.Final;
        internal int Phase => section is Section.PhaseTwo or Section.Final ? 2 : 1;
        internal string Attack => section == Section.PhaseTwo ? PhaseTwoNames[part] :
            Fighting ? Names[(int)section] : string.Empty;
        internal float Seconds => Mathf.Max(0, (float)(deadline - game.CombatRealTime));
        internal event System.Action<Section> Finished;
        internal event System.Action<string, string> Segment;

        private void Awake() => clock = new MinaClockDisplay(aim);
        private void OnDisable() => clock?.Hide();

        internal void Begin(Section value)
        {
            section = value;
            retreat = 0f;
            bool entering = !gameObject.activeSelf;
            if (entering)
            {
                transform.position = Anchor + Vector2.up * 4.3f;
                gameObject.SetActive(true);
            }
            target.BeginHealthPool(hp[(int)section]);
            target.CapturePosition();
            friendly.SetBossTarget(target);
            skills.SetBossTarget(target);
            hostile.Dissolve();
            friendly.Clear();
            deadline = game.CombatRealTime + limits[(int)section];
            elapsed = 0f;
            next = entering ? .62f : IsSpell ? .48f : .28f;
            beat = part = finalAct = 0;
            temporalClock = 0f;
            releaseCount = 0;
            ResetHands();
            clock.Hide();
            if (IsSpell) game.Score.BeginSpell(Scores[(int)section]);
            Segment?.Invoke(Attack, "start");
        }

        private void Update()
        {
            if (game.PauseBlockedThisFrame) return;
            if (retreat > 0f)
            {
                retreat -= Time.unscaledDeltaTime;
                transform.position += Vector3.up * (Time.unscaledDeltaTime * 5f);
                if (retreat <= 0f)
                {
                    gameObject.SetActive(false);
                    Finished?.Invoke(Section.Midboss);
                }
                return;
            }
            if (!Fighting || !game.CombatActive) return;
            if (target.IsDefeated || Seconds <= 0f)
            {
                End();
                return;
            }

            float delta = skills.EnemyDeltaTime;
            elapsed += delta;
            temporalClock += Mathf.Min(.10f, Time.unscaledDeltaTime);
            target.CapturePosition();
            var destination = Anchor + Vector2.right * (IsSpell ? 0f : 1.15f * Mathf.Sin(elapsed * .9f));
            transform.position = Vector2.MoveTowards(transform.position, destination, delta * 6f);
            if (section == Section.PhaseTwo)
            {
                int act = Mathf.Min(2, (int)(elapsed / 6.8f) % 3);
                if (act != part)
                {
                    Segment?.Invoke(Attack, "rotation");
                    part = act;
                    beat = 0;
                    ResetHands();
                    next = elapsed + .25f;
                    Segment?.Invoke(Attack, "start");
                }
            }
            if (IsFinal)
            {
                float fraction = target.Health / target.MaxHealth;
                if (finalAct == 0 && fraction <= .70f)
                {
                    finalAct = 1;
                    Segment?.Invoke("The Missing Minute", "act");
                }
                if (finalAct == 1 && fraction <= .35f)
                {
                    finalAct = 2;
                    ResetHands();
                    Segment?.Invoke("Midnight Denied", "act");
                }
            }
            Vector2 center = transform.position;
            Vector2 nadia = player.position;
            bool handPattern = (section == Section.PhaseTwo && part == 0) || (IsFinal && finalAct == 2);
            float handAngle = -90f + 53f * Mathf.Sin(elapsed * 1.48f);
            bool novaCleared = skills.NovaFrame == Time.frameCount;
            if (novaCleared)
                releaseCount = 0;
            if (handPattern && !novaCleared)
                AdvanceHands(center, nadia, handAngle);
            UpdateClock(center, handPattern, handAngle);
            if (elapsed < next || novaCleared) return;
            next = elapsed + Fire(center, nadia);
            beat++;
        }

        private void ResetHands()
        {
            handLocked = false;
            nextHand = elapsed + .42f;
        }

        private void AdvanceHands(Vector2 center, Vector2 nadia, float angle)
        {
            if (handLocked && elapsed >= fireHandAt)
            {
                float bearing = StageTwoFire.Aim(Vector2.zero, lockDirection);
                for (int i = -1; i <= 1; i++)
                    StageTwoFire.Shot(hostile, lockOrigin, nadia, bearing + i * 9f, 4.45f, StageTwoFire.Gold, needle: true);
                handLocked = false;
                nextHand = elapsed + (IsFinal ? 1.33f : .68f);
            }
            else if (!handLocked && elapsed >= nextHand)
            {
                lockOrigin = center + StageTwoFire.Direction(angle) * 3.27f;
                lockDirection = StageTwoFire.Direction(StageTwoFire.Aim(lockOrigin, nadia));
                fireHandAt = elapsed + .55f;
                handLocked = true;
                StageAudioManager.Play(StageAudioSettings.Cue.MenuNavigation);
            }
        }

        private void UpdateClock(Vector2 center, bool hands, float handAngle)
        {
            float radius = IsFinal ? 3.35f + .27f * finalAct : IsSpell ? 2.95f :
                section == Section.PhaseTwo ? 2.05f : IsMidboss ? 1.98f : 0f;
            var tint = IsFinal ? (finalAct == 0 ? StageTwoFire.Gold : finalAct == 1 ? StageTwoFire.Green : StageTwoFire.Violet)
                : part == 2 ? StageTwoFire.Violet : StageTwoFire.Gold;
            bool pending = false;
            float angle = 0f, alpha = 0f;
            for (int i = 0; i < releaseCount; i++)
            {
                if (releaseTimes[i] <= temporalClock) continue;
                pending = true;
                angle = releaseAngles[i];
                alpha = releaseTimes[i] - temporalClock <= warning ? .72f + .22f * Mathf.Sin(temporalClock * 25f) : .23f;
                break;
            }
            clock.Show(center, elapsed * 19f, radius, tint, hands, handAngle, hands && handLocked,
                lockOrigin, lockDirection, pending && radius > 0f, angle, alpha);
        }

        private float Fire(Vector2 center, Vector2 nadia)
        {
            float pendulum = Mathf.Sin(elapsed * 2.45f);
            float side = (beat & 1) == 0 ? 1f : -1f;
            switch (section)
            {
                case Section.Midboss:
                    Ring(center - Vector2.right * .55f, nadia, 12, beat * 19f, 4.0f, StageTwoFire.Gold);
                    Ring(center + Vector2.right * .55f, nadia, 12, beat * 19f + 14f, 3.78f, StageTwoFire.Green,
                        timed: beat % 2 == 0, freeze: beat % 4 == 0);
                    return 1.24f;
                case Section.Pendulum:
                    float swing = side * pendulum;
                    Vector2 tip = center + new Vector2(swing * 2.65f, -.33f - .70f * (1f - Mathf.Abs(swing)));
                    StageTwoFire.Fan(hostile, tip, nadia, -90f + swing * 31f, 8,
                        12f, 4.25f, side > 0 ? StageTwoFire.Cyan : StageTwoFire.Violet);
                    if (beat % 4 == 2)
                        StageTwoFire.Shot(hostile, center - Vector2.right * (swing * 2.65f), nadia,
                            StageTwoFire.Aim(center - Vector2.right * (swing * 2.65f), nadia), 4.48f, StageTwoFire.Gold, needle: true);
                    return .52f;
                case Section.Hourglass:
                    float turn = Mathf.Sin(beat * .76f) * 13f;
                    float bearing = 28f * side;
                    StageTwoFire.Fan(hostile, center + new Vector2(side * 2.2f, .36f), nadia,
                        -90f - bearing + turn, 6, 13f, 4.08f, StageTwoFire.Gold);
                    StageTwoFire.Fan(hostile, center - new Vector2(side * 2.2f, .36f), nadia,
                        -90f + bearing + turn, 6, 13f, 3.95f, StageTwoFire.Green, new BulletTemporal(slow, 0f, warning));
                    return .73f;
                case Section.ThirteenthHour:
                    Ring(center, nadia, 12, beat * 16f, 4.12f, StageTwoFire.Gold);
                    Ring(center, nadia, 24, beat * 16f + 9f, 3.68f, StageTwoFire.Violet, beat % 2 == 0, freeze: true);
                    return .93f;
                case Section.PhaseTwo:
                    return FirePhaseTwo(center, nadia);
                default:
                    Ring(center, nadia, 24, beat * 19f, 4.30f, StageTwoFire.Gold);
                    Ring(center, nadia, finalAct == 0 ? 12 : 24, -beat * 17f + 10f, 3.78f,
                        finalAct == 2 ? StageTwoFire.Violet : StageTwoFire.Green, beat % 2 == 0, freeze: finalAct > 0);
                    return finalAct == 2 ? .72f : finalAct == 1 ? .87f : .98f;
            }
        }

        private float FirePhaseTwo(Vector2 center, Vector2 nadia)
        {
            if (part == 0)
                return .48f; // Clockhand Pursuit runs independently of the ring cadence.
            if (part == 1)
            {
                float swing = Mathf.Sin(elapsed * 2.55f);
                bool slowRight = beat / 2 % 2 == 0;
                if (beat % 2 == 0)
                    StageAudioManager.Play(StageAudioSettings.Cue.MenuNavigation);
                foreach (int side in StreamSides)
                {
                    bool delayed = (side > 0) == slowRight;
                    Vector2 tip = center + new Vector2(side * (1.72f + 1.32f * swing), -.47f);
                    StageTwoFire.Fan(hostile, tip, nadia, -90f + side * (32f * swing - 12f),
                        6, 13f, 4.04f, delayed ? StageTwoFire.Green : StageTwoFire.Gold,
                        delayed ? new BulletTemporal(slow, 0f, warning) : null);
                }
                return .68f;
            }
            bool outer = beat % 2 == 0;
            float t = elapsed * (outer ? 112f : -147f);
            Vector2 tipOffset = StageTwoFire.Direction(t) * (outer ? 1.35f : .72f);
            Ring(center + tipOffset, nadia, outer ? 12 : 8, t, outer ? 4.07f : 3.7f,
                outer ? StageTwoFire.Violet : StageTwoFire.Gold);
            return .43f;
        }

        private static readonly int[] StreamSides = { -1, 1 };

        private void Ring(Vector2 center, Vector2 nadia, int count, float rotation, float speed, Color32 color,
            bool timed = false, bool freeze = false)
        {
            int gap = (beat * 5 + (timed ? 2 : 0)) % 12;
            // At most three sectors, one release queue at a time.
            bool select = timed && (releaseCount == 0 || temporalClock >= releaseTimes[releaseCount - 1]);
            int firstSector = (gap + 1 + beat % 3) % 12;
            float escapeLane = -90f + 28f * Mathf.Sin(beat * .77f);
            if (select)
            {
                releaseCount = 0;
                for (int offset = 0; offset < 12 && releaseCount < releaseTimes.Length; offset++)
                {
                    int sector = (firstSector + offset) % 12;
                    float angle = rotation + sector * 30f;
                    if (sector == gap || sector == (gap + 6) % 12 ||
                        (IsFinal && Mathf.Abs(Mathf.DeltaAngle(angle + 7.5f, escapeLane)) < 25f))
                        continue;
                    var schedule = new BulletTemporal(slow, freeze ? stasis : 0f, warning, releaseCount * .24f);
                    releaseSectors[releaseCount] = sector;
                    releaseTimes[releaseCount] = temporalClock + schedule.ReleaseAt;
                    releaseAngles[releaseCount++] = angle;
                }
            }
            for (int i = 0; i < count; i++)
            {
                int sector = i * 12 / count;
                if (sector == gap || sector == (gap + 6) % 12) continue;
                float angle = rotation + i * (360f / count);
                if (IsFinal && Mathf.Abs(Mathf.DeltaAngle(angle, escapeLane)) < 17f) continue;
                Vector2 origin = center + StageTwoFire.Direction(angle) * (timed ? .61f : 1.12f);
                int slot = select ? System.Array.IndexOf(releaseSectors, sector, 0, releaseCount) : -1;
                BulletTemporal? schedule = slot >= 0 ?
                    new BulletTemporal(slow, freeze ? stasis : 0f, warning, slot * .24f) : null;
                StageTwoFire.Shot(hostile, origin, nadia, angle, speed, color, schedule);
            }
        }

        private void End()
        {
            var ended = section;
            bool capture = target.IsDefeated;
            Segment?.Invoke(Attack, capture ? "HP" : "timeout");
            if (IsSpell) game.Score.ResolveSpell(capture);
            else game.Score.ResolveNormalEncounter(Scores[(int)section], capture);
            section = Section.Inactive;
            clock.Hide();
            target.StopTakingDamage();
            hostile.Dissolve();
            friendly.Clear();
            if (ended == Section.Midboss)
                retreat = .75f;
            else
            {
                if (ended == Section.Final)
                {
                    game.CompleteRun(!capture, BossName);
                }
                Finished?.Invoke(ended);
            }
        }
    }
}
