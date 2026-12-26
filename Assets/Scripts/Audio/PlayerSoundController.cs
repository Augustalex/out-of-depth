using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PlayerSoundController : MonoBehaviour
    {
        [SerializeField] List<AudioClip> dashSounds = new();
        [SerializeField] List<AudioClip> eatSounds = new();
        [SerializeField] List<AudioClip> hurtSounds = new();
        [SerializeField, Range(0f, 1f)] float dashVolume = 1f;
        [SerializeField, Range(0f, 1f)] float eatVolume = 1f;
        [SerializeField, Range(0f, 1f)] float hurtVolume = 1f;

        AudioSource source;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.spatialBlend = 0f;
        }

        public void PlayDashSound() => source.PlayRandom(dashSounds, dashVolume);
        public void PlayEatSound() => source.PlayRandom(eatSounds, eatVolume);
        public void PlayHurtSound() => source.PlayRandom(hurtSounds, hurtVolume);
    }
}
