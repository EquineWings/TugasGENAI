using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Cue = CrownOfFeathers.Danmaku.StageAudioSettings.Cue;

namespace CrownOfFeathers.Danmaku.Editor
{
    internal static class StageAudioSetup
    {
        private const string ResourceFolder = "Assets/Danmaku/Audio/Resources";
        private const string ProfilePath = ResourceFolder + "/StageAudioSettings.asset";
        private const string SoundFolder = "Assets/Danmaku/Audio/GeneratedSFX/";
        private const string MusicFolder = "Assets/Danmaku/Audio/Music/GeneratedOST/";

        [MenuItem("Danmaku/Assign Generated Soundtrack")]
        public static void AssignGeneratedSoundtrack()
        {
            var profile = AssetDatabase.LoadAssetAtPath<StageAudioSettings>(ProfilePath);
            if (profile == null)
                throw new System.InvalidOperationException($"Missing audio profile at {ProfilePath}.");

            var songs = new (string File, string Slot)[]
            {
                ("bgm_main_menu", "mainMenu"), ("bgm_stage1", "stageOne"),
                ("bgm_himesama_boss", "himeSama"), ("bgm_stage2", "stageTwo"),
                ("bgm_mina_boss", "ladyMina"), ("jingle_stage_clear", "stageClear"),
            };
            var data = new SerializedObject(profile);
            var clips = new AudioClip[songs.Length];
            for (int i = 0; i < songs.Length; i++)
            {
                var song = songs[i];
                string path = MusicFolder + song.File + ".wav";
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
                    throw new System.InvalidOperationException($"Missing soundtrack importer at {path}.");

                bool stream = song.Slot != "stageClear";
                importer.forceToMono = false;
                importer.loadInBackground = stream;
                var format = importer.defaultSampleSettings;
                format.loadType = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                format.compressionFormat = AudioCompressionFormat.PCM;
                format.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                format.preloadAudioData = !stream;
                importer.defaultSampleSettings = format;
                importer.SaveAndReimport();
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clips[i] == null)
                    throw new System.InvalidOperationException($"Could not load soundtrack clip at {path}.");
            }
            for (int i = 0; i < songs.Length; i++)
                data.FindProperty(songs[i].Slot).objectReferenceValue = clips[i];
            data.FindProperty("stageTwoClear").objectReferenceValue = clips[clips.Length - 1];
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Danmaku/Assign Generated Stage Sounds")]
        public static void AssignGeneratedSounds()
        {
            var profile = AssetDatabase.LoadAssetAtPath<StageAudioSettings>(ProfilePath);
            if (profile == null)
            {
                if (!AssetDatabase.IsValidFolder(ResourceFolder))
                    AssetDatabase.CreateFolder("Assets/Danmaku/Audio", "Resources");
                profile = ScriptableObject.CreateInstance<StageAudioSettings>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var data = new SerializedObject(profile);
            var sounds = data.FindProperty("sounds");
            for (int i = 0; i < sounds.arraySize; i++)
            {
                var sound = sounds.GetArrayElementAtIndex(i);
                var cue = (Cue)sound.FindPropertyRelative("cue").intValue;
                var clip = sound.FindPropertyRelative("clip");
                if (cue == Cue.OptionalDialogue || clip.objectReferenceValue != null)
                    continue;
                if (cue == Cue.BossImpact)
                    cue = Cue.ShotImpact;
                string filename = Regex.Replace(cue.ToString(), "(?<!^)[A-Z]", "_$0").ToLowerInvariant();
                string path = SoundFolder + filename + ".wav";
                clip.objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip.objectReferenceValue == null)
                    Debug.LogWarning($"Missing generated Stage 1 sound at {path}.");
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
