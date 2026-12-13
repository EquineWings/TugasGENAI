using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    internal sealed class SangkaraFinalSpell
    {
        private enum Sequence { Opening, Convergence, Judgment }

        private const float SequenceDuration = 7f;
        private const float PulseWarning = 0.60f;
        private readonly int petals;
        private Sequence sequence;
        private float elapsed;
        private float nextWave = 0.65f;
        private float nextPulse = 0.70f;
        private float pulseRemaining;
        private int wave;
        private int pulses;
        private int cycle;
        private float variation;
        private float pressure;

        public SangkaraFinalSpell(int petals) => this.petals = Mathf.Clamp(petals, 4, 8);

        public string SequenceName => sequence switch
        {
            Sequence.Opening => "Opening Crown",
            Sequence.Convergence => "Feather Convergence",
            _ => "Royal Judgment"
        };

        public bool AimPending { get; private set; }
        public Vector2 LockedTarget { get; private set; }

        public void Advance(float delta, bool allowFire, BulletEmitter emitter, Vector2 origin, Vector2 player,
            float healthFraction)
        {
            // Ramp after damage so even a large hit cannot jump immediately to the new cadence.
            float variationTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 0.30f, healthFraction));
            float pressureTarget = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.30f, 0f, healthFraction));
            variation = Mathf.MoveTowards(variation, variationTarget, delta * 0.65f);
            pressure = Mathf.MoveTowards(pressure, pressureTarget, delta * 0.65f);

            elapsed += delta;
            if (elapsed >= SequenceDuration)
            {
                if (sequence == Sequence.Judgment)
                    cycle++;
                sequence = sequence == Sequence.Judgment ? Sequence.Opening : sequence + 1;
                elapsed -= SequenceDuration;
                wave = 0;
                pulses = 0;
                nextWave = 0.65f;
                nextPulse = 0.70f;
                AimPending = false;
            }

            if (!allowFire)
                return;

            switch (sequence)
            {
                case Sequence.Opening:
                    if (wave < 4 && elapsed >= nextWave)
                    {
                        SangkaraPatterns.MandalaBloom(emitter, origin, petals, wave++, cycle, variation);
                        nextWave += 0.92f * CadenceScale;
                    }
                    break;
                case Sequence.Convergence:
                    if (wave < 4 && elapsed >= nextWave)
                    {
                        SangkaraPatterns.MandalaLayers(emitter, origin, petals, wave++, cycle, variation);
                        nextWave += 1.02f * CadenceScale;
                    }
                    break;
                case Sequence.Judgment:
                    AdvanceJudgment(delta, emitter, origin, player);
                    break;
            }
        }

        private float CadenceScale => Mathf.Lerp(1f, 0.84f, pressure);

        private void AdvanceJudgment(float delta, BulletEmitter emitter, Vector2 origin, Vector2 player)
        {
            if (AimPending)
            {
                pulseRemaining -= delta;
                if (pulseRemaining <= 0f)
                {
                    SangkaraPatterns.JudgmentPulse(emitter, origin, LockedTarget);
                    AimPending = false;
                    pulses++;
                }
            }
            else if (elapsed >= nextPulse && elapsed <= SequenceDuration - PulseWarning - 0.18f &&
                     (pulses < 3 || (pulses == 3 && pressure >= 0.55f)))
            {
                LockedTarget = player;
                AimPending = true;
                pulseRemaining = PulseWarning;
                nextPulse += Mathf.Lerp(2.05f, 1.68f, pressure);
            }

            if (elapsed <= 4.4f && elapsed >= nextWave)
            {
                SangkaraPatterns.MandalaAccents(emitter, origin, petals, wave++, cycle, variation);
                nextWave += 1.22f * CadenceScale;
            }
        }
    }
}
