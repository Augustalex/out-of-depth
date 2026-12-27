using UnityEngine;

namespace LightSnack
{
    /// <summary>Shakes the view, after the camera has found its place.</summary>
    [DefaultExecutionOrder(1050)]
    public sealed class Shake : MonoBehaviour
    {
        static float strength;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => strength = 0f;

        /// <summary>1 is as strong as it gets.</summary>
        public static void Add(float amount) => strength = Mathf.Min(1f, strength + amount);

        void LateUpdate()
        {
            if (strength <= 0f || GameSpeed.IsPaused) return;
            strength = Mathf.Max(0f, strength - Time.deltaTime * 1.4f);
            float time = Time.time * 22f;
            transform.position += new Vector3(Mathf.PerlinNoise(time, 0f) - 0.5f, Mathf.PerlinNoise(0f, time) - 0.5f) * (strength * strength * 2.6f * Settings.Shake);
        }
    }
}
