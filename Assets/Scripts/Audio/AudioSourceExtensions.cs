using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    static class AudioSourceExtensions
    {
        public static void PlayRandom(this AudioSource source, List<AudioClip> clips, float volume)
        {
            if (clips.Count == 0) return;
            AudioClip clip = clips[Random.Range(0, clips.Count)];
            if (clip != null) source.PlayOneShot(clip, volume * Settings.Sound);
        }
    }
}
