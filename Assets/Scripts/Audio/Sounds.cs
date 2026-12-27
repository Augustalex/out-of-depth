using UnityEngine;

namespace LightSnack
{
    /// <summary>Plays sounds by file name. They fade and pan with their place in the view.</summary>
    public sealed class Sounds : MonoBehaviour
    {
        const int Voices = 16;
        const float FullVolumeRange = 14f;
        const float FadeRange = 34f;

        static Sounds instance;

        AudioSource[] voices;
        int next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => instance = null;

        /// <summary>Plays it the same everywhere, for the interface and big moments.</summary>
        public static void Play(string name, float volume = 1f, float pitch = 1f) => Voice().Begin(name, volume, pitch, 0f);

        public static void Play(string name, Vector2 place, float volume = 1f, float pitch = 1f)
        {
            Vector2 offset = place - CameraView.Area.center;
            float loudness = Mathf.Clamp01(1f - (offset.magnitude - FullVolumeRange) / FadeRange);
            if (loudness <= 0.01f) return;
            Voice().Begin(name, volume * loudness * loudness, pitch, Mathf.Clamp(offset.x / 40f, -0.7f, 0.7f));
        }

        static Sounds Voice()
        {
            if (instance != null) return instance;
            instance = new GameObject("Sounds").AddComponent<Sounds>();
            DontDestroyOnLoad(instance.gameObject);
            instance.voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                instance.voices[i] = instance.gameObject.AddComponent<AudioSource>();
                instance.voices[i].playOnAwake = false;
            }
            return instance;
        }

        void Begin(string name, float volume, float pitch, float pan)
        {
            var clip = GameContent.Find<AudioClip>(name);
            if (clip == null)
            {
                Debug.LogWarning($"There is no sound called {name}");
                return;
            }
            AudioSource voice = voices[next];
            next = (next + 1) % Voices;
            voice.clip = clip;
            voice.volume = volume * Settings.Sound;
            voice.pitch = pitch;
            voice.panStereo = pan;
            voice.Play();
        }
    }
}
