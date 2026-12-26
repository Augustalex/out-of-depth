using UnityEngine;

namespace LightSnack
{
    /// <summary>Looks where the fish is going, and glances around while it is still.</summary>
    public sealed class PupilController : MonoBehaviour
    {
        [SerializeField] Rigidbody2D targetRigidbody;
        [SerializeField, Tooltip("Defaults to the parent")] Transform eyeCenter;
        [SerializeField] float movementThreshold = 0.1f;
        [SerializeField] float lookSpeed = 10f;
        [SerializeField] Vector2 lookRadius = new(0.3f, 0.3f);
        [SerializeField] float minIdleLookTime = 0.5f;
        [SerializeField] float maxIdleLookTime = 1.5f;

        Vector2 lookTarget;
        float nextGlanceTime;

        void Awake()
        {
            if (eyeCenter == null) eyeCenter = transform.parent;
            transform.localPosition = Vector3.zero;
        }

        void Update()
        {
            Vector2 velocity = targetRigidbody.linearVelocity;
            if (velocity.sqrMagnitude > movementThreshold * movementThreshold)
            {
                Vector2 direction = eyeCenter.InverseTransformDirection(velocity).normalized;
                lookTarget = Vector2.Scale(direction, lookRadius);
                nextGlanceTime = 0f;
            }
            else if (Time.time >= nextGlanceTime)
            {
                lookTarget = Vector2.Scale(Random.insideUnitCircle, lookRadius);
                nextGlanceTime = Time.time + Random.Range(minIdleLookTime, maxIdleLookTime);
            }
            transform.localPosition = Vector3.Lerp(transform.localPosition, lookTarget, Time.deltaTime * lookSpeed);
        }
    }
}
