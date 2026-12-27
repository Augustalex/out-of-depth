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

        Controls controls;
        EarlyPress dash;
        PlayerHealth health;
        TouchControls touch;
        StuckKeys stuckKeys;
        bool isInControl;
        int untrustedUntilFrame = -1;

        public PlayerCameraController Camera => cameraController;
        /// <summary>Whether what is pressed reaches the fish.</summary>
        public bool IsInControl => isInControl && isActiveAndEnabled;
        internal TouchPresses Touch => controls.Touch;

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
            touch = TouchControls.Create(this);
        }

        void OnDisable() => Release();

        void OnDestroy()
        {
            controls.Dispose();
            if (touch != null) Destroy(touch.gameObject);
        }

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
            // What closes the menu isn't meant for the fish either.
            if (health.IsDead || GameSpeed.IsPaused || Menu.TakesInput)
            {
                Release();
                return;
            }
            isInControl = true;

            playerController.SetMoveInput(controls.Move);
            playerController.SetSprint(controls.Sprint.IsHeld);
            dash.Update(controls.Sprint.WasTapped || controls.Dash.WasPressed);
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
    }
}
