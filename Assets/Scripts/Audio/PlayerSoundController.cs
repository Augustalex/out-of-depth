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

        [Header("Eating")]
        [SerializeField] List<AudioClip> crunchSounds = new();
        [SerializeField] List<AudioClip> spitSounds = new();

        AudioSource source;
        AudioSource throat;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.spatialBlend = 0f;
            // Has a pitch of its own, which would bend the other sounds too.
            throat = gameObject.AddComponent<AudioSource>();
            throat.playOnAwake = false;
            throat.outputAudioMixerGroup = source.outputAudioMixerGroup;
        }

        public void PlayDashSound() => source.PlayRandom(dashSounds, dashVolume);
        public void PlayEatSound() => source.PlayRandom(eatSounds, eatVolume);
        public void PlayChewSound() => PlayInThroat(crunchSounds, Random.Range(0.95f, 1.2f), 0.6f);
        public void PlaySwallowSound() => PlayInThroat(eatSounds, 0.6f, 0.7f);
        public void PlaySpitSound() => PlayInThroat(spitSounds, 1.5f, 0.8f);
        public void PlayBigBiteSound() => PlayInThroat(crunchSounds, Random.Range(0.45f, 0.55f), 1f);
        public void PlayBigSwallowSound() => PlayInThroat(eatSounds, 0.38f, 1f);
        public void PlayHurtSound() => source.PlayRandom(hurtSounds, hurtVolume);

        void PlayInThroat(List<AudioClip> clips, float pitch, float volume)
        {
            throat.pitch = pitch;
            throat.PlayRandom(clips, volume * eatVolume);
        }
    }
}
