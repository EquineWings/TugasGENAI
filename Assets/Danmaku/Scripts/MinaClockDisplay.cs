using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    // World-space, non-colliding instruments. Lines sit underneath the projectile sorting order.
    internal sealed class MinaClockDisplay
    {
        private readonly LineRenderer rim, inner, ticks, sweep, sector, lockLine;

        internal MinaClockDisplay(LineRenderer existingAim)
        {
            lockLine = existingAim;
            rim = Line("Clock rim", 49, .03f, 1);
            inner = Line("Clock inner ring", 37, .021f, 1);
            ticks = Line("Twelve hour marks", 25, .055f, 1);
            sweep = Line("Long clock hand", 2, .065f, 2);
            sector = Line("Release sector", 2, .085f, 2);
            lockLine.sortingOrder = 3;
            lockLine.useWorldSpace = true;
            lockLine.positionCount = 2;
            Hide();
        }

        private LineRenderer Line(string label, int points, float width, int order)
        {
            var line = new GameObject(label, typeof(LineRenderer)).GetComponent<LineRenderer>();
            line.transform.SetParent(lockLine.transform.parent, false);
            line.sharedMaterial = lockLine.sharedMaterial;
            line.useWorldSpace = true;
            line.positionCount = points;
            line.startWidth = width;
            line.endWidth = width;
            line.sortingOrder = order;
            return line;
        }

        internal void Hide()
        {
            rim.enabled = inner.enabled = ticks.enabled = sweep.enabled = sector.enabled = lockLine.enabled = false;
        }

        internal void Show(Vector2 center, float rotation, float radius, Color32 tint, bool hands, float handAngle,
            bool locked, Vector2 lockOrigin, Vector2 lockDirection, bool warning, float warningAngle, float pulse)
        {
            rim.enabled = inner.enabled = ticks.enabled = radius > 0f;
            if (rim.enabled)
            {
                Circle(rim, center, radius, rotation, tint);
                Circle(inner, center, radius * .81f, -rotation, tint);
                for (int i = 0; i <= 24; i++)
                {
                    Vector2 d = StageTwoFire.Direction(rotation + i / 2 * 30f);
                    ticks.SetPosition(i, center + d * (i % 2 == 0 ? radius : radius * .90f));
                }
                Tint(ticks, tint, .36f);
            }
            sweep.enabled = hands;
            if (hands)
            {
                sweep.SetPosition(0, center);
                sweep.SetPosition(1, center + StageTwoFire.Direction(handAngle) * 3.27f);
                Tint(sweep, StageTwoFire.Gold, .54f);
            }
            lockLine.enabled = locked;
            if (locked)
            {
                lockLine.SetPosition(0, lockOrigin);
                lockLine.SetPosition(1, lockOrigin + lockDirection * 2.7f);
                Tint(lockLine, StageTwoFire.Cyan, .91f);
            }
            sector.enabled = warning;
            if (warning)
            {
                sector.SetPosition(0, center + StageTwoFire.Direction(warningAngle) * .43f);
                sector.SetPosition(1, center + StageTwoFire.Direction(warningAngle) * radius);
                Tint(sector, StageTwoFire.Gold, pulse);
            }
        }

        private static void Circle(LineRenderer line, Vector2 center, float radius, float rotation, Color color)
        {
            int end = line.positionCount - 1;
            for (int i = 0; i <= end; i++)
                line.SetPosition(i, center + radius * StageTwoFire.Direction(rotation + 360f * i / end));
            Tint(line, color, .24f);
        }

        private static void Tint(LineRenderer line, Color color, float alpha)
        {
            color.a = alpha;
            line.startColor = line.endColor = color;
        }
    }
}
