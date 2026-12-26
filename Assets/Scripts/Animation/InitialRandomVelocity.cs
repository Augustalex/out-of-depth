using UnityEngine;

namespace LightSnack
{
    /// <summary>Flings the object in a random direction when it appears.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class InitialRandomVelocity : MonoBehaviour
    {
        [SerializeField, Min(0f)] float minSpeed = 2f;
        [SerializeField, Min(0f)] float maxSpeed = 5f;
        [SerializeField] bool applyRandomTorque;
        [SerializeField, Tooltip("Degrees per second")] float minTorque = -10f;
        [SerializeField, Tooltip("Degrees per second")] float maxTorque = 10f;

        void OnEnable()
        {
            var body = GetComponent<Rigidbody2D>();
            float angle = Random.Range(0f, 2f * Mathf.PI);
            body.linearVelocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(minSpeed, maxSpeed);
            body.angularVelocity = applyRandomTorque ? Random.Range(minTorque, maxTorque) : 0f;
        }
    }
}
