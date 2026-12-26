using UnityEngine;

namespace LightSnack
{
    /// <summary>Launches the object in a set direction when it appears.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class InitialVelocity : MonoBehaviour
    {
        [SerializeField] Vector2 direction = Vector2.right;
        [SerializeField, Min(0f)] float speed = 5f;
        [SerializeField] bool applyTorque;
        [SerializeField, Tooltip("Degrees per second")] float torque;

        void OnEnable()
        {
            var body = GetComponent<Rigidbody2D>();
            body.linearVelocity = direction.normalized * speed;
            if (applyTorque) body.angularVelocity = torque;
        }
    }
}
