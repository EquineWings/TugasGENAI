using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [RequireComponent(typeof(BossTarget))]
    public sealed class SmallEnemy : MonoBehaviour
    {
        public enum Kind { FeatherWisp, CrownSentinel, RoyalFeather, FeatherSprite }

        internal readonly struct FlightPath
        {
            private readonly Vector2 start;
            private readonly Vector2 first;
            private readonly Vector2 second;
            private readonly Vector2 end;
            public readonly float Duration;

            public FlightPath(Vector2 start, Vector2 first, Vector2 second, Vector2 end, float speed)
            {
                this.start = start;
                this.first = first;
                this.second = second;
                this.end = end;
                Duration = 0f;

                // Estimate arc length once so different formation curves use comparable flight speeds.
                float length = 0f;
                Vector2 previous = start;
                for (int i = 1; i <= 8; i++)
                {
                    Vector2 point = Evaluate(i / 8f);
                    length += Vector2.Distance(previous, point);
                    previous = point;
                }
                Duration = Mathf.Max(0.1f, length / Mathf.Max(0.1f, speed));
            }

            public Vector2 Evaluate(float t)
            {
                t = Mathf.Clamp01(t);
                Vector2 a = Vector2.Lerp(start, first, t);
                Vector2 b = Vector2.Lerp(first, second, t);
                Vector2 c = Vector2.Lerp(second, end, t);
                return Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, c, t), t);
            }
        }

        [SerializeField] private Kind kind;
        [SerializeField, Min(0.1f)] private float moveSpeed = 2f;
        [SerializeField, Min(0.1f)] private float shotInterval = 2.1f;
        [SerializeField, Min(0f)] private float initialShotDelay = 1.5f;
        [SerializeField, Min(0)] private int maxVolleys = 2;

        private BossTarget target;
        private Vector2 start;
        private float age;
        private float speed;
        private float shotDelay;
        private float hoverRemaining;
        private bool startedHover;
        private int volleysRemaining;
        private FlightPath? flight;
        private float flightElapsed;
        private SpriteRenderer visual;
        private Color bodyTint;
        private float entryFlash;
        private bool hasEntered;

        public Kind EnemyKind => kind;
        internal int Wave { get; private set; }
        internal bool Escaped => flight.HasValue && flightElapsed >= flight.Value.Duration;
        internal bool Defeated => target.IsDefeated;

        private void Awake()
        {
            target = GetComponent<BossTarget>();
            visual = GetComponentInChildren<SpriteRenderer>();
            if (visual != null)
                bodyTint = visual.color;
        }

        internal void Launch(Vector2 position, int wave, bool shoots, float formationSpeed, FlightPath? path)
        {
            Wave = wave;
            start = position;
            transform.position = position;
            age = 0f;
            speed = formationSpeed > 0f ? formationSpeed : moveSpeed;
            shotDelay = initialShotDelay;
            hoverRemaining = 0f;
            startedHover = false;
            volleysRemaining = shoots ? maxVolleys : 0;
            flight = path;
            flightElapsed = 0f;
            gameObject.SetActive(true);
            hasEntered = false;
            entryFlash = 0f;
            if (visual != null)
                visual.color = bodyTint;
            target.ResetHealth();
            target.CapturePosition();
        }

        internal void Advance(float delta, bool allowFire, Vector2 player, BulletEmitter emitter)
        {
            target.CapturePosition();
            age += delta;
            if (flight.HasValue)
            {
                flightElapsed += delta;
                transform.position = flight.Value.Evaluate(flightElapsed / flight.Value.Duration);
                PaintEntry(delta);
                if (kind != Kind.FeatherSprite)
                    return;
            }
            else
            {
                AdvancePatrol(delta);
                PaintEntry(delta);
                if (flight.HasValue || (kind == Kind.CrownSentinel && hoverRemaining <= 0f))
                    return;
            }

            Vector2 position = transform.position;
            if (volleysRemaining == 0 || position.y > GameManager.HalfHeight - 0.25f ||
                Mathf.Abs(position.x) > GameManager.HalfWidth - 0.25f || position.y < 1.6f)
                return;

            shotDelay -= delta;
            if (!allowFire || shotDelay > 0f)
                return;

            Vector2 origin = position + Vector2.down * 0.3f;
            switch (kind)
            {
                case Kind.CrownSentinel:
                    FireSpread(emitter, origin, player - origin, 3, 9f, 3.4f);
                    break;
                case Kind.FeatherWisp:
                    FireSpread(emitter, origin, Vector2.down, 2, 16f, 3.1f);
                    break;
                case Kind.RoyalFeather:
                    emitter.Fire(origin, Vector2.down, 3f);
                    break;
                case Kind.FeatherSprite:
                    emitter.Fire(origin, Vector2.down, 2.65f);
                    break;
            }

            volleysRemaining--;
            shotDelay += shotInterval;
        }

        private void PaintEntry(float delta)
        {
            if (visual == null)
                return;
            if (!hasEntered)
            {
                Vector2 p = transform.position;
                if (Mathf.Abs(p.x) > GameManager.HalfWidth || Mathf.Abs(p.y) > GameManager.HalfHeight)
                    return;
                hasEntered = true;
                entryFlash = .12f;
            }
            if (entryFlash <= 0f)
                return;
            visual.color = Color.Lerp(bodyTint, new Color32(199, 220, 208, 255), entryFlash * 2.8f);
            entryFlash = Mathf.Max(0f, entryFlash - delta);
            if (entryFlash == 0f)
                visual.color = bodyTint;
        }

        private void AdvancePatrol(float delta)
        {
            Vector2 position = transform.position;
            if (hoverRemaining > 0f)
            {
                hoverRemaining -= delta;
            }
            else
            {
                position.y -= speed * delta;
                if (kind == Kind.CrownSentinel && !startedHover && position.y <= start.y - 2.4f)
                {
                    startedHover = true;
                    hoverRemaining = 1.9f;
                    shotDelay = initialShotDelay;
                }
            }

            if (kind == Kind.RoyalFeather)
            {
                float edge = GameManager.HalfWidth - 0.48f;
                position.x = Mathf.Clamp(start.x + Mathf.Sin(age * 1.85f) * 0.65f, -edge, edge);
            }

            transform.position = position;
            if (position.y <= 0.25f)
            {
                float side = start.x < 0f ? -1f : 1f;
                Vector2 end = new Vector2(side * (GameManager.HalfWidth + 1f), -2.4f);
                flight = new FlightPath(position, position + Vector2.down,
                    end - Vector2.right * (side * 1.25f), end, speed);
                flightElapsed = 0f;
            }
        }

        private static void FireSpread(BulletEmitter emitter, Vector2 origin, Vector2 aim, int count,
            float spacing, float speed)
        {
            float bearing = aim.sqrMagnitude > 0.0001f ? Mathf.Atan2(aim.y, aim.x) : -Mathf.PI / 2f;
            for (int i = 0; i < count; i++)
            {
                float angle = bearing + (i - (count - 1) * 0.5f) * spacing * Mathf.Deg2Rad;
                emitter.Fire(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), speed);
            }
        }

        internal bool CheckShot(Bullet bullet, Vector2 previous) => target.CheckShot(bullet, previous);
        internal void TakeDamage(float amount) => target.TakeDamage(amount);
    }
}
