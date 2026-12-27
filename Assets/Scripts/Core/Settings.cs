using System;
using UnityEngine;

namespace LightSnack
{
    /// <summary>What the player has chosen in the menu. It is remembered.</summary>
    public static class Settings
    {
        const string Saved = "settings.";
        /// <summary>How much bigger everything on the screen is for each choice of size.</summary>
        static readonly float[] sizes = { 0.86f, 1f, 1.18f };

        static float sound, music, shake;
        static bool hasHints;
        static int size;

        /// <summary>From 0 to 1.</summary>
        public static float Sound { get => sound; set => Save("sound", sound = Mathf.Clamp01(value)); }
        /// <summary>From 0 to 1.</summary>
        public static float Music { get => music; set => Save("music", music = Mathf.Clamp01(value)); }
        /// <summary>How much the view shakes, from 0 to 1.</summary>
        public static float Shake { get => shake; set => Save("shake", shake = Mathf.Clamp01(value)); }

        /// <summary>Whether the game teaches. Turned on again, it starts from the beginning.</summary>
        public static bool HasHints
        {
            get => hasHints;
            set
            {
                if (value && !hasHints) Hints.Forget();
                Save("hints", (hasHints = value) ? 1f : 0f);
            }
        }

        /// <summary>Of texts and signs: 0 is small, 1 normal and 2 big.</summary>
        public static int Size { get => size; set => Save("size", size = Mathf.Clamp(value, 0, sizes.Length - 1)); }
        public static float Scale => sizes[size];

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Load()
        {
            Changed = null;
            sound = PlayerPrefs.GetFloat(Saved + "sound", 1f);
            music = PlayerPrefs.GetFloat(Saved + "music", 1f);
            shake = PlayerPrefs.GetFloat(Saved + "shake", 1f);
            hasHints = PlayerPrefs.GetFloat(Saved + "hints", 1f) > 0f;
            size = Mathf.RoundToInt(PlayerPrefs.GetFloat(Saved + "size", 1f));
        }

        static void Save(string name, float value)
        {
            PlayerPrefs.SetFloat(Saved + name, value);
            Changed?.Invoke();
        }
    }
}
