using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class PlayerSoundController : MonoBehaviour
    {
        [SerializeField] List<AudioClip> dashSounds = new();
        [SerializeField] AudioClip mouthClose;
        [SerializeField] List<AudioClip> hurtSounds = new();
        [SerializeField, Range(0f, 1f)] float dashVolume = 1f;
        [SerializeField, Range(0f, 1f)] float eatVolume = 1f;
        [SerializeField, Range(0f, 1f)] float hurtVolume = 1f;

        AudioSource source;
        int nextChew;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            source.spatialBlend = 0f;
        }

        public void PlayDashSound() => source.PlayRandom(dashSounds, dashVolume);
        public void PlayHurtSound() => source.PlayRandom(hurtSounds, hurtVolume);
        public void PlayMouthClose() => source.PlayOneShot(mouthClose, eatVolume);
        public void PlayGulpSound(EatingSounds size) => Sounds.Play(size.Gulp, eatVolume);
        public void PlayChewSound(EatingSounds size) => Sounds.Play(size.Chew(nextChew++), eatVolume);
        public void PlaySwallowSound(EatingSounds size) => Sounds.Play(size.Swallow, eatVolume);
        public void PlaySpitSound(EatingSounds size) => Sounds.Play(size.Spit, eatVolume);
    }
}
