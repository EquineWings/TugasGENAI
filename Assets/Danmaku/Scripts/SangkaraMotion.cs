using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    internal sealed class SangkaraMotion
    {
        [System.Serializable]
        internal sealed class Tuning
        {
            [Min(0.1f)] public float speed = 3.2f;
            [Min(0f)] public float strafeAmplitude = 2.45f;
            [Min(0f)] public float hoverAmplitude = 0.30f;
            [Min(0f)] public float diveDepth = 1.35f;
            public Vector2 arenaMin = new Vector2(-3.3f, 4.1f);
            public Vector2 arenaMax = new Vector2(3.3f, 7.6f);
        }

        private static readonly float[] AttackOffsets = { 0f, -1.2f, 1.25f, -0.65f, 0.70f };
        private readonly Tuning tuning;
        private readonly Vector2 origin;
        private Vector2 velocity;
        private float elapsed;
        private int attackIndex = -1;

        public SangkaraMotion(Tuning tuning, Vector2 origin)
        {
            this.tuning = tuning;
            this.origin = origin;
        }

        public void Reposition() => attackIndex = (attackIndex + 1) % AttackOffsets.Length;

        public void Hold() => velocity = Vector2.zero;

        public Vector2 Advance(Vector2 position, float delta)
        {
            elapsed += delta;
            float divePhase = Mathf.Clamp01((Mathf.Repeat(elapsed, 8.5f) - 5.2f) / 2.65f);
            float dive = Mathf.Sin(Mathf.PI * divePhase);
            float sweep = Mathf.Sin(elapsed * 0.83f) * tuning.strafeAmplitude;
            float hover = Mathf.Sin(elapsed * 1.8f) * tuning.hoverAmplitude;
            Vector2 target = origin + new Vector2(AttackOffsets[attackIndex] + sweep,
                hover - dive * dive * tuning.diveDepth);
            return Move(position, target, delta, 0.52f);
        }

        public Vector2 ArenaPoint(Vector2 fraction)
        {
            GetBounds(out Vector2 minimum, out Vector2 maximum);
            return new Vector2(Mathf.Lerp(minimum.x, maximum.x, fraction.x),
                Mathf.Lerp(minimum.y, maximum.y, fraction.y));
        }

        public Vector2 ApproachSpearPosition(Vector2 position, Vector2 destination, float delta) =>
            Move(position, destination, delta, 0.16f);

        public Vector2 SpellAnchor => ArenaPoint(new Vector2(0.5f, 0.72f));

        public Vector2 ApproachSpellAnchor(Vector2 position, Vector2 anchor, float delta)
        {
            Vector2 next = Move(position, anchor, delta, 0.20f);
            if ((next - anchor).sqrMagnitude <= 0.025f * 0.025f &&
                (position - anchor).magnitude <= Mathf.Max(0.1f, tuning.speed) * delta)
                return anchor;
            return next;
        }

        private Vector2 Move(Vector2 position, Vector2 target, float delta, float smoothing)
        {
            GetBounds(out Vector2 minimum, out Vector2 maximum);
            target = Clamp(target, minimum, maximum);
            float speed = Mathf.Max(0.1f, tuning.speed);
            Vector2 next = Vector2.SmoothDamp(position, target, ref velocity, smoothing, speed, delta);
            return Vector2.MoveTowards(position, Clamp(next, minimum, maximum), speed * delta);
        }

        private void GetBounds(out Vector2 minimum, out Vector2 maximum)
        {
            // Keep launch origins inside the playfield and the dive above the lower lanes.
            var safeMin = new Vector2(-GameManager.HalfWidth + 1f, 3.1f);
            var safeMax = new Vector2(GameManager.HalfWidth - 1f, GameManager.HalfHeight - 1.35f);
            minimum = Clamp(Vector2.Min(tuning.arenaMin, tuning.arenaMax), safeMin, safeMax);
            maximum = Clamp(Vector2.Max(tuning.arenaMin, tuning.arenaMax), safeMin, safeMax);
        }

        private static Vector2 Clamp(Vector2 value, Vector2 min, Vector2 max) =>
            new Vector2(Mathf.Clamp(value.x, min.x, max.x), Mathf.Clamp(value.y, min.y, max.y));
    }
}
