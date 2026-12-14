using System.Collections.Generic;
using UnityEngine;

namespace SecondHelping
{
    // Background music and sound effects. Clips are loaded by name from Resources/Audio,
    // so a dialogue node can name its sound in JSON, e.g. "sfx": "SFX_Clock".
    public class GameAudio
    {
        const string Folder = "Audio/";

        readonly AudioSource music;
        readonly AudioSource effects;
        readonly Dictionary<string, AudioClip> cache = new();

        public GameAudio(GameObject host, float musicVolume, float effectsVolume)
        {
            music = host.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = musicVolume;

            effects = host.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            effects.volume = effectsVolume;
        }

        public void PlayMusic(string clipName)
        {
            var clip = Load(clipName);
            if (clip == null || (music.clip == clip && music.isPlaying)) return;
            music.clip = clip;
            music.Play();
        }

        public void PlayEffect(string clipName, float volumeScale = 1f)
        {
            var clip = Load(clipName);
            if (clip != null) effects.PlayOneShot(clip, volumeScale);
        }

        // Cuts effects that are still ringing, such as the midnight clock when the night restarts.
        public void StopEffects() => effects.Stop();

        AudioClip Load(string clipName)
        {
            if (string.IsNullOrEmpty(clipName)) return null;
            if (cache.TryGetValue(clipName, out var clip)) return clip;

            clip = Resources.Load<AudioClip>(Folder + clipName);
            if (clip == null) Debug.LogWarning($"Audio clip not found: Resources/{Folder}{clipName}");
            cache[clipName] = clip;
            return clip;
        }
    }
}
