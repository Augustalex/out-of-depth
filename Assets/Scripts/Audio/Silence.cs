using UnityEngine;

namespace LightSnack
{
    /// <summary>Nobody is listening when the game runs without a window, as it does in tests.</summary>
    static class Silence
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void KeepQuiet()
        {
            if (Application.isBatchMode) AudioListener.volume = 0f;
        }
    }
}
