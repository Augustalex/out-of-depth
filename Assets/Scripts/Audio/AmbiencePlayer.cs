using UnityEngine;

namespace LightSnack
{
    /// <summary>Loops the underwater ambience.</summary>
    public sealed class AmbiencePlayer : MonoBehaviour
    {
        [SerializeField] AudioClip backgroundAmbienceClip;
        [SerializeField, Range(0f, 1f)] float maxAmbienceVolume = 0.5f;

        void Start()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = backgroundAmbienceClip;
            source.volume = maxAmbienceVolume;
            source.loop = true;
            source.Play();
        }
    }
}
