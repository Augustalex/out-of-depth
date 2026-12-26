using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class BlowFishSoundController : MonoBehaviour
    {
        [SerializeField] List<AudioClip> idleSounds = new();
        [SerializeField] List<AudioClip> puffSounds = new();
        [SerializeField] List<AudioClip> calmSounds = new();
        [SerializeField, Range(0f, 1f)] float idleVolume = 1f;
        [SerializeField, Range(0f, 1f)] float puffVolume = 1f;
        [SerializeField, Range(0f, 1f)] float calmVolume = 1f;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.spatialBlend = 0f;
        }

        public void PlayIdleSound() => source.PlayRandom(idleSounds, idleVolume);
        public void PlayPuffSound() => source.PlayRandom(puffSounds, puffVolume);
        public void PlayCalmSound() => source.PlayRandom(calmSounds, calmVolume);
    }
}
