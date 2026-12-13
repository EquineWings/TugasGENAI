using UnityEngine;
using UnityEngine.InputSystem;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-90)]
    public sealed class RunUpgrades : MonoBehaviour
    {
        public enum Branch { Damage, Efficiency, GrazeRange }

        public const int MaxLevel = 3;
        [SerializeField] private GameManager game;
        [SerializeField] private bool enableDebugReward;

        private readonly int[] levels = new int[3];
        public bool IsSelecting { get; private set; }
        public int Level(Branch branch) => levels[(int)branch];
        internal void Restore(int damage, int efficiency, int graze)
        {
            levels[0] = Mathf.Clamp(damage, 0, MaxLevel);
            levels[1] = Mathf.Clamp(efficiency, 0, MaxLevel);
            levels[2] = Mathf.Clamp(graze, 0, MaxLevel);
        }
        public float DamageMultiplier => 1f + 0.15f * Level(Branch.Damage);
        public float GrazeMultiplier => 1f + 0.10f * Level(Branch.GrazeRange);

        // Round fractional SP costs up so the displayed and spent amounts match.
        public int DiscountedCost(int cost) => (cost * (10 - Level(Branch.Efficiency)) + 9) / 10;

        public bool TryOpenReward()
        {
            if (!game.IsPlaying || game.PresentationActive || IsSelecting ||
                (levels[0] == MaxLevel && levels[1] == MaxLevel && levels[2] == MaxLevel))
                return false;

            IsSelecting = true;
            return true;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (IsSelecting)
            {
                if (keyboard.digit1Key.wasPressedThisFrame)
                    TrySelect(Branch.Damage);
                else if (keyboard.digit2Key.wasPressedThisFrame)
                    TrySelect(Branch.Efficiency);
                else if (keyboard.digit3Key.wasPressedThisFrame)
                    TrySelect(Branch.GrazeRange);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            else if (enableDebugReward && game.CombatActive && keyboard.uKey.wasPressedThisFrame)
            {
                TryOpenReward();
            }
#endif
        }

        public int SelectionFrame { get; private set; } = -1;

        public bool TrySelect(Branch branch)
        {
            if (!IsSelecting || Level(branch) >= MaxLevel)
                return false;

            levels[(int)branch]++;
            SelectionFrame = Time.frameCount;
            IsSelecting = false;
            return true;
        }
    }
}
