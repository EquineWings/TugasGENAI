using UnityEngine;
using UnityEngine.InputSystem;

namespace CrownOfFeathers.Danmaku
{
    [DefaultExecutionOrder(-50)]
    public sealed class DanmakuPlayerController : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private GameObject focusMarker;
        [SerializeField, Min(0f)] private float normalSpeed = 6f;
        [SerializeField, Min(0f)] private float focusSpeed = 2.5f;
        [SerializeField, Min(0f)] private float edgePadding = 0.375f;

        private void Update()
        {
            if (game.PauseBlockedThisFrame)
                return;
            // Recovery is shown by StageOnePlayerArt's tint. Keep Nadia visible while it plays.
            body.enabled = game.IsPlaying;

            Keyboard keyboard = Keyboard.current;
            bool canMove = game.CombatActive && keyboard != null;
            bool focused = canMove && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
            focusMarker.SetActive(focused);
            if (!canMove)
                return;

            int horizontal = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                                  keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
            int vertical = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                                keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            Vector2 direction = new Vector2(horizontal, vertical).normalized;
            Vector3 position = transform.position;
            position += (Vector3)(direction * ((focused ? focusSpeed : normalSpeed) * Time.deltaTime));
            float limitX = GameManager.HalfWidth - edgePadding;
            float limitY = GameManager.HalfHeight - edgePadding;
            position.x = Mathf.Clamp(position.x, -limitX, limitX);
            position.y = Mathf.Clamp(position.y, -limitY, limitY);
            transform.position = position;
        }

        private static int Axis(bool positive, bool negative)
        {
            return (positive ? 1 : 0) - (negative ? 1 : 0);
        }
    }
}
