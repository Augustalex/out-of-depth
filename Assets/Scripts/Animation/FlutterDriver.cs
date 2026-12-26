using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack
{
    /// <summary>Makes a fin or body wiggle with speed. The animation runs in <see cref="FlutterBatch"/>.</summary>
    public sealed class FlutterDriver : MonoBehaviour
    {
        [SerializeField] float baseFrequencyMultiplier = 1f;
        [SerializeField, Tooltip("How quickly the wiggle follows changes in speed")] float intensityLerpSpeed = 5f;
        [SerializeField, Min(0.01f)] float velocityForMaxIntensity = 5f;

        [Header("Rotation")]
        [SerializeField] bool useRotateZ = true;
        [SerializeField, Tooltip("Degrees")] float rotationAmount = 15f;
        [SerializeField] float rotationFrequency = 5f;

        [Header("Squish X")]
        [SerializeField] bool useSquishX;
        [SerializeField, Tooltip("Fraction of the original scale")] float squishXAmount = 0.1f;
        [SerializeField] float squishXFrequency = 6f;

        [Header("Squish Y")]
        [SerializeField] bool useSquishY;
        [SerializeField, Tooltip("Fraction of the original scale")] float squishYAmount = 0.1f;
        [SerializeField] float squishYFrequency = 6f;

        FlutterMotion motion;

        /// <summary>Index in the batch, or -1 while not animated.</summary>
        internal int BatchIndex { get; set; } = -1;

        void Awake() => motion = new FlutterMotion
        {
            RestRotation = transform.localRotation,
            RestScale = transform.localScale,
            Amount = new float3(useSquishX ? squishXAmount : 0f, useSquishY ? squishYAmount : 0f,
                useRotateZ ? math.radians(rotationAmount) : 0f),
            Frequency = new float3(squishXFrequency, squishYFrequency, rotationFrequency) * baseFrequencyMultiplier,
            Responsiveness = intensityLerpSpeed,
            // Different phases keep neighbouring fins from moving in lockstep.
            TimeOffset = Random.Range(0f, 2f * math.PI),
        };

        void OnEnable() => FlutterBatch.Add(this, motion);
        void OnDisable() => FlutterBatch.Remove(this);

        public void SetSpeed(float speed)
        {
            if (BatchIndex >= 0) FlutterBatch.SetIntensity(BatchIndex, math.saturate(speed / velocityForMaxIntensity));
        }
    }
}
