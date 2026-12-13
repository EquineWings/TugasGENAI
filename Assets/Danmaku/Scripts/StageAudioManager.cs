using UnityEngine;
using UnityEngine.SceneManagement;
using Cue = CrownOfFeathers.Danmaku.StageAudioSettings.Cue;
using Music = CrownOfFeathers.Danmaku.StageAudioSettings.Music;

namespace CrownOfFeathers.Danmaku
{
    public sealed class StageAudioManager : MonoBehaviour
    {
        private const int VoiceCount = 8;
        private const int RoutineVoiceLimit = 4;
        private static StageAudioManager current;
        private static readonly string[] VolumeKeys = { "Crown.Audio.Master", "Crown.Audio.Music", "Crown.Audio.Sfx" };

        private struct Voice
        {
            public AudioSource Source;
            public Cue Cue;
            public int Priority;
            public double Until;
            public float Gain;
        }

        private StageAudioSettings settings;
        private AudioListener listener;
        private readonly Voice[] voices = new Voice[VoiceCount];
        private readonly double[] nextCue = new double[(int)Cue.ChronoEnd + 1];
        private readonly AudioSource[] decks = new AudioSource[2];
        private readonly float[] mix = new float[2];
        private readonly float[] fadeFrom = new float[2];
        private int incoming = -1;
        private float fadeElapsed;
        private string previousScene;
        private Vector3 volumes;
#if UNITY_WEBGL && !UNITY_EDITOR
        private bool browserAudioEnabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureBrowserKeyboard() =>
            WebGLInput.captureAllKeyboardInput = false;

        [UnityEngine.Scripting.Preserve]
        public void EnableBrowserAudio()
        {
            if (browserAudioEnabled)
                return;

            browserAudioEnabled = true;
            fadeElapsed = 0f;
            if (incoming >= 0 && decks[incoming].clip != null)
                decks[incoming].Play();
        }
#endif
        private float MusicGain => volumes.x * volumes.y;
        private float SoundGain => volumes.x * volumes.z;

        internal static Vector3 Volumes => current != null ? current.volumes :
            ReadVolumes(Resources.Load<StageAudioSettings>("StageAudioSettings"));

        private static Vector3 ReadVolumes(StageAudioSettings profile)
        {
            var values = profile != null ? profile.DefaultVolumes : new Vector3(.82f, .55f, .72f);
            for (int i = 0; i < VolumeKeys.Length; i++)
            {
                float saved = PlayerPrefs.GetFloat(VolumeKeys[i], values[i]);
                if (!float.IsNaN(saved))
                    values[i] = Mathf.Clamp01(saved);
            }
            return values;
        }

        internal static void SetVolume(int channel, float value)
        {
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKeys[channel], value);
            if (current == null) return;
            current.volumes[channel] = value;
            current.ApplyDeckVolumes();
            foreach (var voice in current.voices)
                voice.Source.volume = voice.Gain * current.SoundGain;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession()
        {
            current = null;
            SceneManager.sceneLoaded -= InstallForScene;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void WatchForFirstScene() => SceneManager.sceneLoaded += InstallForScene;

        private static void InstallForScene(Scene scene, LoadSceneMode mode)
        {
            if (!IsSupported(scene.name))
                return;
            SceneManager.sceneLoaded -= InstallForScene;
            var profile = Resources.Load<StageAudioSettings>("StageAudioSettings");
            if (profile == null)
                return;
            var root = new GameObject("Stage Audio");
            DontDestroyOnLoad(root);
            current = root.AddComponent<StageAudioManager>();
            current.Initialize(profile, scene);
        }

        private static bool IsSupported(string scene) => scene == MainMenuController.MenuScene ||
            scene == MainMenuController.StageScene || scene == StageTwoFlow.SceneName;

        private void Initialize(StageAudioSettings profile, Scene scene)
        {
            settings = profile;
            volumes = ReadVolumes(profile);
            listener = gameObject.AddComponent<AudioListener>();
            for (int i = 0; i < voices.Length; i++)
                voices[i].Source = CreateSource(false);
            for (int i = 0; i < decks.Length; i++)
                decks[i] = CreateSource(true);
            SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(scene, LoadSceneMode.Single);
        }

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = loop;
            source.priority = loop ? 32 : 128;
            return source;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (current == this)
                current = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            listener.enabled = false;
            bool sceneHasListener = false;
            foreach (var candidate in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                sceneHasListener |= candidate.isActiveAndEnabled;
            listener.enabled = !sceneHasListener && IsSupported(scene.name);
            if (mode != LoadSceneMode.Single)
                return;

            for (int i = 0; i < voices.Length; i++)
            {
                voices[i].Source.Stop();
                voices[i].Source.clip = null;
                voices[i].Until = 0d;
            }
            System.Array.Clear(nextCue, 0, nextCue.Length);
            bool stage = scene.name == MainMenuController.StageScene;
            bool second = scene.name == StageTwoFlow.SceneName;
            bool retry = (stage || second) && previousScene == scene.name;
            AudioClip clip = scene.name == MainMenuController.MenuScene ? settings.GetMusic(Music.MainMenu) :
                stage ? settings.GetMusic(Music.StageOne) : second ? settings.GetMusic(Music.StageTwo) : null;
            Crossfade(clip, restart: retry);
            previousScene = scene.name;
        }

        internal static void Play(Cue cue, AudioClip clipOverride = null)
        {
            if (current != null)
                current.PlayCue(cue, clipOverride);
        }

        internal static void SelectMusic(Music track)
        {
            if (current != null)
                current.Crossfade(current.settings.GetMusic(track));
        }

        internal static void PlayStageClear(bool stageTwo)
        {
            if (current == null)
                return;
            AudioClip clip = current.settings.GetMusic(stageTwo ? Music.StageTwoClear : Music.StageClear);
            if (clip != null)
                current.Crossfade(clip, loop: false);
            else
                current.PlayCue(Cue.StageClear, null);
        }

        internal static void FadeMusicOut()
        {
            if (current != null)
                current.Crossfade(null);
        }

        private void PlayCue(Cue cue, AudioClip clipOverride)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!browserAudioEnabled)
                return;
#endif
            if (!settings.TryGetSound(cue, out AudioClip clip, out float gain, out float interval,
                    out int priority, out int voiceLimit))
                return;
            if (clipOverride != null)
                clip = clipOverride;
            int cueIndex = (int)cue;
            double now = Time.unscaledTimeAsDouble;
            if (clip == null || gain <= 0f || SoundGain <= 0f || now < nextCue[cueIndex])
                return;

