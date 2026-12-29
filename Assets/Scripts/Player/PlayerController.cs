using System.Collections.Generic;
using LightSnack.Simulation;
using LightSnack.Water;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Swimming, sprinting and boosting.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerMouth), typeof(PlayerHiding))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] float moveSpeed = 5f;
        [SerializeField, Tooltip("The same with a thumb, which can't hold on to sprint as easily")] float touchMoveSpeed = 7.5f;
        [SerializeField, Tooltip("How quickly it reaches the wanted speed (seconds)")] float swimResponse = 0.12f;
        [SerializeField, Tooltip("Strongest push the fins can give")] float maxAcceleration = 45f;
        [SerializeField, Tooltip("How far the nose points up or down when swimming (degrees)")] float maxPitch = 28f;
        [SerializeField, Tooltip("How far the nose points up or down when aiming (degrees)")] float maxLookPitch = 48f;
        [SerializeField] float rotationStabilitySpeed = 10f;
        [SerializeField, Tooltip("How long a knockback overrides steering (seconds)")] float knockbackDuration = 0.25f;

        [Header("Sprint (for as long as it is held)")]
        [SerializeField] float sprintSpeed = 11f;
        [SerializeField, Tooltip("Keeps quick taps from repeating the sound and squish (seconds)")]
        float sprintEffectInterval = 0.6f;

        [Header("Boost")]
        [SerializeField] float boostSpeedMultiplier = 1.5f;
        [SerializeField] float boostTime = 5f;

        [Header("Dash (a tap on sprint)")]
        [SerializeField] float dashSpeed = 34f;
        [SerializeField, Tooltip("Seconds")] float dashTime = 0.34f;
        [SerializeField, Tooltip("How fast it can turn in a dash (degrees per second)")] float dashTurn = 320f;
        [SerializeField, Tooltip("Seconds from one dash to the next")] float dashInterval = 0.5f;

        [Header("Dodge")]
        [SerializeField] float dodgeSpeed = 31f;
        [SerializeField, Tooltip("Seconds")] float dodgeTime = 0.26f;
        [SerializeField, Tooltip("Seconds from one dodge to the next")] float dodgeInterval = 0.4f;
        [SerializeField, Tooltip("How far the nose points up or down in a dash (degrees)")] float maxDashPitch = 62f;

        [Header("References")]
        [SerializeField] FishSquisher fishSquisher;
        [SerializeField] FishVisualController fishVisuals;
        [SerializeField] PlayerSoundController playerSoundController;
        [SerializeField] EyeLidController eyeLidController;
        [SerializeField] List<FlutterDriver> flutterDrivers = new();

        // Between half the length and half the height of the fish.
        const float WakeRadius = 1.6f;
        // Wriggles as hard as it can in the mouth of a big fish.
        const float PanicSpeed = 14f;

        Rigidbody2D body;
        PlayerMouth mouth;
        PlayerCapture capture;
        PlayerHealth health;
        PlayerHiding hiding;
        DashTrail trail;
        PlayerHunger hunger;
        CreatureMarker bodyMarker;
        CreatureMarker mouthMarker;

        Vector2 moveInput;
        bool isSprintHeld;
        bool wasSprinting;
        float nextSprintEffectTime;
        float boostEndTime;
        float knockbackEndTime;
        Vector2 dodge;
        float dodgeEndTime;
        float nextDodgeTime;
        Vector2 dash;
        float dashEndTime;
        float nextDashTime;

        public bool IsSprinting => isSprintHeld && moveInput != Vector2.zero;
        public bool IsBoosted => Time.time < boostEndTime;
        public bool IsMouthOpen => mouth.IsOpen;
        public bool IsCaught => capture.IsCaught;
        public Vector2 MouthPosition => mouth.MouthPosition;
        public Vector2 MoveInput => moveInput;
        public Vector2 Facing => fishVisuals.FacesRight ? Vector2.right : Vector2.left;
        /// <summary>Where it looks while it aims, or null to look where it swims.</summary>
        public Vector2? Look { get; set; }
        public bool IsDodging => Time.time < dodgeEndTime;
        public bool IsDashing => Time.time < dashEndTime;
        /// <summary>Its fins are at work, by its own will.</summary>
        public bool IsSwimming => moveInput != Vector2.zero && body.simulated && !IsCaught;
        /// <summary>A moment has to pass between them.</summary>
        public bool CanDash => Time.time >= nextDashTime;
        public bool CanDodge => Time.time >= nextDodgeTime;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            mouth = GetComponent<PlayerMouth>();
            capture = GetComponent<PlayerCapture>();
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            health = GetComponent<PlayerHealth>();
            hiding = GetComponent<PlayerHiding>();
            trail = gameObject.AddComponent<DashTrail>();
            hunger = GetComponent<PlayerHunger>();
        }

        void OnEnable()
        {
            bodyMarker = new CreatureMarker(CreatureKind.Player);
            mouthMarker = new CreatureMarker(CreatureKind.PlayerMouth);
        }

        void OnDisable()
        {
            bodyMarker.Dispose();
            mouthMarker.Dispose();
        }

        public void SetMoveInput(Vector2 input) => moveInput = Vector2.ClampMagnitude(input, 1f);

        public void SetMouthState(bool isOpen)
        {
            if (!IsCaught) mouth.SetHeld(isOpen);
        }

        public void CloseMouth() => mouth.Relax();

        public void SetSprint(bool isHeld) => isSprintHeld = isHeld;

        /// <summary>A burst of speed.</summary>
        public bool TryDash()
        {
            if (IsCaught || !body.simulated || !CanDash || health.IsDead) return false;
            hunger.Exert(PlayerHunger.DashCost);
            nextDashTime = Time.time + dashInterval;
            dashEndTime = Time.time + dashTime;
            dodgeEndTime = 0f;
            dash = DashDirection();
            knockbackEndTime = 0f;
            trail.Play(dashTime, 1.5f, 0.4f);
            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Dash);
            Sounds.Play("dodge", 0.8f, 0.72f);
            return true;
        }

        /// <summary>Where it is steering, or else where it is moving.</summary>
        Vector2 DashDirection() =>
            moveInput.sqrMagnitude > 0.04f ? moveInput.normalized
            : body.linearVelocity.sqrMagnitude > 1f ? body.linearVelocity.normalized : Facing;

        public void Boost()
        {
            boostEndTime = Time.time + boostTime;
            playerSoundController.PlayDashSound();
        }

        /// <summary>A quick dart in the direction it is moving. Nothing can hurt it on the way.</summary>
        public bool TryDodge()
        {
            if (IsCaught || !body.simulated || !CanDodge || health.IsDead) return false;
            hunger.Exert(PlayerHunger.DodgeCost);
            nextDodgeTime = Time.time + dodgeInterval;
            dodgeEndTime = Time.time + dodgeTime;
            dashEndTime = 0f;
            dodge = DashDirection();
            trail.Play(dodgeTime, 0.9f, 0.25f);
            health.Protect(dodgeTime + 0.12f);
            knockbackEndTime = 0f;
            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Dash);
            return true;
        }

        public void Knockback(Vector2 velocity)
        {
            knockbackEndTime = Time.time + knockbackDuration;
            body.linearVelocity = velocity;
        }

        /// <summary>Lets go of everything without biting. Used when input is turned off.</summary>
        public void ResetState()
        {
            moveInput = Vector2.zero;
            isSprintHeld = false;
            dashEndTime = dodgeEndTime = 0f;
            mouth.Relax();
        }

        void Update()
        {
            if (IsSprinting && !wasSprinting) PlaySprintStart();
            wasSprinting = IsSprinting;

            if (Look is { } look && !IsDashing && !IsDodging) fishVisuals.LookTowards(look);
            else fishVisuals.UpdateVisuals(moveInput);
            eyeLidController.SetEyeState(IsSprinting || IsBoosted || IsDashing || IsDodging
                ? EyeLidController.EyeState.Open
                : EyeLidController.EyeState.Normal);
            float speed = IsCaught ? PanicSpeed : body.linearVelocity.magnitude;
            foreach (FlutterDriver driver in flutterDrivers) driver.SetSpeed(speed);
        }

        void FixedUpdate()
        {
            // Only predators look for the body. Small fish follow the open mouth, even into seaweed.
            bodyMarker.Update(body.position, !health.IsDead && !hiding.IsHidden && !IsCaught);
            mouthMarker.Update(mouth.MouthPosition, IsMouthOpen && !health.IsDead);

            // Physics is paused in the happy animation and in the mouth of a big fish.
            if (!body.simulated) return;
            WaterSimulation.AddWake(body.position, body.linearVelocity, WakeRadius);
            if (IsDodging || IsDashing)
            {
                Dart();
                return;
            }
            body.angularVelocity = Mathf.DeltaAngle(body.rotation, WantedPitch()) * rotationStabilitySpeed;
            if (Time.time < knockbackEndTime) return;

            float speed = IsSprinting ? sprintSpeed : Controls.UsesTouch ? touchMoveSpeed : moveSpeed;
            if (IsBoosted) speed *= boostSpeedMultiplier;
            body.linearVelocity = Hydrodynamics.Swim(body.linearVelocity, moveInput * speed, swimResponse,
                maxAcceleration, Time.fixedDeltaTime);
        }

        /// <summary>Nose first, fastest at the start. A dash can be steered a little.</summary>
        void Dart()
        {
            if (!IsDodging && moveInput.sqrMagnitude > 0.04f) dash = Turn(dash, moveInput, dashTurn * Time.fixedDeltaTime);
            Vector2 direction = IsDodging ? dodge : dash;
            float left = IsDodging ? (dodgeEndTime - Time.time) / dodgeTime : (dashEndTime - Time.time) / dashTime;
            body.linearVelocity = direction * (IsDodging ? Mathf.Lerp(dodgeSpeed * 0.5f, dodgeSpeed, left) : Mathf.Lerp(sprintSpeed, dashSpeed, left));
            float pitch = Mathf.Clamp(Mathf.Asin(direction.y) * Mathf.Rad2Deg, -maxDashPitch, maxDashPitch);
            float wanted = fishVisuals.FacesRight ? pitch : -pitch;
            body.angularVelocity = Mathf.DeltaAngle(body.rotation, wanted) * rotationStabilitySpeed * 2.5f;
        }

        /// <summary>Whether a direction is behind it, or it is not done turning around.</summary>
        public bool IsTurnedAwayFrom(Vector2 direction) => fishVisuals.IsTurning || Mathf.Abs(direction.x) > FishVisualController.LeastSideways && direction.x > 0f != fishVisuals.FacesRight;

        static Vector2 Turn(Vector2 direction, Vector2 towards, float most)
        {
            float angle = Mathf.MoveTowardsAngle(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg,
                Mathf.Atan2(towards.y, towards.x) * Mathf.Rad2Deg, most) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        float WantedPitch()
        {
            Vector2 velocity = body.linearVelocity;
            float speed = velocity.magnitude;
            if (Look is { } look)
            {
                float up = Mathf.Clamp(Mathf.Asin(look.normalized.y) * Mathf.Rad2Deg, -maxLookPitch, maxLookPitch);
                return fishVisuals.FacesRight ? up : -up;
            }
            if (speed < 0.1f) return 0f;
            float pitch = velocity.y / speed * Mathf.Clamp01(speed / moveSpeed) * maxPitch;
            return fishVisuals.FacesRight ? pitch : -pitch;
        }

        void PlaySprintStart()
        {
            if (Time.time < nextSprintEffectTime) return;
            nextSprintEffectTime = Time.time + sprintEffectInterval;
            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Dash);
            playerSoundController.PlayDashSound();
        }
    }
}
