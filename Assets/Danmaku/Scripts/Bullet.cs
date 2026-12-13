using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class Bullet : MonoBehaviour
    {
        private readonly struct PolarMotion
        {
            private readonly Vector2 center;
            private readonly float initialRadius;
            private readonly float radialSpeed;
            private readonly float initialAngle;
            private readonly float angularSpeed;
            private readonly float exitRadius;

            public PolarMotion(Vector2 center, float initialRadius, float radialSpeed, float angleDegrees,
                float angularDegreesPerSecond, float bulletRadius)
            {
                this.center = center;
                this.initialRadius = initialRadius;
                this.radialSpeed = radialSpeed;
                initialAngle = angleDegrees * Mathf.Deg2Rad;
                angularSpeed = angularDegreesPerSecond * Mathf.Deg2Rad;

                // A curved path can leave through a side and return further down the field.
                float margin = bulletRadius + 0.4f;
                exitRadius = new Vector2(GameManager.HalfWidth + margin + Mathf.Abs(center.x),
                    GameManager.HalfHeight + margin + Mathf.Abs(center.y)).magnitude;
            }

            private float RadiusAt(float elapsed) => initialRadius + radialSpeed * elapsed;

            public Vector2 PositionAt(float elapsed)
            {
                float angle = initialAngle + angularSpeed * elapsed;
                return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * RadiusAt(elapsed);
            }

            public bool IsBeyondPlayfield(float elapsed) => RadiusAt(elapsed) > exitRadius;
        }

        [SerializeField, Min(0f)] private float radius = 4f / GameManager.PixelsPerUnit;
        [SerializeField, Min(0.1f)] private float lifetime = 10f;

        private SpriteRenderer spriteRenderer;
        private Material defaultMaterial;
        private Color defaultColor;
        private Sprite defaultSprite;
        private Vector3 defaultScale;
        private Quaternion defaultRotation;
        private Color launchColor;
        private bool hasPalette;
        private bool showedGraceBlock;
        internal bool IsVisible => spriteRenderer.enabled;
        private Vector2 velocity;
        private PolarMotion? polar;
        private float age;
        private BulletTemporal? temporal;
        private float temporalAge;
        private float warningObservedAt;
        private BulletTemporal.State temporalState;

        public float Radius => radius;
        public float Damage { get; private set; }
        public bool WasGrazed { get; private set; }
        public Vector2 Position => transform.position;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            defaultMaterial = spriteRenderer.sharedMaterial;
            defaultColor = spriteRenderer.color;
            defaultSprite = spriteRenderer.sprite;
            defaultScale = transform.localScale;
            defaultRotation = transform.localRotation;
        }

        internal void SetDissolve(float progress)
        {
            Color color = hasPalette ? launchColor : Color.Lerp(launchColor, new Color(1f, 0.88f, 0.55f), 0.4f);
            color.a = launchColor.a * (1f - progress);
            spriteRenderer.color = color;
        }

        internal void Launch(Vector2 worldPosition, Vector2 launchVelocity, float damage, Color32? tint, Material palette)
        {
            velocity = launchVelocity;
            polar = null;
            Activate(worldPosition, damage, tint, palette);
        }

        internal void LaunchPolar(Vector2 center, float initialRadius, float radialSpeed, float initialAngle,
            float angularSpeed, Color32? tint, Material palette)
        {
            var trajectory = new PolarMotion(center, initialRadius, radialSpeed, initialAngle, angularSpeed, radius);
            polar = trajectory;
            velocity = Vector2.zero;
            Activate(trajectory.PositionAt(0f), 0f, tint, palette);
        }

        private void Activate(Vector2 worldPosition, float damage, Color32? tint, Material palette)
        {
            transform.position = worldPosition;
            age = 0f;
            temporal = null;
            temporalAge = 0f;
            temporalState = BulletTemporal.State.Normal;
            Damage = damage;
            WasGrazed = false;
            showedGraceBlock = false;
            gameObject.SetActive(true);
            hasPalette = tint.HasValue && palette != null;
            Material material = hasPalette ? palette : defaultMaterial;
            if (spriteRenderer.sharedMaterial != material)
                spriteRenderer.sharedMaterial = material;
            launchColor = hasPalette ? (Color)tint.Value : defaultColor;
            if (spriteRenderer.sprite != defaultSprite)
            {
                spriteRenderer.sprite = defaultSprite;
                transform.localScale = defaultScale;
                transform.localRotation = defaultRotation;
            }
            spriteRenderer.color = launchColor;
            spriteRenderer.enabled = !polar.HasValue || IsInsidePlayfield(Position);
        }

        internal Vector2 Advance(float deltaTime)
        {
            Vector2 previous = transform.position;
            age += deltaTime;
            transform.position = polar.HasValue ? polar.Value.PositionAt(age) : previous + velocity * deltaTime;
            if (polar.HasValue)
                spriteRenderer.enabled = IsInsidePlayfield(Position);
            return previous;
        }

        internal void SetTemporal(BulletTemporal schedule)
        {
            temporal = schedule;
            warningObservedAt = float.NaN;
            RenderTemporal(schedule.At(0f));
        }

        internal void SetNeedleVisual(Sprite sprite, Vector2 velocity)
        {
            spriteRenderer.sprite = sprite;
            transform.localScale = defaultScale * .58f;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f);
        }

        internal float TemporalDelta(float motionDelta, float clockDelta, System.Action<float> onRelease = null)
        {
            if (!temporal.HasValue || clockDelta <= 0f)
                return motionDelta;
            var schedule = temporal.Value;
            float next = temporalAge + clockDelta;
            float movement = schedule.Movement(temporalAge, next);
            temporalAge = next;
            var state = schedule.At(next);
            if (onRelease != null && state == BulletTemporal.State.Warning && temporalState != state)
                warningObservedAt = next;
            if (state != temporalState || state == BulletTemporal.State.Warning)
                RenderTemporal(state);
            if (next >= schedule.ReleaseAt)
            {
                temporal = null;
                onRelease?.Invoke(next - warningObservedAt);
            }
            return motionDelta * (movement / clockDelta);
        }

        private void RenderTemporal(BulletTemporal.State state)
        {
            if (state == BulletTemporal.State.Warning && temporalState != state)
                StageAudioManager.Play(StageAudioSettings.Cue.TemporalWarning);
            temporalState = state;
            spriteRenderer.color = state switch
            {
                BulletTemporal.State.Slow => BulletTemporal.SlowColor,
                BulletTemporal.State.Stasis => BulletTemporal.StasisColor,
                BulletTemporal.State.Warning => Mathf.FloorToInt(temporalAge * 8) % 2 == 0 ?
                    (Color)BulletTemporal.WarningColor : new Color32(252, 167, 144, 255),
                _ => launchColor
            };
        }

        internal bool HasExpired()
        {
            if (age >= lifetime)
                return true;
            if (polar.HasValue)
                return polar.Value.IsBeyondPlayfield(age);

            return !IsInsidePlayfield(Position);
        }

        private bool IsInsidePlayfield(Vector2 position) =>
            Mathf.Abs(position.x) + radius <= GameManager.HalfWidth &&
            Mathf.Abs(position.y) + radius <= GameManager.HalfHeight;

        internal static float SweptDistanceSquared(Vector2 start, Vector2 end)
        {
            Vector2 travel = end - start;
            float lengthSquared = travel.sqrMagnitude;
            float closestTime = lengthSquared > 0f
                ? Mathf.Clamp01(-Vector2.Dot(start, travel) / lengthSquared)
                : 0f;
            return (start + travel * closestTime).sqrMagnitude;
        }

        internal void MarkGrazed()
        {
            WasGrazed = true;
        }

        internal bool TryMarkGraceBlock()
        {
            if (showedGraceBlock)
                return false;
            showedGraceBlock = true;
            return true;
        }
    }
}
