using UnityEngine;

namespace LightSnack
{
    /// <summary>Loops the underwater ambience.</summary>
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        [SerializeField] AudioClip backgroundAmbienceClip;
        [SerializeField, Range(0f, 1f)] float maxAmbienceVolume = 0.5f;

        AudioSource source;
        float loudness = 1f;

        float Volume => maxAmbienceVolume * loudness * Settings.Sound;

        /// <summary>From 0, which is silent, to 1.</summary>
        public float Loudness
        {
            set
            {
                loudness = value;
                SetVolume();
            }
        }

        void Start()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = backgroundAmbienceClip;
            source.loop = true;
            SetVolume();
            source.Play();
            Settings.Changed += SetVolume;
        }

        void OnDestroy() => Settings.Changed -= SetVolume;

        void SetVolume()
        {
            if (source != null) source.volume = Volume;
        }
    }
}
