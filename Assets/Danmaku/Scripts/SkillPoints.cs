using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class SkillPoints : MonoBehaviour
    {
        public const int Maximum = 100;
        private const int PointsPerGraze = 5;

        [SerializeField] private GameManager game;
        public int Current { get; private set; }
        internal void Restore(int value) => Current = Mathf.Clamp(value, 0, Maximum);

        private void OnEnable() => game.Grazed += EarnGraze;
        private void OnDisable() => game.Grazed -= EarnGraze;

        private void EarnGraze()
        {
            int previous = Current;
            Current = Mathf.Min(Maximum, Current + PointsPerGraze);
            StageOneBalanceTelemetry.Current?.Graze(Current - previous);
        }

        internal bool TrySpend(int cost)
        {
            if (Current < cost)
                return false;
            Current -= cost;
            return true;
        }
    }
}
