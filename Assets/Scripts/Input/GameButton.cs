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

        readonly string act;
        InputAction action;
        bool isMuted;
        bool wasTouched;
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

        /// <param name="act">See <see cref="Bindings"/>.</param>
        internal GameButton(string act)
        {
            this.act = act;
            Bind();
        }

        /// <summary>Looks up again which keys and buttons it is on.</summary>
        internal void Bind()
        {
            action?.Dispose();
            action = new InputAction(type: InputActionType.Button);
            foreach (string path in Bindings.Paths(act)) action.AddBinding(path);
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

        internal void Read(TouchPresses touch)
        {
            bool wasHeld = IsHeld;
            bool isTouched = touch.Holds(act), isTouchedAnew = isTouched && !wasTouched;
            wasTouched = isTouched;
            bool isDown = ReadControls(out float depth, out bool hasDepth) || isTouched;
            bool isStillMuted = isMuted && isDown && !action.WasReleasedThisFrame() && !isTouchedAnew;
            Forget();
            if (isStillMuted) return;
            isMuted = false;

            WasPressed = action.WasPressedThisFrame() || isTouchedAnew;
            IsHeld = isDown || WasPressed;
            Depth = IsHeld ? Mathf.Max(depth, hasDepth ? 0f : 1f) : 0f;
            HasDepth = hasDepth;
            WasTapped = wasHeld && !IsHeld && Time.unscaledTime - pressedAt < LongestTap;
            // Nobody saw when it was pressed if it was already down, so it can't become a tap.
            if (WasPressed) pressedAt = Time.unscaledTime;
            else if (IsHeld && !wasHeld) pressedAt = float.NegativeInfinity;
            if (isTouchedAnew) Controls.InUse = InputKind.Touch;
            else if (WasPressed && action.activeControl is { } used) Controls.InUse = used.device is Gamepad ? InputKind.Gamepad : InputKind.Keyboard;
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
