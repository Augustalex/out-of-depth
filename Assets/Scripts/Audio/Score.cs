using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The music of the deep. One piece at a time, faded into the next. A piece goes on where it stopped.</summary>
    public sealed class Score : MonoBehaviour
    {
        const float Loudness = 0.62f;

        readonly Dictionary<string, AudioSource> pieces = new();
        float fadeTime = 2f;
        string playing = "";
        AudioLowPassFilter water;
        float muffled;

        public static Score Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        void Awake() => Current = this;

        /// <summary>Fades over to a piece, or to silence for "".</summary>
        public void Play(string piece, float fade = 2.5f, bool fromStart = false)
        {
            if (piece == playing) return;
            playing = piece;
            fadeTime = fade;
            if (piece == "") return;
            if (!pieces.TryGetValue(piece, out AudioSource source))
            {
                source = gameObject.AddComponent<AudioSource>();
                source.clip = GameContent.Get<AudioClip>(piece);
                source.loop = true;
                source.volume = 0f;
                source.playOnAwake = false;
                pieces[piece] = source;
            }
            if (fromStart) source.Stop();
            if (!source.isPlaying) source.Play();
        }

        void Update()
        {
            Muffle();
            // Changes in the menu are heard at once.
            float step = Loudness / (GameSpeed.IsPaused ? 0.3f : Mathf.Max(fadeTime, 0.05f)) * Time.unscaledDeltaTime;
            foreach ((string piece, AudioSource source) in pieces)
            {
                source.volume = Mathf.MoveTowards(source.volume, piece == playing ? Loudness * Settings.Music : 0f, step);
                if (source.volume <= 0f && source.isPlaying && piece != playing) source.Pause();
            }
        }

        /// <summary>It sounds as if from further down while the menu is open.</summary>
        void Muffle()
        {
            muffled = Mathf.MoveTowards(muffled, GameSpeed.IsPaused ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            if (water == null)
            {
                if (muffled <= 0f || pieces.Count == 0) return;
                water = gameObject.AddComponent<AudioLowPassFilter>();
            }
            water.enabled = muffled > 0f;
            water.cutoffFrequency = 20000f * Mathf.Pow(0.045f, muffled);
        }
    }
}
