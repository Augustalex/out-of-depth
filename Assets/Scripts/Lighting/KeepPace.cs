using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightSnack
{
    /// <summary>
    /// Makes the picture a little coarser, a step at a time, where a browser cannot keep up. The game is played there on
    /// computers of every kind, and tracing the light is most of the work.
    /// </summary>
    public sealed class KeepPace : MonoBehaviour
    {
        const int Watched = 90;
        /// <summary>Seconds. A frame that takes longer is slow, and one much longer says nothing: something was loaded, or the tab was hidden.</summary>
        const float Slow = 1f / 48f, Pause = 0.25f;
        /// <summary>How finely the light is traced, and how sharp the rest is, at every step.</summary>
        static readonly (float light, float picture)[] steps = { (1f, 1f), (0.8f, 1f), (0.62f, 1f), (0.48f, 0.85f), (0.4f, 0.7f) };

        int step, frames, slowFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Application.platform == RuntimePlatform.WebGLPlayer) DontDestroyOnLoad(new GameObject("Keep Pace", typeof(KeepPace)));
        }

        void Update()
        {
            float took = Time.unscaledDeltaTime;
            if (took > Pause) return;
            frames++;
            if (took > Slow) slowFrames++;
            if (frames < Watched) return;
            if (slowFrames > Watched / 3 && step < steps.Length - 1)
            {
                step++;
                WaterLightFeature.Detail = Mathf.Min(WaterLightFeature.Detail, steps[step].light);
                UniversalRenderPipeline.asset.renderScale = Mathf.Min(UniversalRenderPipeline.asset.renderScale, steps[step].picture);
            }
            frames = slowFrames = 0;
        }
    }
}
