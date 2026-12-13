using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrownOfFeathers.Danmaku
{
    public sealed partial class DialoguePresenter
    {
        [Header("Cutscene motion")]
        [SerializeField, Min(0f)] private float portraitEntranceDuration = 0.25f;
        [SerializeField, Min(0f)] private float portraitSlidePixels = 26f;
        [SerializeField, Min(0f)] private float reactionDuration = 0.18f;
        [SerializeField, Min(1f)] private float expressionPopScale = 1.065f;
        [SerializeField, Min(0f)] private float panelSlidePixels = 8f;
        [SerializeField, Min(0f)] private float continueBouncePixels = 3f;
        [SerializeField, Min(0.1f)] private float continueBouncePeriod = 0.65f;
        [SerializeField, Min(0f)] private float introSweepDuration = 0.38f;
        [SerializeField, Min(0f)] private float speakerAccentDuration = 0.20f;
        [SerializeField, Min(0f)] private float continuePopDuration = 0.16f;
        [SerializeField, Min(0f)] private float introImpactDuration = 0.36f;

        private static readonly Color Gold = new Color32(251, 185, 84, 255);
        private static readonly Color NadiaAccent = new Color32(143, 211, 255, 255);
        private static readonly Color Ink = new Color32(46, 34, 47, 255);
        private PortraitMotion leftMotion;
        private PortraitMotion rightMotion;
        private RectTransform panelRect;
        private Vector2 panelHome;
        private Vector2 continueHome;
        private Vector3 continueScale;
        private Vector3 nameplateAccentScale;
        private Vector3 speakerScale;
        private Image nameplateAccent;
        private Image continueSpark;
        private Image introDim;
        private Image introCrown;
        private Image introSweep;
        private Image introRule;
        private Image[] introSparks;
        private Sprite crownSprite;
        private Sprite sparkleSprite;
        private float motionTime;
        private float continueTime;
        private float speakerAccentTime;
        private Side? lastSpeaker;

        private void InitializeMotion()
        {
            panelRect = (RectTransform)panel.transform;
            panelHome = panelRect.anchoredPosition;
            continueHome = continueIcon != null ? continueIcon.rectTransform.anchoredPosition : Vector2.zero;
            continueScale = continueIcon != null ? continueIcon.rectTransform.localScale : Vector3.one;
            speakerScale = speaker.rectTransform.localScale;
            if (advancePrompt is TMP_Text prompt)
                prompt.text = "Z / Enter / A";

            crownSprite = MakeMotif(new[] { "100010001", "110111011", "111111111", "011111110", "011111110" });
            sparkleSprite = MakeMotif(new[] { "00100", "00100", "11111", "00100", "00100" });
            if (continueIcon != null)
            {
                continueSpark = MakeImage(panelRect, "Continue Spark", new Vector2(6f, 6f));
                continueSpark.sprite = sparkleSprite;
            }
            leftMotion = new PortraitMotion(this, leftPortrait, -1f);
            rightMotion = new PortraitMotion(this, rightPortrait, 1f);

            var plate = panelRect.Find("Figma Speaker Nameplate");
            if (plate != null)
            {
                nameplateAccent = MakeImage(plate, "Speaker Accent", new Vector2(2f, 12f));
                nameplateAccent.rectTransform.anchorMin = nameplateAccent.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                nameplateAccent.rectTransform.anchoredPosition = new Vector2(2f, 0f);
                nameplateAccentScale = nameplateAccent.rectTransform.localScale;
            }
            introDim = MakeImage(panelRect.parent, "Boss Reveal Backdrop", Vector2.zero);
            introDim.rectTransform.anchorMin = Vector2.zero;
            introDim.rectTransform.anchorMax = Vector2.one;
            introDim.color = Ink;
            introCrown = MakeImage(panelRect, "Boss Reveal Crown", new Vector2(27f, 15f));
            introCrown.sprite = crownSprite;
            introCrown.color = Gold;
            introCrown.rectTransform.anchoredPosition = new Vector2(108f, 54f);
            introSweep = MakeImage(panelRect, "Boss Reveal Light Sweep", new Vector2(46f, 2f));
            introRule = MakeImage(panelRect, "Boss Reveal Gold Rule", new Vector2(0f, 1f));
            introRule.rectTransform.anchoredPosition = new Vector2(0f, 37f);
            introRule.color = Gold;
            introSparks = new Image[4];
            for (int i = 0; i < introSparks.Length; i++)
            {
                introSparks[i] = MakeImage(panelRect, "Boss Reveal Spark", Vector2.one * (i % 2 == 0 ? 7f : 5f));
                introSparks[i].sprite = sparkleSprite;
            }
            ResetMotion();
            panel.SetActive(false);
        }

        private void BeginMotion()
        {
            ResetMotion();
            motionTime = 0f;
            continueTime = 0f;
            introDim.transform.SetSiblingIndex(panelRect.GetSiblingIndex() - 1);
            introDim.enabled = introCrown.enabled = introSweep.enabled = bossIntro;
            introRule.enabled = bossIntro;
            UpdateMotion(0f);
        }

        private void UpdateMotion(float delta)
        {
            motionTime += delta;
            speakerAccentTime += delta;
            float emphasis = 1f - Progress(speakerAccentTime, speakerAccentDuration);
            if (nameplateAccent != null)
                nameplateAccent.rectTransform.localScale = nameplateAccentScale * (1f + 0.4f * emphasis * emphasis);
            if (!bossIntro)
                speaker.rectTransform.localScale = speakerScale * (1f + 0.045f * emphasis * emphasis);

            panelRect.anchoredPosition = panelHome + Vector2.down *
                Mathf.Round(panelSlidePixels * Mathf.Pow(1f - panelGroup.alpha, 2f));
            leftMotion.Step(delta);
            rightMotion.Step(delta);
            if (continueIcon != null && continueIcon.enabled)
            {
                continueTime += delta;
                float phase = Mathf.Repeat(continueTime / continueBouncePeriod, 1f);
                float bounce = Mathf.Sin(phase * Mathf.PI);
                continueIcon.rectTransform.anchoredPosition = continueHome + Vector2.up *
                    Mathf.Round(continueBouncePixels * bounce * bounce);
                float pop = Progress(continueTime, continuePopDuration);
                continueIcon.rectTransform.localScale = continueScale * (1f + 0.22f * Mathf.Sin(pop * Mathf.PI));
                continueSpark.enabled = pop < 1f;
                continueSpark.rectTransform.anchoredPosition = continueHome +
                    new Vector2(12f + Mathf.Round(pop * 7f), 5f + Mathf.Round(pop * 7f));
                Color spark = Gold;
                spark.a = 1f - pop;
                continueSpark.color = spark;
            }
            else if (continueSpark != null)
            {
                continueTime = 0f;
                continueSpark.enabled = false;
                continueIcon.rectTransform.anchoredPosition = continueHome;
                continueIcon.rectTransform.localScale = continueScale;
            }

            if (bossIntro)
                UpdateBossReveal();
        }

        private void UpdateBossReveal()
        {
            Color dim = Ink;
            dim.a = 0.72f * panelGroup.alpha;
            introDim.color = dim;
            float sweep = Progress(motionTime, introSweepDuration);
            introSweep.enabled = sweep < 1f && !closing;
            introSweep.rectTransform.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(-135f, 135f, sweep)), 38f);
            Color light = Gold;
            light.a = Mathf.Sin(sweep * Mathf.PI) * 0.72f;
            introSweep.color = light;
            float impact = Progress(motionTime, introImpactDuration);
            float settle = 1f - impact;
            float pulse = 1f + 0.11f * Mathf.Sin(impact * Mathf.PI) * settle;
            speaker.rectTransform.localScale = speakerScale * pulse;
            introCrown.rectTransform.anchoredPosition = new Vector2(108f, 54f + Mathf.Round(15f * settle * settle));
            introCrown.rectTransform.localScale = Vector3.one * pulse;
            introRule.rectTransform.sizeDelta = new Vector2(Mathf.Round(268f * (1f - settle * settle * settle)), 1f);
            for (int i = 0; i < introSparks.Length; i++)
            {
                var spark = introSparks[i];
                float side = i < 2 ? -1f : 1f;
                spark.enabled = impact < 1f && !closing;
                spark.rectTransform.anchoredPosition = new Vector2(
                    side * Mathf.Round(112f + (i % 2) * 14f + impact * 26f),
                    Mathf.Round(42f + (i % 2) * 8f + 11f * impact));
                Color tint = i % 2 == 0 ? Gold : IntroSubtitle;
                tint.a = Mathf.Sin(impact * Mathf.PI);
                spark.color = tint;
            }
        }

        private void UpdateSpeakerAccent(bool leftSpeaking)
        {
            Side side = leftSpeaking ? Side.Left : Side.Right;
            if (lastSpeaker != side)
                speakerAccentTime = 0f;
            lastSpeaker = side;
            if (nameplateAccent != null)
                nameplateAccent.color = bossIntro ? Gold : leftSpeaking ? NadiaAccent : IntroSubtitle;
        }

        private void ResetMotion()
        {
            panelRect.anchoredPosition = panelHome;
            speaker.rectTransform.localScale = speakerScale;
            lastSpeaker = null;
            speakerAccentTime = float.PositiveInfinity;
            if (nameplateAccent != null)
                nameplateAccent.rectTransform.localScale = nameplateAccentScale;
            if (continueIcon != null)
            {
                continueIcon.rectTransform.anchoredPosition = continueHome;
                continueIcon.rectTransform.localScale = continueScale;
                continueSpark.enabled = false;
            }
            leftMotion.Reset();
            rightMotion.Reset();
            introDim.enabled = introCrown.enabled = introSweep.enabled = false;
            introRule.enabled = false;
            foreach (var spark in introSparks)
                spark.enabled = false;
        }

        private void OnDestroy()
        {
            if (introDim != null)
                Destroy(introDim.gameObject);
            DestroyMotif(crownSprite);
            DestroyMotif(sparkleSprite);
        }

        private static void DestroyMotif(Sprite sprite)
        {
            if (sprite == null)
                return;
            Destroy(sprite.texture);
            Destroy(sprite);
        }

        private static Image MakeImage(Transform parent, string name, Vector2 size)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.raycastTarget = false;
            return image;
        }

        private static Sprite MakeMotif(string[] rows)
        {
            var texture = new Texture2D(rows[0].Length, rows.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                texture.SetPixel(x, rows.Length - 1 - y, rows[y][x] == '1' ? Color.white : Color.clear);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f,
                100f, 0, SpriteMeshType.FullRect);
        }

        private static float Progress(float elapsed, float duration) =>
            duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;

        private sealed class PortraitMotion
        {
            private enum Reaction { Pop, Bounce, Shake, Wiggle }
            private readonly DialoguePresenter owner;
            private readonly RectTransform rect;
            private readonly Image accent;
            private readonly Vector2 accentHome;
            private readonly Vector2 home;
            private readonly Vector3 scale;
            private readonly float direction;
            private float entrance = float.PositiveInfinity;
            private float reactionTime = float.PositiveInfinity;
            private Reaction reaction;
            public Image Image { get; }

            public PortraitMotion(DialoguePresenter owner, Image portrait, float direction)
            {
                this.owner = owner;
                this.direction = direction;
                Image = portrait;
                rect = portrait.rectTransform;
                home = rect.anchoredPosition;
                scale = rect.localScale;
                accent = MakeImage(rect, "Expression Accent", new Vector2(12f, 12f));
                accent.rectTransform.anchorMin = accent.rectTransform.anchorMax = new Vector2(direction < 0f ? 0f : 1f, 0.8f);
                accentHome = new Vector2(-direction * 12f, 0f);
                accent.rectTransform.anchoredPosition = accentHome;
            }

            public void Enter()
            {
                entrance = 0f;
                Step(0f);
            }

            public void React(string expression)
            {
                reactionTime = 0f;
                reaction = expression switch
                {
                    "spr_MC_surprised" => Reaction.Bounce,
                    "spr_boss1_angry" => Reaction.Shake,
                    "spr_boss1_flustered" => Reaction.Wiggle,
                    _ => Reaction.Pop
                };
                accent.sprite = expression == "spr_boss1_open mouth" ? owner.crownSprite : owner.sparkleSprite;
                accent.preserveAspect = true;
                accent.color = reaction == Reaction.Shake ? IntroSubtitle : Gold;
                accent.enabled = reaction == Reaction.Shake || expression == "spr_MC_smile" ||
                    expression == "spr_boss1_open mouth";
                Step(0f);
            }

            public void Step(float delta)
            {
                if (!Image.enabled)
                    return;
                entrance += delta;
                reactionTime += delta;
                float enter = 1f - Progress(entrance, owner.portraitEntranceDuration);
                float t = Progress(reactionTime, owner.reactionDuration);
                float remaining = 1f - t;
                float x = direction * owner.portraitSlidePixels * enter * enter * enter;
                float y = 0f;
                if (reaction == Reaction.Bounce)
                    y = Mathf.Sin(t * Mathf.PI) * 5f;
                else if (reaction == Reaction.Shake || reaction == Reaction.Wiggle)
                    x += Mathf.Sin(t * Mathf.PI * (reaction == Reaction.Shake ? 5f : 3f)) *
                        remaining * (reaction == Reaction.Shake ? 4f : 2f);
                rect.anchoredPosition = home + new Vector2(Mathf.Round(x), Mathf.Round(y));
                float pop = Mathf.Lerp(1f, owner.expressionPopScale, remaining * remaining);
                float settle = Mathf.Sin(t * Mathf.PI * 2f) * remaining * 0.018f;
                rect.localScale = Vector3.Scale(scale, new Vector3(pop - settle, pop + settle, 1f));
                if (accent.enabled)
                {
                    accent.rectTransform.anchoredPosition = accentHome +
                        new Vector2(direction * Mathf.Round(t * 8f), Mathf.Round(t * 10f));
                    Color tint = accent.color;
                    tint.a = remaining;
                    accent.color = tint;
                }
                if (t >= 1f)
                    accent.enabled = false;
            }

            public void Reset()
            {
                entrance = reactionTime = float.PositiveInfinity;
                rect.anchoredPosition = home;
                rect.localScale = scale;
                accent.rectTransform.anchoredPosition = accentHome;
                accent.enabled = false;
            }
        }
    }
}
