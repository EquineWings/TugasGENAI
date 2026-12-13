using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    internal static class StageTwoFire
    {
        internal static readonly Color32 Gold = new Color32(251, 185, 84, 255);
        internal static readonly Color32 Lime = new Color32(213, 224, 75, 255);
        internal static readonly Color32 Green = new Color32(48, 225, 185, 255);
        internal static readonly Color32 Violet = new Color32(168, 132, 243, 255);
        internal static readonly Color32 Cyan = new Color32(143, 211, 255, 255);
        internal static readonly Color32 Pink = new Color32(237, 128, 153, 255);

        internal static Vector2 Direction(float degrees)
        {
            float t = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(t), Mathf.Sin(t));
        }

        internal static float Aim(Vector2 from, Vector2 player)
        {
            Vector2 d = player - from;
            return d.sqrMagnitude > .001f ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : -90f;
        }

        internal static void Shot(BulletPool pool, Vector2 origin, Vector2 player, float bearing, float speed,
            Color32 tint, BulletTemporal? schedule = null, bool needle = false)
        {
            if ((origin - player).sqrMagnitude < 1.15f * 1.15f || Mathf.Abs(origin.x) > 7.25f || Mathf.Abs(origin.y) > 9.7f)
                return;
            Vector2 velocity = Direction(bearing) * speed;
            if (schedule.HasValue)
                pool.SpawnTemporal(origin, velocity, tint, schedule.Value);
            else if (needle)
                pool.SpawnClockNeedle(origin, velocity, tint);
            else
                pool.Spawn(origin, velocity, tint: tint);
        }

        internal static void Fan(BulletPool pool, Vector2 origin, Vector2 player, float bearing, int count,
            float spacing, float speed, Color32 tint, BulletTemporal? schedule = null)
        {
            for (int i = 0; i < count; i++)
                Shot(pool, origin, player, bearing + (i - (count - 1) * .5f) * spacing, speed, tint, schedule);
        }
    }
}
