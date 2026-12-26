using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>
    /// Reads the controls once per frame, before everything else, and makes the player act on them. Turn it off to take
    /// the player out of control.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHealth))]
    [DefaultExecutionOrder(-50)]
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

        Controls controls;
        EarlyPress dash;
        PlayerHealth health;
        StuckKeys stuckKeys;
        bool isInControl;
        int untrustedUntilFrame = -1;

        public PlayerCameraController Camera => cameraController;

        /// <summary>Every frame that the player is in control.</summary>
        public event Action<Controls> Played;
        /// <summary>The player lost control, and everything it held is let go of.</summary>
        public event Action LetGo;

        void Awake()
        {
            controls = new Controls();
            dash = new EarlyPress(playerController.TryDash);
            health = GetComponent<PlayerHealth>();
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            stuckKeys = MacKeyboard.Watch();
#endif
        }

        void OnDisable() => Release();

        void OnDestroy() => controls.Dispose();

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) Release();
            // What was held while another program had the keyboard is not meant for the fish. The system also catches up
            // with the keys in the first frames, and may be wrong about them.
            controls.Mute();
            untrustedUntilFrame = Time.frameCount + 2;
        }

        void Update()
        {
            CheckKeys();
            if (Time.frameCount <= untrustedUntilFrame) controls.Mute();
            controls.Read();
            if (health.IsDead)
            {
                Release();
                return;
            }
            isInControl = true;

            playerController.SetMoveInput(TouchSteering() ?? controls.Move);
            playerController.SetSprint(controls.Sprint.IsHeld);
            dash.Update(controls.Sprint.WasTapped);
            playerController.SetMouthState(controls.Mouth.IsHeld);
            if (controls.Happy.WasPressed) PlayHappy();
            cameraController.Zoom(controls.Scroll);
            Played?.Invoke(controls);
        }

        void CheckKeys()
        {
            // Without a keyboard of its own there is nothing to compare with.
            if (stuckKeys == null || Keyboard.current is not { native: true } keyboard) return;
            stuckKeys.Check(keyboard);
            // Releases are never told of while command is held.
            bool wasCommandReleased = keyboard.leftMetaKey.wasReleasedThisFrame || keyboard.rightMetaKey.wasReleasedThisFrame;
            if (wasCommandReleased && !stuckKeys.IsTrusted) controls.Mute();
        }

        void Release()
        {
            controls.Release();
            dash.Forget();
            if (!isInControl) return;
            isInControl = false;
            playerController.ResetState();
            LetGo?.Invoke();
        }

        public void PlayHappy()
        {
            if (!playerController.IsCaught) happyAnimation.PlayAnimation();
        }

        /// <summary>The whole screen is a joystick centered on the fish. Null when nobody touches it.</summary>
        Vector2? TouchSteering()
        {
            if (Touchscreen.current is not { primaryTouch: { press: { isPressed: true } } } screen) return null;
            float halfHeight = Screen.height * 0.5f;
            Vector2 fromCenter = (screen.primaryTouch.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f) / halfHeight;
            return fromCenter.magnitude < touchDeadZone ? Vector2.zero : fromCenter / touchJoystickScreenFraction;
        }
    }
}