            int free = -1;
            int replace = -1;
            int matching = 0;
            int routine = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                ref Voice voice = ref voices[i];
                if (voice.Until <= now)
                {
                    free = i;
                    continue;
                }
                if (voice.Cue == cue)
                    matching++;
                if (voice.Priority < 3)
                    routine++;
                if (voice.Priority < priority && (replace < 0 || voice.Priority < voices[replace].Priority ||
                    (voice.Priority == voices[replace].Priority && voice.Until < voices[replace].Until)))
                    replace = i;
            }
            int slot = free >= 0 && (priority >= 3 || routine < RoutineVoiceLimit) ? free : replace;
            if (matching >= Mathf.Max(1, voiceLimit) || slot < 0)
                return;

            ref Voice chosen = ref voices[slot];
            chosen.Source.Stop();
            chosen.Source.clip = clip;
            chosen.Gain = gain;
            chosen.Source.volume = gain * SoundGain;
            chosen.Source.priority = 128 - priority * 16;
            chosen.Source.pitch = cue == Cue.TemporalWarning ? .82f : cue == Cue.ChronoEnd ? .78f : 1f;
            chosen.Source.Play();
            chosen.Cue = cue;
            chosen.Priority = priority;
            chosen.Until = now + clip.length / chosen.Source.pitch;
            nextCue[cueIndex] = now + interval;
        }

        private void Crossfade(AudioClip clip, bool loop = true, bool restart = false)
        {
            if ((clip == null && incoming < 0) || (!restart && incoming >= 0 && decks[incoming].clip == clip))
                return;
            incoming = -1;
            if (clip != null)
            {
                int quiet = mix[0] <= mix[1] ? 0 : 1;
                int existing = decks[0].clip == clip ? 0 : decks[1].clip == clip ? 1 : -1;
                incoming = existing < 0 ? quiet : existing;
                AudioSource deck = decks[incoming];
                deck.loop = loop;
                if (deck.clip != clip || restart)
                {
                    deck.Stop();
                    deck.clip = clip;
                    mix[incoming] = 0f;
                    deck.volume = 0f;
#if UNITY_WEBGL && !UNITY_EDITOR
                    if (browserAudioEnabled)
#endif
                        deck.Play();
                }
            }
            mix.CopyTo(fadeFrom, 0);
            fadeElapsed = 0f;
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!browserAudioEnabled)
                return;
#endif
            fadeElapsed += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, fadeElapsed / settings.FadeDuration);
            for (int i = 0; i < decks.Length; i++)
            {
                mix[i] = Mathf.Lerp(fadeFrom[i], i == incoming ? 1f : 0f, t);
                if (i != incoming && t >= 1f && decks[i].clip != null)
                {
                    decks[i].Stop();
                    decks[i].clip = null;
                }
            }
            ApplyDeckVolumes();
        }

        private void ApplyDeckVolumes()
        {
            float gain = MusicGain / Mathf.Max(1f, mix[0] + mix[1]);
            for (int i = 0; i < decks.Length; i++)
                decks[i].volume = mix[i] * gain;
        }

    }
}
