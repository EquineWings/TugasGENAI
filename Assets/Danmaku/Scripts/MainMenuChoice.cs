using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed class MainMenuChoice : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image marker;
        [SerializeField, Min(.01f)] private float selectDuration = .13f;
        [SerializeField, Min(.01f)] private float confirmDuration = .16f;
        private Button button;
        private float selection;
        private float pressedUntil;

        private void Awake() => button = GetComponent<Button>();

        private void LateUpdate()
        {
            var events = EventSystem.current;
            bool focused = events != null && events.currentSelectedGameObject == gameObject;
            float delta = Time.unscaledDeltaTime;
            selection = Mathf.MoveTowards(selection, focused ? 1f : 0f, delta / selectDuration);
            float emphasis = Mathf.SmoothStep(0f, 1f, selection);
            float pulse = Mathf.Clamp01((pressedUntil - Time.unscaledTime) / confirmDuration);
            label.color = Color.Lerp(Color.Lerp(StageOneTypography.Paper, StageOneTypography.Gold, emphasis), Color.white, pulse);
            marker.enabled = selection > 0f;
            if (marker.enabled)
            {
                marker.color = new Color(1f, 1f, 1f, emphasis);
                marker.rectTransform.anchoredPosition = new Vector2(-18f - 6f * (1f - emphasis), 0f);
                marker.rectTransform.localScale = Vector3.one * (1f + .10f * pulse);
            }
        }

        private void OnDisable()
        {
            selection = 0f;
            pressedUntil = 0f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            var events = EventSystem.current;
            if (events == null || events.currentSelectedGameObject == gameObject || !button.IsInteractable())
                return;
            events.SetSelectedGameObject(gameObject);
            StageAudioManager.Play(StageAudioSettings.Cue.MenuNavigation);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && button.IsInteractable())
                Confirm();
        }

        internal void Confirm() => pressedUntil = Time.unscaledTime + confirmDuration;
    }
}
