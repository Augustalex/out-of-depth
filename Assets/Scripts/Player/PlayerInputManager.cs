using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>Turns keyboard, gamepad and touch input into player actions.</summary>
    [RequireComponent(typeof(PlayerController))]
    public sealed class PlayerInputManager : MonoBehaviour
    {
        [SerializeField] PlayerController playerController;
        [SerializeField] PlayerCameraController cameraController;
        [SerializeField] HappyAnimation happyAnimation;

        [Header("Touch")]
        [SerializeField, Tooltip("Distance from the screen center for full speed, as a fraction of half the screen height")]
        float touchJoystickScreenFraction = 0.5f;
        [SerializeField, Tooltip("Fraction of half the screen height around the center that doesn't move the fish")]
        float touchDeadZone = 0.1f;

        PlayerInputActions actions;

        public PlayerCameraController Camera => cameraController;

        void Awake()
        {
            actions = new PlayerInputActions();
            actions.Player.Dash.started += _ => playerController.SetSprint(true);
            actions.Player.Dash.canceled += _ => playerController.SetSprint(false);
            actions.Player.OpenMouth.started += _ => playerController.SetMouthState(true);
            actions.Player.OpenMouth.canceled += _ => playerController.SetMouthState(false);
            actions.Player.BeHappy.performed += _ =>
            {
                if (HasHappyButton) PlayHappy();
            };
            actions.Camera.Zoom.performed += context => cameraController.Zoom(context.ReadValue<float>());
        }

        void OnEnable() => actions.Enable();

        void OnDisable()
        {
            // Reset first: disabling the actions cancels a held mouth button, which would otherwise count as a bite.
            playerController.ResetState();
            actions.Disable();
        }

        void OnDestroy() => actions.Dispose();

        void Update() => playerController.SetMoveInput(
            Touchscreen.current is { primaryTouch: { press: { isPressed: true } } } touchscreen
                ? ToMoveInput(touchscreen.primaryTouch.position.ReadValue())
                : actions.Player.Move.ReadValue<Vector2>());

        /// <summary>For when the deep uses the button for other things too.</summary>
        public bool HasHappyButton { get; set; } = true;

        public void PlayHappy()
        {
            if (!playerController.IsCaught) happyAnimation.PlayAnimation();
        }

        /// <summary>The whole screen is a joystick centered on the fish.</summary>
        Vector2 ToMoveInput(Vector2 touchPosition)
        {
            float halfHeight = Screen.height * 0.5f;
            Vector2 fromCenter = (touchPosition - new Vector2(Screen.width, Screen.height) * 0.5f) / halfHeight;
            return fromCenter.magnitude < touchDeadZone ? Vector2.zero : fromCenter / touchJoystickScreenFraction;
        }
    }
}
