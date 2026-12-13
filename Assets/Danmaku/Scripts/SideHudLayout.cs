using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class SideHudLayout : MonoBehaviour
    {
        [SerializeField] private Camera playfieldCamera;
        [SerializeField] private RectTransform leftPanel;
        [SerializeField] private RectTransform rightPanel;
        [SerializeField] private RectTransform[] arcadeBackdrop;
        [SerializeField] private RectTransform arcadeFrame;

        private const float Padding = 16f;
        private const float ArcadeMargin = 8f;
        private const float ArcadeGap = 12f;
        private const float FrameInset = 3f;
        private Vector2 previousScreen;
        private Vector2 previousCanvas;

        private void LateUpdate()
        {
            if (arcadeBackdrop != null && arcadeBackdrop.Length == 4)
            {
                Vector2 screen = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
                Vector2 canvas = ((RectTransform)transform).rect.size;
                if (screen != previousScreen || canvas != previousCanvas)
                {
                    previousScreen = screen;
                    previousCanvas = canvas;
                    ApplyArcadeLayout(screen);
                }
                return;
            }

            float leftEdge = playfieldCamera.WorldToViewportPoint(Vector3.left * GameManager.HalfWidth).x;
            float rightEdge = playfieldCamera.WorldToViewportPoint(Vector3.right * GameManager.HalfWidth).x;
            Layout(leftPanel, 0f, Mathf.Clamp01(leftEdge));
            Layout(rightPanel, Mathf.Clamp01(rightEdge), 1f);
        }

        private void ApplyArcadeLayout(Vector2 screen)
        {
            Vector2 fieldSize = new Vector2(GameManager.ReferenceWidth, GameManager.ReferenceHeight);
            Vector2 sidebar = rightPanel.sizeDelta;
            float groupWidth = fieldSize.x + ArcadeGap + sidebar.x;
            float groupHeight = Mathf.Max(fieldSize.y, sidebar.y);
            float scale = Mathf.Min(screen.x / (groupWidth + 2f * ArcadeMargin),
                screen.y / (groupHeight + 2f * ArcadeMargin));
            float left = (screen.x - groupWidth * scale) * 0.5f;
            float bottom = (screen.y - fieldSize.y * scale) * 0.5f;
            var field = new Rect(left / screen.x, bottom / screen.y,
                fieldSize.x * scale / screen.x, fieldSize.y * scale / screen.y);

            // Keep the camera's projection matched to the field, independent of the outer window.
            playfieldCamera.rect = field;
            playfieldCamera.orthographicSize = GameManager.HalfHeight;
            playfieldCamera.aspect = fieldSize.x / fieldSize.y;

            float sideX = field.xMax + (ArcadeGap + sidebar.x * 0.5f) * scale / screen.x;
            rightPanel.anchorMin = rightPanel.anchorMax = new Vector2(sideX, 0.5f);
            rightPanel.anchoredPosition = Vector2.zero;
            float canvasScale = scale * ((RectTransform)transform).rect.height / screen.y;
            rightPanel.localScale = Vector3.one * canvasScale;

            SetRegion(arcadeBackdrop[0], 0f, 0f, field.xMin, 1f);
            SetRegion(arcadeBackdrop[1], field.xMax, 0f, 1f, 1f);
            SetRegion(arcadeBackdrop[2], field.xMin, 0f, field.xMax, field.yMin);
            SetRegion(arcadeBackdrop[3], field.xMin, field.yMax, field.xMax, 1f);

            if (arcadeFrame != null)
            {
                float bx = FrameInset * scale / screen.x;
                float by = FrameInset * scale / screen.y;
                SetRegion(arcadeFrame, field.xMin - bx, field.yMin - by, field.xMax + bx, field.yMax + by);
            }
        }

        private static void SetRegion(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void Layout(RectTransform panel, float start, float end)
        {
            Rect canvas = ((RectTransform)transform).rect;
            float width = canvas.width * (end - start);
            float scale = Mathf.Min(Mathf.Min(1f, (width - Padding * 2f) / panel.sizeDelta.x),
                (canvas.height - Padding * 2f) / panel.sizeDelta.y);
            bool visible = scale > 0f;
            if (panel.gameObject.activeSelf != visible)
                panel.gameObject.SetActive(visible);
            if (!visible)
                return;

            Vector2 anchor = new Vector2((start + end) * 0.5f, 0.5f);
            panel.anchorMin = anchor;
            panel.anchorMax = anchor;
            panel.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
