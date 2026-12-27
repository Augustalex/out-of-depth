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

        /// <summary>It only turns around for what is at least this far to the side.</summary>
        public const float LeastSideways = 0.12f;

        public bool FacesRight { get; private set; }
        public bool IsTurning => Mathf.Abs(turn - (FacesRight ? 1f : -1f)) > 0.6f;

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

        /// <summary>Turns at once, for something that it is looking at.</summary>
        public void LookTowards(Vector2 direction)
        {
            direction.Normalize();
            if (flipEnabled && Mathf.Abs(direction.x) > LeastSideways) FacesRight = direction.x > 0f;
            Turn();
            // The body points there already.
            Tilt(Vector2.zero);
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
            // Nothing can be smoothed while time stands still.
            if (Time.deltaTime <= 0f) return;
            float speed = velocity.magnitude;
            float target = speed > movementVelocityThreshold ? velocity.y / speed * maxTiltAngle : 0f;
            tilt = Mathf.SmoothDamp(tilt, FacesRight ? target : -target, ref tiltVelocity, tiltSmoothTime);
            transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
        }
    }
}
