using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>How a fish swims. The movement itself runs in <see cref="FishSimulationSystem"/>.</summary>
    public sealed class FishMovement : MonoBehaviour
    {
        [Header("Speed")]
        [SerializeField] float normalSpeed = 2f;
        [SerializeField] float idleSpeed = 0.75f;
        [SerializeField] float acceleration = 3f;
        [SerializeField] float deceleration = 5f;
        [SerializeField, Tooltip("Distance at which a target counts as reached")]
        float reachTargetThreshold = 0.2f;
        [SerializeField] float wanderInterval = 2f;
        [SerializeField, Range(0f, 1f), Tooltip("How steeply it wanders: 1 goes anywhere, 0 only sideways")]
        float wanderRise = 1f;

        [Header("Dash")]
        [SerializeField] float dashSpeed = 6f;
        [SerializeField] float dashDuration = 0.35f;
        [SerializeField] float dashCooldown = 2.5f;

        [Header("Staying upright")]
        [SerializeField, Tooltip("Degrees per second of correction for each degree of tilt")]
        float uprightStrength = 3f;
        [SerializeField, Tooltip("Degrees per second")] float maxUprightSpeed = 180f;

        [SerializeField] Rigidbody2D rb;

        public Rigidbody2D Body => rb;

        void Awake()
        {
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public FishMotor ToMotor(float fleeMultiplier, float attractionMultiplier) => new()
        {
            NormalSpeed = normalSpeed,
            IdleSpeed = idleSpeed,
            FleeSpeed = normalSpeed * fleeMultiplier,
            AttractedSpeed = normalSpeed * attractionMultiplier,
            DashSpeed = dashSpeed,
            DashDuration = dashDuration,
            DashCooldown = dashCooldown,
            Acceleration = acceleration,
            Deceleration = deceleration,
            ArriveDistance = reachTargetThreshold,
            WanderInterval = wanderInterval,
            WanderRise = wanderRise,
            UprightStrength = uprightStrength,
            MaxUprightSpeed = maxUprightSpeed,
        };
    }
}
