using System.Collections.Generic;
using LightSnack.Simulation;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Swimming, dashing, boosting and biting.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Eater), typeof(PlayerHiding))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] float moveSpeed = 5f;
        [SerializeField] float rotationStabilitySpeed = 10f;
        [SerializeField] float targetRotationAngle;
        [SerializeField, Tooltip("How long a knockback overrides steering (seconds)")] float knockbackDuration = 0.25f;

        [Header("Dash (while held)")]
        [SerializeField] float dashSpeed = 15f;
        [SerializeField, Tooltip("Longest possible dash (seconds)")] float dashDuration = 5f;
        [SerializeField, Tooltip("A quick tap still dashes this long (seconds)")] float minDashDuration = 0.2f;
        [SerializeField, Tooltip("Rest after a dash ends (seconds)")] float dashCooldown = 1f;

        [Header("Boost")]
        [SerializeField] float boostSpeedMultiplier = 1.5f;
        [SerializeField] float boostTime = 5f;

        [Header("References")]
        [SerializeField] FishSquisher fishSquisher;
        [SerializeField] FishVisualController fishVisuals;
        [SerializeField] PlayerSoundController playerSoundController;
        [SerializeField] BodyController bodyController;
        [SerializeField] EyeLidController eyeLidController;
        [SerializeField] List<FlutterDriver> flutterDrivers = new();

        Rigidbody2D body;
        Eater eater;
        PlayerHealth health;
        PlayerHiding hiding;
        CreatureMarker bodyMarker;
        CreatureMarker mouthMarker;

        Vector2 moveInput;
        bool isDashHeld;
        float dashStartTime;
        float nextDashTime;
        float boostEndTime;
        float knockbackEndTime;

        public bool IsDashing { get; private set; }
        public bool IsBoosted => Time.time < boostEndTime;
        public bool IsMouthOpen => bodyController.IsMouthOpen;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            eater = GetComponent<Eater>();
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
            if (isOpen == IsMouthOpen) return;
            bodyController.SetMouthState(isOpen);
            if (isOpen) return;

            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Eat);
            playerSoundController.PlayEatSound();
            eater.Bite();
        }

        public void TryDash()
        {
            if (IsDashing || Time.time < nextDashTime || moveInput == Vector2.zero) return;
            IsDashing = true;
            isDashHeld = true;
            dashStartTime = Time.time;
            fishSquisher.TriggerSquish(FishSquisher.SquishActionType.Dash);
            playerSoundController.PlayDashSound();
        }

        public void ReleaseDash() => isDashHeld = false;

        public void Boost()
        {
            boostEndTime = Time.time + boostTime;
            playerSoundController.PlayDashSound();
        }

        public void Knockback(Vector2 velocity)
        {
            EndDash();
            knockbackEndTime = Time.time + knockbackDuration;
            body.linearVelocity = velocity;
        }

        /// <summary>Lets go of everything without biting. Used when input is turned off.</summary>
        public void ResetState()
        {
            moveInput = Vector2.zero;
            EndDash();
            bodyController.SetMouthState(false);
        }

        void Update()
        {
            if (IsDashing && HasDashEnded()) EndDash();

            fishVisuals.UpdateVisuals(moveInput);
            eyeLidController.SetEyeState(IsDashing || IsBoosted
                ? EyeLidController.EyeState.Open
                : EyeLidController.EyeState.Normal);
            float speed = body.linearVelocity.magnitude;
            foreach (FlutterDriver driver in flutterDrivers) driver.SetSpeed(speed);
        }

        void FixedUpdate()
        {
            // Only predators look for the body. Small fish follow the open mouth, even into seaweed.
            bodyMarker.Update(body.position, !health.IsDead && !hiding.IsHidden);
            mouthMarker.Update(eater.MouthPosition, IsMouthOpen && !health.IsDead);

            // Physics is paused while the happy animation plays.
            if (!body.simulated) return;
            body.angularVelocity = Mathf.DeltaAngle(body.rotation, targetRotationAngle) * rotationStabilitySpeed;
            if (Time.time < knockbackEndTime) return;

            float speed = IsDashing ? dashSpeed : moveSpeed;
            if (IsBoosted) speed *= boostSpeedMultiplier;
            body.linearVelocity = moveInput * speed;
        }

        bool HasDashEnded()
        {
            float elapsed = Time.time - dashStartTime;
            return elapsed >= dashDuration || (!isDashHeld && elapsed >= minDashDuration);
        }

        void EndDash()
        {
            if (!IsDashing) return;
            IsDashing = false;
            isDashHeld = false;
            nextDashTime = Time.time + dashCooldown;
        }
    }
}
