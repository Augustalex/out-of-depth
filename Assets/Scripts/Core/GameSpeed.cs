using UnityEngine;

namespace LightSnack
{
    /// <summary>How fast time goes: slow for big moments, and not at all while the menu is open.</summary>
    public static class GameSpeed
    {
        static float slowness = 1f;
        static bool isPaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            slowness = 1f;
            IsPaused = false;
        }

        public static bool IsPaused
        {
            get => isPaused;
            set
            {
                isPaused = value;
                Apply();
            }
        }

        /// <summary>1 is as usual.</summary>
        public static float Slowness
        {
            set
            {
                slowness = value;
                Apply();
            }
        }

        /// <summary>For what goes on at its own pace in slow motion, but still has to stop for the menu.</summary>
        public static float RealDeltaTime => isPaused ? 0f : Time.unscaledDeltaTime;

        static void Apply() => Time.timeScale = isPaused ? 0f : slowness;
    }
}
