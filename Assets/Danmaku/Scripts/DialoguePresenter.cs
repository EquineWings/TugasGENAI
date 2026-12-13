using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Sound = CrownOfFeathers.Danmaku.StageAudioSettings.Cue;

namespace CrownOfFeathers.Danmaku
{
    public sealed partial class DialoguePresenter : MonoBehaviour
    {
        public enum Side { Left, Right }

        [Serializable]
        public struct Line
        {
            public string speaker;
            public Side side;
            [TextArea(2, 4)] public string text;
            public Sprite portrait;

            public Line(string speaker, Side side, string text, Sprite portrait = null)
            {
                this.speaker = speaker;
                this.side = side;
                this.text = text;
                this.portrait = portrait;
            }
        }

        [SerializeField] private GameManager game;
        [SerializeField] private BulletPool hostile;
        [SerializeField] private GameObject panel;
        [SerializeField] private MaskableGraphic speaker;
        [SerializeField] private MaskableGraphic body;
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;
        [SerializeField] private TMP_FontAsset bossIntroFont;
        [SerializeField, Min(0f), Tooltip("Zero displays each line immediately.")]
        private float charactersPerSecond = 40f;
        [SerializeField, Min(1f)] private float holdRevealMultiplier = 3f;
        [SerializeField, Min(0f)] private float fadeInDuration = 0.20f;
        [SerializeField, Min(0f)] private float fadeOutDuration = 0.14f;
        [SerializeField, Min(0f)] private float portraitFadeDuration = 0.12f;
        [SerializeField, Min(0f)] private float bossIntroDuration = 1.05f;
        [Header("Optional cutscene audio")]
        [SerializeField] private AudioClip blip;
        [SerializeField] private AudioClip confirm;
        [SerializeField] private AudioClip transition;
        [SerializeField] private AudioClip expressionChange;
        [SerializeField, Min(0.04f)] private float blipInterval = 0.08f;

        private static readonly Color InactivePortrait = new Color32(155, 171, 178, 255);
        private static readonly Color IntroSubtitle = new Color32(246, 129, 129, 255);

        private Line[] lines;
        private int index;
        private int openedFrame;
        private float visibleCharacters;
        private Action onCompleted;
        private Sprite defaultLeft;
        private Sprite defaultRight;
        private CanvasGroup panelGroup;
        private TMP_Text bodyText;
        private TMP_FontAsset nameplateFont;
        private Graphic continueIcon;
        private Graphic advancePrompt;
        private Color normalBodyColor;
        private string currentText;
        private int characterCount;
        private int shownCharacters;
        private bool closing;
        private bool bossIntro;
        private bool confirmHeld;
        private float introRemaining;
        private float nextBlip;

        private void Awake()
        {
            panelGroup = panel.GetComponent<CanvasGroup>();
            if (panelGroup == null)
                panelGroup = panel.AddComponent<CanvasGroup>();
            bodyText = body as TMP_Text;
            if (speaker is TMP_Text nameplate)
                nameplateFont = nameplate.font;
            normalBodyColor = body.color;
            if (bodyText != null && bossIntroFont == null)
            {
                bodyText.margin = new Vector4(3f, 2f, 3f, 0f);
                bodyText.lineSpacing = 2f;
            }
            continueIcon = panel.transform.Find("Figma Continue Icon")?.GetComponent<Graphic>();
            advancePrompt = panel.transform.Find("Advance")?.GetComponent<Graphic>();
            InitializeMotion();
        }

        public bool IsActive => lines != null;
        internal bool IsShowingBossIntro => IsActive && bossIntro;

        public void Play(Line[] dialogue, Action completed, bool solo = false)
            => Begin(dialogue, completed, solo, introduction: false);

        internal void PlayBossIntro(string name, Action completed, string subtitle = "The Princess Who Hasn't Been Crowned")
            => Begin(new[] { new Line(name.ToUpperInvariant(), Side.Right, subtitle) },
                completed, solo: false, introduction: true);

