using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    internal sealed class SangkaraPhaseTwo
    {
        [System.Serializable]
        internal sealed class Tuning
        {
            [Min(0.01f)] public float spiralInterval = 0.125f;
            [Min(0.1f)] public float spiralSpeed = 4.35f;
            [Min(0.01f)] public float spearWarning = 0.45f;
            [Tooltip("Stationary recovery time after the Crown Spear firing sequence.")]
            [Min(0.01f)] public float spearVolleyInterval = 0.30f;
            [Min(0.1f)] public float spearSpeed = 4.55f;
            [Tooltip("Time for two Crossfeather waves. Waves use half this value.")]
            [Min(0.01f)] public float crossfeatherInterval = 0.78f;
            [Tooltip("Base projectile speed. Crossfeather applies an 18% increase.")]
            [Min(0.1f)] public float crossfeatherSpeed = 4.35f;
            [Min(0f)] public float patternBreather = 2.9f;
        }

        private enum Attack { Spiral, Spear, Crossfeather }
        private enum SpearStep { Moving, Aiming, Firing, Recovery }
        internal enum CrossDirection { Horizontal, Vertical, Both }

        private const float SpiralCounterStart = 4f;
        private const float SpiralOffsetStart = 9f;
        private const float SpiralEnd = 14f;
        private const int SpearCycles = 4;
        private const int SpearVolleys = 2;
        private const float SpearVolleySpacing = 0.22f;
        private const float SpearCycleLength = 2.65f;
        private const int CrossWavesPerDirection = 8;
        private static readonly float[] SpearHeights = { 0.72f, 0.42f, 0.84f, 0.55f };

        private readonly Tuning tuning;
        private Attack attack;
        private SpearStep spearStep;
        private int wave;
        private int loop;
        private bool spearStartsLeft;
        private int spearVolley;
        private float elapsed;
        private float remaining;
        private float initialSpiralAngle;
        private float spiralStartedAt;
        private bool intermission;

        public string AttackName => attack switch
        {
            Attack.Spiral => "Royal Spiral",
            Attack.Spear => "Crown Spear",
            _ => "Crossfeather Burst"
        };

        public bool MovingToSpearPosition => attack == Attack.Spear && !intermission && spearStep == SpearStep.Moving;
        public bool HoldPosition => attack == Attack.Spear && !intermission && spearStep != SpearStep.Moving;
        public bool ShowAim => HoldPosition && spearStep == SpearStep.Aiming;
        public Vector2 LockedTarget { get; private set; }
        public Vector2 SpearDestination => new Vector2((wave % 2 == 0) == spearStartsLeft ? 0.18f : 0.82f,
            SpearHeights[(wave + loop) % SpearHeights.Length]);

        private CrossDirection CrossAxes => (wave / CrossWavesPerDirection) switch
        {
            0 => CrossDirection.Horizontal,
            1 => CrossDirection.Vertical,
            _ => CrossDirection.Both
        };
        private float CrossInterval => Mathf.Clamp(tuning.crossfeatherInterval * 0.5f, 0.30f, 0.45f);

        public SangkaraPhaseTwo(Tuning tuning, Vector2 player)
        {
            this.tuning = tuning;
            Begin(Attack.Spiral, player);
        }

        public void Advance(float delta, bool allowFire, BulletEmitter emitter, Vector2 origin, Vector2 player,
            bool reachedSpearPosition)
        {
            elapsed += delta;
            remaining -= delta;
            if (intermission)
            {
                if (remaining <= 0f)
                    AdvanceAttack(player, origin);
                return;
            }

            switch (attack)
            {
                case Attack.Spiral:
                    if (elapsed >= SpiralEnd)
                        AdvanceAttack(player, origin);
                    else
                        AdvanceSpiral(allowFire, emitter, origin);
                    break;
                case Attack.Spear:
                    AdvanceSpear(allowFire, emitter, origin, player, reachedSpearPosition);
                    break;
                case Attack.Crossfeather:
                    if (remaining <= 0f && allowFire)
                        AdvanceCrossfeather(emitter, player);
                    break;
            }
        }

        private void AdvanceSpiral(bool allowFire, BulletEmitter emitter, Vector2 origin)
        {
            if (remaining > 0f || !allowFire)
                return;

            if (wave == 0)
            {
                initialSpiralAngle = SangkaraPatterns.Aim(origin, LockedTarget);
                spiralStartedAt = elapsed;
            }

            int act = elapsed < SpiralCounterStart ? 0 : elapsed < SpiralOffsetStart ? 1 : 2;
            SangkaraPatterns.RoyalSpiralAct(emitter, origin, initialSpiralAngle, elapsed - spiralStartedAt, act,
                SpiralOffsetStart - spiralStartedAt, tuning.spiralSpeed);
            wave++;
            float spacing = act == 0 ? 1.9f : act == 1 ? 1.5f : 1.25f;
            float release = Mathf.InverseLerp(13.3f, SpiralEnd, elapsed);
            remaining = tuning.spiralInterval * (spacing + release);
        }

        private void AdvanceSpear(bool allowFire, BulletEmitter emitter, Vector2 origin, Vector2 player,
            bool reachedSpearPosition)
        {
            switch (spearStep)
            {
                case SpearStep.Moving:
                    if (reachedSpearPosition)
                    {
                        LockedTarget = player;
                        spearVolley = 0;
                        spearStep = SpearStep.Aiming;
                        remaining = Mathf.Max(0.72f, tuning.spearWarning);
                    }
                    break;
                case SpearStep.Aiming:
                case SpearStep.Firing:
                    if (remaining <= 0f && allowFire)
                    {
                        SangkaraPatterns.CrownSpearChoreographed(emitter, origin, LockedTarget, tuning.spearSpeed,
                            spearVolley);
                        if (++spearVolley < SpearVolleys)
                        {
                            spearStep = SpearStep.Firing;
                            remaining = SpearVolleySpacing;
                        }
                        else
                        {
                            spearStep = SpearStep.Recovery;
                            remaining = tuning.spearVolleyInterval;
                        }
                    }
                    break;
                case SpearStep.Recovery:
                    if (remaining > 0f || elapsed < SpearCycleLength)
                        return;

                    if (++wave == SpearCycles)
                        Rest(Mathf.Min(2.1f, tuning.patternBreather));
                    else
                    {
                        elapsed = 0f;
                        spearStep = SpearStep.Moving;
                    }
                    break;
            }
        }

        private void AdvanceCrossfeather(BulletEmitter emitter, Vector2 player)
        {
            int beat = wave % CrossWavesPerDirection;
            float side = loop % 2 == 0 ? 1f : -1f;
            float drift = (beat - 3.5f) * 0.12f;
            // The vertical and combined runs share an opening while earlier waves travel.
            Vector2 corridor = new Vector2(side * (0.9f + drift),
                -5.7f + (CrossAxes == CrossDirection.Both ? 1f : 0f) + drift);
            SangkaraPatterns.CrossfeatherChoreographed(emitter, CrossAxes, corridor, player, beat,
                tuning.crossfeatherSpeed * 1.18f);
            if (++wave == CrossWavesPerDirection * 3)
                Rest(tuning.patternBreather);
            else
                remaining += CrossInterval;
        }

        private void AdvanceAttack(Vector2 player, Vector2 origin)
        {
            Attack next = attack switch
            {
                Attack.Spiral => Attack.Spear,
                Attack.Spear => Attack.Crossfeather,
                _ => Attack.Spiral
            };
            if (next == Attack.Spiral)
                loop++;
            if (next == Attack.Spear)
                spearStartsLeft = origin.x >= 0f;
            Begin(next, player);
        }

        private void Begin(Attack next, Vector2 player)
        {
            attack = next;
            intermission = false;
            wave = 0;
            elapsed = 0f;
            remaining = next == Attack.Crossfeather ? CrossInterval : 0.30f;
            spearStep = SpearStep.Moving;
            LockedTarget = player;
        }

        private void Rest(float seconds)
        {
            intermission = true;
            remaining = seconds;
        }
    }
}
