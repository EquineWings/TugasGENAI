using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    internal static class SangkaraPatterns
    {
        // Fixed lanes were authored against the original 360-pixel-wide arena.
        private const float HorizontalCoverageScale = GameManager.ReferenceWidth / 360f;
        private static readonly Color32 Pink = new Color32(240, 79, 120, 255);
        private static readonly Color32 Rose = new Color32(237, 128, 153, 255);
        private static readonly Color32 Gold = new Color32(251, 185, 84, 255);
        private static readonly Color32 Orange = new Color32(252, 167, 144, 255);
        private static readonly Color32 Red = new Color32(234, 79, 54, 255);
        private static readonly Color32 Violet = new Color32(168, 132, 243, 255);
        private static readonly Color32 Blue = new Color32(77, 155, 230, 255);
        private static readonly Color32 Cyan = new Color32(143, 211, 255, 255);
        private static readonly Color32 Emerald = new Color32(48, 225, 185, 255);
        private static readonly Color32 PaleTeal = new Color32(143, 248, 226, 255);
        private static readonly Color32 Lime = new Color32(213, 224, 75, 255);
        private static readonly Color32[] RainColors = { Cyan, Blue, Violet, Rose };
        private static readonly Color32[] SpiralColors = { Pink, Violet, Cyan };

        public static void FeatherFan(BulletEmitter emitter, Vector2 origin, Vector2 playerPosition, int wave)
        {
            int volley = wave % 3;
            float center = volley == 0 ? Aim(origin, playerPosition) : -90f + (volley == 1 ? -8f : 8f);
            const float originalSpacing = 11f;
            // Match the old fan's horizontal span relative to arena width at the same depth.
            float halfAngle = Mathf.Atan(Mathf.Tan(3f * originalSpacing * Mathf.Deg2Rad) * HorizontalCoverageScale);
            float spacing = volley == 0 ? originalSpacing : halfAngle * Mathf.Rad2Deg / 3f;
            FireSpread(emitter, origin, center, 7, spacing, 3.9f, volley == 0 ? Pink : volley == 1 ? Rose : Gold);
        }

        public static void GuardiansWarning(BulletEmitter emitter, Vector2 origin, Vector2 playerPosition, int volley)
        {
            if (volley % 2 == 0)
                FireSpread(emitter, origin, -90f + (volley % 4 == 0 ? -6f : 6f), 5, 15f, 3.6f);
            else
                AimedFeathers(emitter, origin, playerPosition);
        }

        public static void AimedFeathers(BulletEmitter emitter, Vector2 origin, Vector2 lockedTarget, bool waltzAccent = false)
        {
            FireSpread(emitter, origin, Aim(origin, lockedTarget), 3, 9f, 3.9f, waltzAccent ? Gold : null);
        }

        public static void RoyalSpiralAct(BulletEmitter emitter, Vector2 origin, float initialAngle, float elapsed,
            int act, float offsetStart, float speed)
        {
            const float angularSpeed = 110f;
            float rotation = elapsed * angularSpeed;
            float angle = initialAngle + rotation;
            FireAtAngle(emitter, origin, angle, speed, SpiralColors[act]);
            if (act == 1)
                FireAtAngle(emitter, origin, initialAngle + 160f - rotation, speed, Cyan);
            else if (act == 2)
            {
                float counterAtTurn = initialAngle + 160f - offsetStart * angularSpeed;
                float carriedAngle = counterAtTurn + (elapsed - offsetStart) * angularSpeed;
                float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(offsetStart, offsetStart + 1f, elapsed));
                FireAtAngle(emitter, origin, Mathf.LerpAngle(carriedAngle, angle + 57f, blend), speed, Pink);
            }
        }

        public static void CrownSpearChoreographed(BulletEmitter emitter, Vector2 origin, Vector2 lockedTarget,
            float speed, int volley)
        {
            const float spacing = 5.5f;
            float aim = Aim(origin, lockedTarget);
            // Alternating odd and even fans interleave their rays around the same locked aim.
            int count = volley == 0 ? 13 : 12;
            for (int i = 0; i < count; i++)
            {
                float angle = (aim + (i - (count - 1) * 0.5f) * spacing) * Mathf.Deg2Rad;
                Color32 tint = i == 0 || i == count - 1 ? Gold : volley == 0 ? Orange : Red;
                emitter.Fire(origin, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), speed, tint);
            }
        }

        public static float Aim(Vector2 origin, Vector2 target)
        {
            Vector2 offset = target - origin;
            return offset.sqrMagnitude > 0.0001f ? Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg : -90f;
        }

        public static void CrossfeatherChoreographed(BulletEmitter emitter, SangkaraPhaseTwo.CrossDirection axes,
            Vector2 corridor, Vector2 player, int beat, float speed)
        {
            if (axes != SangkaraPhaseTwo.CrossDirection.Vertical)
                FireOpposingLanes(emitter, corridor.y, player, beat, true, speed);
            if (axes != SangkaraPhaseTwo.CrossDirection.Horizontal)
                FireOpposingLanes(emitter, corridor.x, player, beat, false, speed);
        }

        private static void FireOpposingLanes(BulletEmitter emitter, float corridor, Vector2 player, int beat,
            bool horizontal, float speed)
        {
            const float outsideMargin = 1.25f;
            const float corridorHalfWidth = 1.4f;
            const float edgeGuard = 1.45f;
            const float nearbyLaneOmission = 0.60f;
            float boundary = horizontal ? GameManager.HalfWidth : GameManager.HalfHeight;
            float edge = boundary + outsideMargin;
            bool nearEntry = boundary - Mathf.Abs(horizontal ? player.x : player.y) < edgeGuard;
            float playerLane = horizontal ? player.y : player.x;
            int halfLaneCount = horizontal ? 4 : 5;
            float laneSpacing = horizontal ? 2.05f : 1.08f;
            float laneOffset = horizontal ? -0.6f : 0f;
            for (int lane = -halfLaneCount + beat % 2; lane <= halfLaneCount; lane += 2)
            {
                float authoredOffset = lane * laneSpacing + laneOffset;
                float offset = horizontal ? authoredOffset : authoredOffset * HorizontalCoverageScale;
                // Omit the mirrored pair if the player would meet it before having room to react.
                // Keep the same omitted lanes while measuring player proximity in world units.
                if (Mathf.Abs(authoredOffset - corridor) < corridorHalfWidth ||
                    (nearEntry && Mathf.Abs(offset - playerLane) < nearbyLaneOmission))
                    continue;

                Vector2 start = horizontal ? new Vector2(-edge, offset) : new Vector2(offset, -edge);
                Vector2 opposite = horizontal ? new Vector2(edge, offset) : new Vector2(offset, edge);
                float angle = horizontal ? 0f : 90f;
                // Zero spin lets these straight shots use the existing offscreen entry path.
                emitter.FirePolar(start, 0f, speed, angle, 0f, horizontal ? Cyan : Pink);
                emitter.FirePolar(opposite, 0f, speed, angle + 180f, 0f, horizontal ? Blue : Red);
            }
        }

        private static void FireSpread(BulletEmitter emitter, Vector2 origin, float center, int count,
            float spacing, float speed, Color32? tint = null)
        {
            for (int i = 0; i < count; i++)
                FireAtAngle(emitter, origin, center + (i - (count - 1) * 0.5f) * spacing, speed, tint);
        }

        private static void FireAtAngle(BulletEmitter emitter, Vector2 origin, float degrees, float speed, Color32? tint)
        {
            float angle = degrees * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            emitter.Fire(origin + direction * 0.55f, direction, speed, tint);
        }

        public static void PeacockRain(BulletEmitter emitter, int wave, float bossX)
        {
            const int lanes = 9;
            int safeLane = 1 + (wave * 2) % (lanes - 2);
            float sweep = wave % 3 == 0 ? 0f : wave % 3 == 1 ? 0.39f : -0.39f;
            float offset = Mathf.Clamp(sweep + bossX * 0.14f, -0.66f, 0.66f);
            for (int lane = 0; lane < lanes; lane++)
            {
                if (lane == safeLane || lane == safeLane + 1)
                    continue;

                float x = ((lane - 4) * 1.18f + offset) * HorizontalCoverageScale;
                emitter.Fire(new Vector2(x, GameManager.HalfHeight - 0.28f), Vector2.down, 4.25f, RainColors[lane % 4]);
            }
        }

        public static void EmeraldCrownWaltz(BulletEmitter emitter, Vector2 center, int wave)
        {
            float spin = wave % 4 < 2 ? 23f : -23f;
            float lowerGap = -90f + 29f * Mathf.Sin(wave * (Mathf.PI / 4f));
            const float lowerLaneY = -6.5f;
            float travel = (center.y - lowerLaneY - WaltzRing.Radius) / WaltzRing.Speed;
            float launchGap = lowerGap - spin * travel;
            const int count = 4 * 7;
            const float halfSector = 28f;
            for (int i = 0; i < count; i++)
            {
                float localAngle = (i + 0.5f) * (360f / count);
                if (localAngle < halfSector || localAngle > 360f - halfSector)
                    continue;

                Color32 tint = i % 7 == 3 ? Gold : (i / 7 + wave / 2) % 2 == 0 ? Emerald : PaleTeal;
                FirePetalBullet(emitter, center, WaltzRing, 4, launchGap, spin, 0f, localAngle, tint);
            }
        }

        public static void MandalaBloom(BulletEmitter emitter, Vector2 center, int petals, int wave, int cycle,
            float variation) =>
            FireMandala(emitter, center, petals, wave, cycle, variation, 15f, Rose, Emerald, Gold);

        public static void MandalaLayers(BulletEmitter emitter, Vector2 center, int petals, int wave, int cycle,
            float variation) =>
            FireMandala(emitter, center, petals, wave + 2, cycle, variation, -21f, Violet, PaleTeal, Gold);

        public static void MandalaAccents(BulletEmitter emitter, Vector2 center, int petals, int wave, int cycle,
            float variation) =>
            FireMandala(emitter, center, petals, wave + 4, cycle, variation, 12f, Violet, Cyan, Lime);

        private static void FireMandala(BulletEmitter emitter, Vector2 center, int petals, int wave, int cycle,
            float variation, float spin, Color32 outer, Color32 inner, Color32 accent)
        {
            if (cycle % 2 != 0)
                spin = -spin;

            float rotation = MandalaRotation(wave, cycle, variation);
            FireRosette(emitter, center, OuterPetals, petals, rotation, spin, 30, 0f, outer);
            FireRosette(emitter, center, InnerPetals, petals, rotation + 42f / petals, spin * 0.85f, 20,
                180f / petals, inner);

            // Sweep one accent spoke across the center below Sangkara as the slower layer arrives.
            // The other spokes still complete the full ring at equal angular intervals.
            const float approachDepth = 9f;
            float accentSpin = spin * 0.68f;
            float travel = (approachDepth - AccentPetals.Radius - AccentPetals.RadiusAmplitude) /
                (AccentPetals.Speed + AccentPetals.SpeedAmplitude);
            float approachAngle = -90f + 7f * Mathf.Sin(wave * 1.31f + cycle * 0.93f);
            FireRosette(emitter, center, AccentPetals, petals, approachAngle - accentSpin * travel,
                accentSpin, 12, 0f, accent);
        }

        public static void JudgmentPulse(BulletEmitter emitter, Vector2 origin, Vector2 lockedTarget)
        {
            float aim = Aim(origin, lockedTarget);
            if ((lockedTarget - origin).sqrMagnitude < 0.8f * 0.8f)
            {
                float radians = aim * Mathf.Deg2Rad;
                // Close-range pulses still pass through the locked point.
                origin -= new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 0.95f;
            }
            FireSpread(emitter, origin, aim, 3, 7f, 4.30f, Orange);
        }

        private static float MandalaRotation(int wave, int cycle, float variation) =>
            -90f + wave * 17f + cycle * 23f + 11f * variation * Mathf.Sin(wave * 1.1f + cycle);

        private static void FireRosette(BulletEmitter emitter, Vector2 center, RosetteLayer layer, int petals,
            float orientation, float spin, int targetCount, float petalPhase, Color32 tint)
        {
            int count = petals * Mathf.RoundToInt((float)targetCount / petals);
            float step = 360f / count;
            for (int i = 0; i < count; i++)
                FirePetalBullet(emitter, center, layer, petals, orientation, spin, petalPhase, i * step, tint);
        }

        private static void FirePetalBullet(BulletEmitter emitter, Vector2 center, RosetteLayer layer, int petals,
            float orientation, float spin, float petalPhase, float localAngle, Color32 tint)
        {
            float petal = Mathf.Cos(petals * (localAngle - petalPhase) * Mathf.Deg2Rad);
            float radius = layer.Radius + layer.RadiusAmplitude * petal;
            float speed = layer.Speed + layer.SpeedAmplitude * petal;
            emitter.FirePolar(center, radius, speed, orientation + localAngle, spin, tint);
        }

        private static readonly RosetteLayer WaltzRing = new RosetteLayer(0.82f, 0.28f, 3.3f, 0.18f);
        private static readonly RosetteLayer OuterPetals = new RosetteLayer(1.28f, 0.49f, 3.95f, 0.24f);
        private static readonly RosetteLayer InnerPetals = new RosetteLayer(0.65f, 0.23f, 3.30f, 0.16f);
        private static readonly RosetteLayer AccentPetals = new RosetteLayer(0.45f, 0.24f, 2.82f, 0.14f);

        private readonly struct RosetteLayer
        {
            public readonly float Radius;
            public readonly float RadiusAmplitude;
            public readonly float Speed;
            public readonly float SpeedAmplitude;

            public RosetteLayer(float radius, float radiusAmplitude, float speed, float speedAmplitude)
            {
                Radius = radius;
                RadiusAmplitude = radiusAmplitude;
                Speed = speed;
                SpeedAmplitude = speedAmplitude;
            }
        }
    }
}
