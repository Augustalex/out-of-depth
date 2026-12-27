using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Crossfades between intro, normal and danger music. Each mode has its own source, so a fade can be
    /// interrupted at any point without a cut.
    /// </summary>
    public sealed class MusicController : MonoBehaviour
    {
        public enum GameMode { Intro, Normal, Danger, Silent }

        [Header("Music")]
        [SerializeField] AudioClip introMusic;
        [SerializeField] AudioClip normalMusic;
        [SerializeField] AudioClip dangerMusic;
        [SerializeField, Range(0f, 1f)] float maxMusicVolume = 0.8f;
        [SerializeField, Range(0.1f, 10f)] float crossfadeDuration = 2f;
        [SerializeField] GameMode startMode = GameMode.Intro;

        [Header("Start sound")]
        [SerializeField] AudioClip startSound;
        [SerializeField, Range(0f, 1f)] float startSoundVolume = 0.8f;

        [Header("Danger")]
        [SerializeField] Transform playerTransform;
        [SerializeField] Transform dangerSourceTransform;
        [SerializeField] float dangerDistanceThreshold = 15f;

        AudioSource[] tracks;
        AudioSource effects;
        AudioLowPassFilter water;

        /// <summary>How much water is between the music and the listener, from 0 to 1.</summary>
        public float Muffled
        {
            set
            {
                if (water == null) water = gameObject.AddComponent<AudioLowPassFilter>();
                water.enabled = value > 0f;
                water.cutoffFrequency = 20000f * Mathf.Pow(0.025f, value);
            }
        }

        public GameMode Mode { get; private set; }

        void Awake()
        {
            tracks = new[] { CreateTrack(introMusic), CreateTrack(normalMusic), CreateTrack(dangerMusic) };
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;

            Mode = startMode;
            AudioSource first = tracks[(int)startMode];
            first.volume = maxMusicVolume * Settings.Music;
            first.Play();
        }

        void Update()
        {
            if (Mode is not (GameMode.Intro or GameMode.Silent)) SwitchMode(IsDangerNear ? GameMode.Danger : GameMode.Normal);

            float step = maxMusicVolume / crossfadeDuration * Time.unscaledDeltaTime;
            for (int i = 0; i < tracks.Length; i++) Fade(tracks[i], i == (int)Mode ? maxMusicVolume * Settings.Music : 0f, step);
        }

        public void EndIntroMode()
        {
            if (Mode != GameMode.Intro) return;
            if (startSound != null) effects.PlayOneShot(startSound, startSoundVolume * Settings.Sound);
            SwitchMode(GameMode.Normal);
        }

        public void SwitchMode(GameMode mode) => Mode = mode;

        bool IsDangerNear => dangerSourceTransform != null &&
            Vector2.Distance(playerTransform.position, dangerSourceTransform.position) <= dangerDistanceThreshold;

        static void Fade(AudioSource track, float targetVolume, float step)
        {
            if (targetVolume > 0f && !track.isPlaying) track.Play();
            track.volume = Mathf.MoveTowards(track.volume, targetVolume, step);
            if (track.volume <= 0f && track.isPlaying) track.Stop();
        }

        AudioSource CreateTrack(AudioClip clip)
        {
            var track = gameObject.AddComponent<AudioSource>();
            track.clip = clip;
            track.loop = true;
            track.playOnAwake = false;
            track.volume = 0f;
            return track;
        }
    }
}
