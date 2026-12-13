using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    // Every launch owns its schedule. No callback can outlive a pooled bullet.
    internal readonly struct BulletTemporal
    {
        internal enum State { Normal, Slow, Stasis, Warning }
        internal static readonly Color32 SlowColor = new Color32(48, 225, 185, 255);
        internal static readonly Color32 StasisColor = new Color32(168, 132, 243, 255);
        internal static readonly Color32 WarningColor = new Color32(251, 185, 84, 255);
        internal readonly float SlowEnd, StasisEnd, ReleaseAt;
        private readonly float slow, stasis;

        internal BulletTemporal(float slow, float stasis = 0f, float warning = .48f, float delay = 0f)
        {
            this.slow = Mathf.Max(0f, slow);
            this.stasis = Mathf.Max(0f, stasis);
            delay = Mathf.Max(0f, delay);
            SlowEnd = delay + this.slow;
            StasisEnd = SlowEnd + this.stasis;
            ReleaseAt = StasisEnd + Mathf.Max(.45f, warning);
        }

        internal State At(float time)
        {
            if (time < SlowEnd - slow || time >= ReleaseAt) return State.Normal;
            if (time < SlowEnd) return State.Slow;
            return time < StasisEnd ? State.Stasis : State.Warning;
        }

        // Integrate across state boundaries so the trajectory does not depend on frame rate.
        internal float Movement(float from, float to)
        {
            float slowTime = Mathf.Max(0f, Mathf.Min(to, SlowEnd) - Mathf.Max(from, SlowEnd - slow));
            float halted = stasis > 0f ? Mathf.Max(0f, Mathf.Min(to, ReleaseAt) - Mathf.Max(from, SlowEnd)) : 0f;
            float warningSlow = stasis == 0f ? Mathf.Max(0f, Mathf.Min(to, ReleaseAt) - Mathf.Max(from, StasisEnd)) : 0f;
            return Mathf.Max(0f, to - from - .75f * (slowTime + warningSlow) - halted);
        }
    }
}
