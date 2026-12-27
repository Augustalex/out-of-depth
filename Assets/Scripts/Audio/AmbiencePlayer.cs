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

        /// <summary>From 0, which is silent, to 1.</summary>
        public float Loudness
        {
            set
            {
                loudness = value;
                if (source != null) source.volume = maxAmbienceVolume * loudness;
            }
        }

        void Start()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = backgroundAmbienceClip;
            source.volume = maxAmbienceVolume * loudness;
            source.loop = true;
            source.Play();
        }
    }
}
