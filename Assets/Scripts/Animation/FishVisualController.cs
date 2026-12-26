using UnityEngine;

namespace LightSnack
{
    /// <summary>Turns the fish to face where it swims and tilts it up or down.</summary>
    public sealed class FishVisualController : MonoBehaviour
    {
        [SerializeField] bool flipEnabled = true;

        [Header("Tilting")]
        [SerializeField] float maxTiltAngle = 8f;
        [SerializeField] float tiltSmoothTime = 0.3f;

        [Header("Flipping")]
        [SerializeField] bool spriteFacesRightInitially = true;
        [SerializeField] float flipVelocityThreshold = 0.4f;
        [SerializeField] float movementVelocityThreshold = 0.15f;
        [SerializeField] float flipCooldown = 0.5f;

        bool facesRight;
        float nextFlipTime;
        float tilt;
        float tiltVelocity;

        void Awake() => facesRight = transform.localScale.x > 0f == spriteFacesRightInitially;

        public void UpdateVisuals(Vector2 velocity)
        {
            Flip(velocity.x);
            Tilt(velocity);
        }

        void Flip(float horizontalVelocity)
        {
            bool wantsRight = horizontalVelocity > 0f;
            if (!flipEnabled || wantsRight == facesRight) return;
            if (Mathf.Abs(horizontalVelocity) <= flipVelocityThreshold || Time.time < nextFlipTime) return;

            facesRight = wantsRight;
            nextFlipTime = Time.time + flipCooldown;
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (facesRight == spriteFacesRightInitially ? 1f : -1f);
            transform.localScale = scale;
        }

        void Tilt(Vector2 velocity)
        {
            float speed = velocity.magnitude;
            float target = speed > movementVelocityThreshold ? velocity.y / speed * maxTiltAngle : 0f;
            tilt = Mathf.SmoothDamp(tilt, facesRight ? target : -target, ref tiltVelocity, tiltSmoothTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
