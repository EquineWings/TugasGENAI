using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed class MainMenuAtmosphere : MonoBehaviour
    {
        [SerializeField] private RectTransform weather;
        [SerializeField] private Image[] snow;
        [SerializeField] private Image feather;
        [SerializeField] private CanvasGroup options;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private CanvasGroup title;
        [SerializeField] private CanvasGroup subtitle;
        [SerializeField] private Image fadeCurtain;
        [SerializeField, Min(.01f)] private float entranceDuration = .64f;
        [SerializeField, Min(0f)] private float subtitleDelay = .19f;
        [SerializeField, Min(.01f)] private float controlsDuration = .20f;
        [SerializeField, Min(.01f)] private float startFadeDuration = .50f;
        [SerializeField, Min(0f)] private float entranceRise = 12f;
        [SerializeField, Min(0f)] private float controlsSlide = 12f;

        private RectTransform titleRect;
        private RectTransform subtitleRect;
        private RectTransform controlsRect;
        private Vector2 titleHome;
        private Vector2 subtitleHome;
        private Vector2 controlsHome;
        private bool controlsTarget;
        private bool departing;
        private float controlsProgress;
        private float elapsed;

        internal bool CanUseOptions => !departing && !controlsTarget && controlsProgress == 0f;

        private void Awake()
        {
            controlsRect = (RectTransform)controls.transform;
            controlsHome = controlsRect.anchoredPosition;
            if (title != null && subtitle != null)
            {
                titleRect = (RectTransform)title.transform;
                subtitleRect = (RectTransform)subtitle.transform;
                titleHome = titleRect.anchoredPosition;
                subtitleHome = subtitleRect.anchoredPosition;
            }
            if (fadeCurtain != null)
                fadeCurtain.enabled = false;
            ApplyEntrance();
            ApplyPanels();
        }

        internal void SetControls(bool visible)
        {
            controlsTarget = visible;
            ApplyPanels();
        }

        internal IEnumerator FadeToDark()
        {
            departing = true;
            ApplyPanels();
            if (fadeCurtain == null)
                yield break;
            fadeCurtain.enabled = true;
            float time = 0f;
            SetCurtainAlpha(0f);
            while (time < startFadeDuration)
            {
                yield return null;
                time += Time.unscaledDeltaTime;
                SetCurtainAlpha(Ease(time / startFadeDuration));
            }
        }

        private void SetCurtainAlpha(float alpha)
        {
            Color color = fadeCurtain.color;
            color.a = alpha;
            fadeCurtain.color = color;
        }

        private void LateUpdate()
        {
            // Ignore long scene-loading frames when revealing the title.
            float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
            elapsed += step;
            if (elapsed - step < entranceDuration + subtitleDelay)
                ApplyEntrance();
            float progress = Mathf.MoveTowards(controlsProgress, controlsTarget ? 1f : 0f,
                Time.unscaledDeltaTime / controlsDuration);
            if (progress != controlsProgress)
            {
                controlsProgress = progress;
                ApplyPanels();
            }
            AnimateWeather();
        }

        private void ApplyEntrance()
        {
            if (titleRect == null)
                return;
            float heading = Ease(elapsed / entranceDuration);
            float second = Ease((elapsed - subtitleDelay) / entranceDuration);
            title.alpha = heading;
            subtitle.alpha = second;
            titleRect.anchoredPosition = titleHome - Vector2.up * (entranceRise * (1f - heading));
            subtitleRect.anchoredPosition = subtitleHome - Vector2.up * (entranceRise * .5f * (1f - second));
        }

        private void ApplyPanels()
        {
            float opened = Ease(controlsProgress);
            options.alpha = 1f - opened;
            controls.alpha = opened;
            controlsRect.anchoredPosition = controlsHome - Vector2.right * (controlsSlide * (1f - opened));
            options.interactable = options.blocksRaycasts = CanUseOptions;
            controls.interactable = controls.blocksRaycasts = !departing && controlsTarget && opened >= .5f;
            options.gameObject.SetActive(!controlsTarget || controlsProgress < 1f);
            controls.gameObject.SetActive(controlsTarget || controlsProgress > 0f);
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        private void AnimateWeather()
        {
            Vector2 size = weather.rect.size;
            for (int i = 0; i < snow.Length; i++)
            {
                float seed = i * .618034f;
                float y = 1f - Mathf.Repeat(seed + elapsed * (.031f + (i % 5) * .008f), 1f);
                float x = .53f + Mathf.Repeat(seed * 1.63f, 1f) * .45f;
                Vector2 pos = new Vector2((x - .5f) * size.x + Mathf.Sin(elapsed * .52f + i) * 12f, (y - .5f) * size.y);
                snow[i].rectTransform.anchoredPosition = new Vector2(Mathf.Round(pos.x), Mathf.Round(pos.y));
            }

            float sweep = Mathf.Repeat(elapsed + 5f, 13f);
            feather.enabled = sweep < 5f;
            if (!feather.enabled)
                return;
            float fraction = sweep / 5f;
            float lift = Mathf.Sin(sweep * 1.7f);
            feather.rectTransform.anchoredPosition = new Vector2(size.x * (.42f - fraction * .29f), size.y * (.32f - fraction * .49f) + 19f * lift);
            feather.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 37f * lift - 30f);
            feather.color = new Color(.77f, .86f, 1f, Mathf.Sin(fraction * Mathf.PI) * .53f);
        }
    }
}
