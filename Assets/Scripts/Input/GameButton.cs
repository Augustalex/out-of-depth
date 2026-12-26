using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace LightSnack
{
    /// <summary>
    /// Something the player can press, on any device. It looks at what is held down right now instead of adding up
    /// presses and releases, so it can't get out of step with the keys.
    /// </summary>
    public sealed class GameButton
    {
        /// <summary>A press shorter than this is a tap (seconds).</summary>
        const float LongestTap = 0.22f;
        /// <summary>Triggers count as pressed from here.</summary>
        const float LeastDepth = 0.06f;

        readonly InputAction action = new(type: InputActionType.Button);
        bool isMuted;
        float pressedAt;

        /// <summary>Held down. A press that is over within one frame still counts for that frame.</summary>
        public bool IsHeld { get; private set; }
        public bool WasPressed { get; private set; }
        /// <summary>Let go of right after it was pressed.</summary>
        public bool WasTapped { get; private set; }
        /// <summary>How far down it is, from 0 to 1.</summary>
        public float Depth { get; private set; }
        /// <summary>Whether it is a trigger, where the depth is more than on or off.</summary>
        public bool HasDepth { get; private set; }

        internal GameButton(string[] paths)
        {
            foreach (string path in paths) action.AddBinding(path);
            action.Enable();
        }

        internal void Dispose() => action.Dispose();

        /// <summary>Lets go of it. If it is held down now, that keeps counting.</summary>
        internal void Forget()
        {
            IsHeld = WasPressed = WasTapped = false;
            Depth = 0f;
        }

        /// <summary>Lets go of it, and leaves it alone until it has really been released.</summary>
        internal void Mute()
        {
            Forget();
            isMuted = true;
        }

        internal void Read()
        {
            bool wasHeld = IsHeld;
            bool isDown = ReadControls(out float depth, out bool hasDepth);
            bool isStillMuted = isMuted && isDown && !action.WasReleasedThisFrame();
            Forget();
            if (isStillMuted) return;
            isMuted = false;

            WasPressed = action.WasPressedThisFrame();
            IsHeld = isDown || WasPressed;
            Depth = IsHeld ? Mathf.Max(depth, hasDepth ? 0f : 1f) : 0f;
            HasDepth = hasDepth;
            WasTapped = wasHeld && !IsHeld && Time.unscaledTime - pressedAt < LongestTap;
            // Nobody saw when it was pressed if it was already down, so it can't become a tap.
            if (WasPressed) pressedAt = Time.unscaledTime;
            else if (IsHeld && !wasHeld) pressedAt = float.NegativeInfinity;
            if (WasPressed && action.activeControl is { } used) Controls.UsesGamepad = used.device is Gamepad;
        }

        bool ReadControls(out float depth, out bool hasDepth)
        {
            bool isDown = false;
            depth = 0f;
            hasDepth = false;
            foreach (InputControl control in action.controls)
            {
                if (control is not ButtonControl button) continue;
                if (button.device is Gamepad pad && (button == pad.leftTrigger || button == pad.rightTrigger))
                {
                    float pressed = button.ReadValue();
                    if (pressed <= LeastDepth || pressed <= depth) continue;
                    isDown = hasDepth = true;
                    depth = pressed;
                }
                else if (button.isPressed)
                {
                    isDown = true;
                    depth = 1f;
                    hasDepth = false;
                }
            }
            return isDown;
        }
    }
}
