using UnityEngine;

namespace LightSnack
{
    /// <summary>Emits more bubbles the faster the fish swims.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class BubbleController : MonoBehaviour
    {
        [SerializeField] Rigidbody2D fishRigidbody;
        [SerializeField] float minEmissionRate = 1f;
        [SerializeField] float maxEmissionRate = 10f;
        [SerializeField, Min(0.01f)] float speedForMaxEmission = 5f;

        ParticleSystem.EmissionModule emission;

        void Awake() => emission = GetComponent<ParticleSystem>().emission;

        void Update()
        {
            float effort = fishRigidbody.linearVelocity.magnitude / speedForMaxEmission;
            emission.rateOverTime = Mathf.Lerp(minEmissionRate, maxEmissionRate, effort);
        }
    }
}
