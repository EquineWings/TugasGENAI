using System;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [CreateAssetMenu(menuName = "Danmaku/Stage Audio Settings")]
    public sealed class StageAudioSettings : ScriptableObject
    {
        public enum Cue
        {
            PlayerShot, ShotImpact, BossImpact, EnemyDamage, EnemyDefeat, Graze, FocusOn,
            ChronoVeil, FeatherNova, GuardiansGrace, GraceBlock, PlayerDamaged,
            SpellActivation, BossPhaseTransition, BossDefeat, DialogueBlip, DialogueConfirm,
            MenuNavigation, StageClear, OptionalDialogue, TemporalWarning, ChronoEnd
        }

        public enum Music { MainMenu, StageOne, HimeSama, StageClear, StageTwo, LadyMina, StageTwoClear }

        [Serializable]
        private struct Sound
        {
            public Cue cue;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Min(0f)] public float minimumInterval;
            [Range(0, 5)] public int priority;
            [Range(1, 4)] public int maximumVoices;

            public Sound(Cue cue, float volume, float interval, int priority, int voices = 1)
            {
                this.cue = cue;
                clip = null;
                this.volume = volume;
                minimumInterval = interval;
                this.priority = priority;
                maximumVoices = voices;
            }
        }

        [SerializeField, Range(0f, 1f)] private float masterVolume = .82f;
        [SerializeField, Range(0f, 1f)] private float bgmVolume = .55f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = .72f;
        [SerializeField, Min(.05f)] private float crossfadeDuration = .85f;

        [Header("Optional music")]
        [SerializeField] private AudioClip mainMenu;
        [SerializeField] private AudioClip stageOne;
        [SerializeField] private AudioClip himeSama;
        [SerializeField] private AudioClip stageClear;
        [SerializeField] private AudioClip stageTwo;
        [SerializeField] private AudioClip ladyMina;
        [SerializeField] private AudioClip stageTwoClear;

        [Header("Sound cues")]
        [SerializeField] private Sound[] sounds =
        {
            new(Cue.PlayerShot, .22f, .105f, 0),
            new(Cue.ShotImpact, .16f, .085f, 0),
            new(Cue.BossImpact, .16f, .16f, 0),
            new(Cue.EnemyDamage, .17f, .14f, 1),
            new(Cue.EnemyDefeat, .29f, .08f, 2, 2),
            new(Cue.Graze, .25f, .12f, 1),
            new(Cue.FocusOn, .20f, .18f, 1),
            new(Cue.ChronoVeil, .49f, .15f, 4),
            new(Cue.FeatherNova, .58f, .15f, 4),
            new(Cue.GuardiansGrace, .46f, .15f, 4),
            new(Cue.GraceBlock, .25f, .14f, 2),
            new(Cue.PlayerDamaged, .56f, .18f, 4),
            new(Cue.SpellActivation, .57f, .35f, 5),
            new(Cue.BossPhaseTransition, .46f, .30f, 4),
            new(Cue.BossDefeat, .60f, .4f, 5),
            new(Cue.DialogueBlip, .15f, .10f, 1),
            new(Cue.DialogueConfirm, .24f, .07f, 2),
            new(Cue.MenuNavigation, .25f, .07f, 2),
            new(Cue.StageClear, .60f, .4f, 5),
            new(Cue.OptionalDialogue, .21f, .10f, 2)
        };

        internal Vector3 DefaultVolumes => new Vector3(masterVolume, bgmVolume, sfxVolume);
        internal float FadeDuration => Mathf.Max(.05f, crossfadeDuration);

        internal AudioClip GetMusic(Music track) => track switch
        {
            Music.MainMenu => mainMenu,
            Music.StageOne => stageOne,
            Music.HimeSama => himeSama,
            Music.StageClear => stageClear,
            Music.StageTwo => stageTwo,
            Music.LadyMina => ladyMina,
            Music.StageTwoClear => stageTwoClear,
            _ => null
        };

        internal bool TryGetSound(Cue cue, out AudioClip clip, out float volume, out float interval,
            out int priority, out int voiceLimit)
        {
            Cue source = cue switch
            {
                Cue.TemporalWarning => Cue.DialogueConfirm,
                Cue.ChronoEnd => Cue.FocusOn,
                _ => cue
            };
            foreach (Sound sound in sounds)
            {
                if (sound.cue != source)
                    continue;
                clip = sound.clip;
                volume = sound.volume;
                interval = sound.minimumInterval;
                priority = sound.priority;
                voiceLimit = sound.maximumVoices;
                switch (cue)
                {
                    case Cue.PlayerDamaged: priority = 6; break;
                    case Cue.PlayerShot: volume *= .80f; interval = Mathf.Max(interval, .13f); break;
                    case Cue.Graze: volume *= .82f; interval = Mathf.Max(interval, .16f); break;
                    case Cue.TemporalWarning: volume = .34f; interval = .24f; priority = 3; voiceLimit = 1; break;
                    case Cue.ChronoEnd: volume = .25f; interval = .20f; priority = 3; voiceLimit = 1; break;
                }
                return true;
            }
            clip = null;
            volume = interval = 0f;
            priority = voiceLimit = 0;
            return false;
        }
    }
}
