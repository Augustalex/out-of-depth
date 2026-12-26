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
        [SerializeField, Tooltip("How long it takes to turn around (seconds)")] float turnDuration = 0.28f;

        const float ThinnestTurn = 0.08f;

        float nextFlipTime;
        float tilt;
        float tiltVelocity;
        float turn;

        public bool FacesRight { get; private set; }

        void Awake()
        {
            FacesRight = transform.localScale.x > 0f == spriteFacesRightInitially;
            turn = FacesRight ? 1f : -1f;
        }

        public void UpdateVisuals(Vector2 velocity)
        {
            ChooseFacing(velocity.x);
            Turn();
            Tilt(velocity);
        }

        void ChooseFacing(float horizontalVelocity)
        {
            bool wantsRight = horizontalVelocity > 0f;
            if (!flipEnabled || wantsRight == FacesRight) return;
            if (Mathf.Abs(horizontalVelocity) <= flipVelocityThreshold || Time.time < nextFlipTime) return;

            FacesRight = wantsRight;
            nextFlipTime = Time.time + flipCooldown;
        }

        /// <summary>Narrows and widens again, like a flat fish seen turning around in depth.</summary>
        void Turn()
        {
            float target = FacesRight ? 1f : -1f;
            if (turn == target) return;

            turn = Mathf.MoveTowards(turn, target, 2f / Mathf.Max(turnDuration, 0.01f) * Time.deltaTime);
            float width = Mathf.Sin(turn * Mathf.PI * 0.5f);
            if (Mathf.Abs(width) < ThinnestTurn) width = width < 0f ? -ThinnestTurn : ThinnestTurn;
            Vector3 scale = transform.localScale;
            scale.x = spriteFacesRightInitially ? width : -width;
            transform.localScale = scale;
        }

        void Tilt(Vector2 velocity)
        {
            float speed = velocity.magnitude;
            float target = speed > movementVelocityThreshold ? velocity.y / speed * maxTiltAngle : 0f;
            tilt = Mathf.SmoothDamp(tilt, FacesRight ? target : -target, ref tiltVelocity, tiltSmoothTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