        private void Begin(Line[] dialogue, Action completed, bool solo, bool introduction)
        {
            if (IsActive)
                return;
            if (dialogue == null || dialogue.Length == 0)
            {
                completed?.Invoke();
                return;
            }

            game.SetPresentation(true);
            hostile.Clear();
            defaultLeft = leftPortrait.sprite;
            defaultRight = rightPortrait.sprite;
            leftPortrait.transform.parent.gameObject.SetActive(!introduction);
            rightPortrait.transform.parent.gameObject.SetActive(!solo);
            leftPortrait.enabled = false;
            rightPortrait.enabled = false;
            lines = dialogue;
            index = 0;
            openedFrame = Time.frameCount;
            onCompleted = completed;
            closing = false;
            bossIntro = introduction;
            confirmHeld = IsConfirmHeld(Keyboard.current, Gamepad.current);
            introRemaining = bossIntroDuration;
            panelGroup.alpha = fadeInDuration > 0f ? 0f : 1f;
            body.color = introduction ? IntroSubtitle : normalBodyColor;
            if (introduction && bossIntroFont != null && speaker is TMP_Text introName)
                StageOneTypography.Apply(introName, bossIntroFont, StageOneTypography.Role.BossIntro);
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            BeginMotion();
            ShowLine();
            PlayOptionalSound(transition);
        }

        private void Update()
        {
            if (!IsActive)
                return;

            float delta = Time.unscaledDeltaTime;
            if (closing)
            {
                panelGroup.alpha = Fade(panelGroup.alpha, 0f, delta, fadeOutDuration);
                if (panelGroup.alpha == 0f)
                    Finish();
                else
                    UpdateMotion(delta);
                return;
            }
            panelGroup.alpha = Fade(panelGroup.alpha, 1f, delta, fadeInDuration);
            UpdateMotion(delta);

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool held = IsConfirmHeld(keyboard, pad);
            bool tapped = (keyboard != null &&
                (keyboard.zKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                 keyboard.numpadEnterKey.wasPressedThisFrame)) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            bool advance = Time.frameCount != openedFrame && !confirmHeld && (held || tapped);
            confirmHeld = held;

            if (bossIntro)
            {
                introRemaining -= delta;
                if (advance || introRemaining <= fadeOutDuration)
                {
                    if (advance)
                        StageAudioManager.Play(Sound.DialogueConfirm, confirm);
                    Close();
                }
                return;
            }

            if (advance)
            {
                AdvanceLine();
                return;
            }

            if (shownCharacters >= characterCount)
                return;
            visibleCharacters += delta * charactersPerSecond * (held ? holdRevealMultiplier : 1f);
            int count = Mathf.Min(characterCount, (int)visibleCharacters);
            if (count == shownCharacters)
                return;
            int previousCount = shownCharacters;
            ShowCharacters(count);
            if (Time.unscaledTime >= nextBlip && RevealedSpeech(previousCount, count))
            {
                StageAudioManager.Play(Sound.DialogueBlip, blip);
                nextBlip = Time.unscaledTime + blipInterval;
            }
        }

        private void AdvanceLine()
        {
            StageAudioManager.Play(Sound.DialogueConfirm, confirm);
            if (shownCharacters < characterCount)
            {
                visibleCharacters = characterCount;
                ShowCharacters(characterCount);
            }
            else if (++index < lines.Length)
            {
                ShowLine();
            }
            else
            {
                Close();
            }
        }

