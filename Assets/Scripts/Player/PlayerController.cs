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
        [SerializeField, Tooltip("How quickly it reaches the wanted speed (seconds)")] float swimResponse = 0.12f;
        [SerializeField, Tooltip("Strongest push the fins can give")] float maxAcceleration = 45f;
        [SerializeField, Tooltip("How far the nose points up or down when swimming (degrees)")] float maxPitch = 28f;
        [SerializeField] float rotationStabilitySpeed = 10f;
        [SerializeField, Tooltip("How long a knockback overrides steering (seconds)")] float knockbackDuration = 0.25f;

        [Header("Sprint (for as long as it is held)")]
        [SerializeField] float sprintSpeed = 11f;
        [SerializeField, Tooltip("Keeps quick taps from repeating the sound and squish (seconds)")]
        float sprintEffectInterval = 0.6f;

        [Header("Boost")]
        [SerializeField] float boostSpeedMultiplier = 1.5f;
        [SerializeField] float boostTime = 5f;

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
        CreatureMarker bodyMarker;
        CreatureMarker mouthMarker;

        Vector2 moveInput;
        bool isSprintHeld;
        bool wasSprinting;
        float nextSprintEffectTime;
        float boostEndTime;
        float knockbackEndTime;

        public bool IsSprinting => isSprintHeld && moveInput != Vector2.zero;
        public bool IsBoosted => Time.time < boostEndTime;
        public bool IsMouthOpen => mouth.IsOpen;
        public bool IsCaught => capture.IsCaught;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            mouth = GetComponent<PlayerMouth>();
            capture = GetComponent<PlayerCapture>();
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            health = GetComponent<PlayerHealth>();
            hiding = GetComponent<PlayerHiding>();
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

        public void Boost()
        {
            boostEndTime = Time.time + boostTime;
            playerSoundController.PlayDashSound();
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
            mouth.Relax();
        }

        void Update()
        {
            if (IsSprinting && !wasSprinting) PlaySprintStart();
            wasSprinting = IsSprinting;

            fishVisuals.UpdateVisuals(moveInput);
            eyeLidController.SetEyeState(IsSprinting || IsBoosted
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
            body.angularVelocity = Mathf.DeltaAngle(body.rotation, WantedPitch()) * rotationStabilitySpeed;
            if (Time.time < knockbackEndTime) return;

            float speed = IsSprinting ? sprintSpeed : moveSpeed;
            if (IsBoosted) speed *= boostSpeedMultiplier;
            body.linearVelocity = Hydrodynamics.Swim(body.linearVelocity, moveInput * speed, swimResponse,
                maxAcceleration, Time.fixedDeltaTime);
        }

        float WantedPitch()
        {
            Vector2 velocity = body.linearVelocity;
            float speed = velocity.magnitude;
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