        private void ShowLine()
        {
            Line line = lines[index];
            bool leftSpeaking = line.side == Side.Left;
            ShowPortrait(leftMotion, leftSpeaking, line.portrait != null ? line.portrait : defaultLeft);
            ShowPortrait(rightMotion, !leftSpeaking, line.portrait != null ? line.portrait : defaultRight);
            UpdateSpeakerAccent(leftSpeaking);
            speaker.SetCopy(line.speaker);
            currentText = line.text ?? string.Empty;
            characterCount = currentText.Length;
            if (bodyText != null)
            {
                bodyText.text = currentText;
                bodyText.maxVisibleCharacters = int.MaxValue;
                bodyText.ForceMeshUpdate();
                characterCount = bodyText.textInfo.characterCount;
            }
            nextBlip = 0f;
            visibleCharacters = bossIntro || charactersPerSecond <= 0f ? characterCount : 0;
            ShowCharacters((int)visibleCharacters);
        }

        private void ShowCharacters(int count)
        {
            shownCharacters = count;
            if (bodyText != null)
                bodyText.maxVisibleCharacters = count;
            else
                body.SetCopy(count == characterCount ? currentText : currentText.Substring(0, count));
            bool complete = count >= characterCount;
            if (continueIcon != null)
                continueIcon.enabled = complete;
            if (!complete && continueSpark != null)
                continueSpark.enabled = false;
            if (advancePrompt != null)
                advancePrompt.enabled = complete;
        }

        private void ShowPortrait(PortraitMotion motion, bool speaking, Sprite expression)
        {
            Image image = motion.Image;
            bool appeared = !image.enabled;
            if (speaking)
            {
                bool changed = image.sprite != expression;
                image.sprite = expression;
                image.enabled = expression != null;
                if (image.enabled && appeared)
                {
                    motion.Enter();
                    image.canvasRenderer.SetColor(portraitEntranceDuration > 0f ? new Color(1f, 1f, 1f, 0f) : Color.white);
                }
                if (image.enabled && changed && !bossIntro)
                {
                    motion.React(expression.texture.name);
                    PlayOptionalSound(expressionChange);
                }
            }
            if (image.enabled)
                image.CrossFadeColor(speaking ? Color.white : InactivePortrait,
                    appeared ? portraitEntranceDuration : portraitFadeDuration, true, true);
        }

        private static float Fade(float current, float target, float delta, float duration) =>
            duration > 0f ? Mathf.MoveTowards(current, target, delta / duration) : target;

        private static bool IsConfirmHeld(Keyboard keyboard, Gamepad pad) =>
            (keyboard != null && (keyboard.zKey.isPressed || keyboard.enterKey.isPressed ||
                keyboard.numpadEnterKey.isPressed)) || (pad != null && pad.buttonSouth.isPressed);

        private bool RevealedSpeech(int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                char character = bodyText != null ? bodyText.textInfo.characterInfo[i].character : currentText[i];
                if (char.IsLetterOrDigit(character))
                    return true;
            }
            return false;
        }

        private static void PlayOptionalSound(AudioClip clip)
        {
            if (clip != null)
                StageAudioManager.Play(Sound.OptionalDialogue, clip);
        }

        private void Close()
        {
            closing = true;
            PlayOptionalSound(transition);
            if (fadeOutDuration <= 0f)
                Finish();
        }

        private void Finish()
        {
            Action completed = onCompleted;
            ReleasePresentation();
            completed?.Invoke();
        }

        private void OnDisable()
        {
            if (IsActive)
                ReleasePresentation();
        }

        private void ReleasePresentation()
        {
            lines = null;
            onCompleted = null;
            if (bossIntro && bossIntroFont != null && nameplateFont != null && speaker is TMP_Text introName)
                StageOneTypography.Apply(introName, nameplateFont, StageOneTypography.Role.Nameplate);
            if (panel != null)
            {
                ResetMotion();
                panel.SetActive(false);
                leftPortrait.sprite = defaultLeft;
                rightPortrait.sprite = defaultRight;
                leftPortrait.transform.parent.gameObject.SetActive(true);
                rightPortrait.transform.parent.gameObject.SetActive(true);
            }
            if (game != null)
                game.SetPresentation(false);
        }
    }
}
