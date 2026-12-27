using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>
    /// What is pressed in the menu, on any device. It doesn't depend on what the player has bound, so that nobody can lock
    /// themselves out.
    /// </summary>
    public sealed class MenuInput
    {
        /// <summary>A direction that is held is repeated, at first after a while (seconds).</summary>
        const float FirstRepeat = 0.38f, NextRepeat = 0.11f;
        const float LeastTilt = 0.55f;

        Vector2Int held;
        float repeatsAt;
        Vector2 lastPointer;

        /// <summary>One step right or left, and up or down.</summary>
        public Vector2Int Step { get; private set; }
        public bool IsConfirmed { get; private set; }
        public bool IsBack { get; private set; }
        /// <summary>Opens and closes the menu.</summary>
        public bool IsMenu { get; private set; }
        /// <summary>To the page beside this one.</summary>
        public int Turn { get; private set; }

        /// <summary>Where the mouse or finger is (pixels), or null when there is none.</summary>
        public Vector2? Pointer { get; private set; }
        public bool HasPointerMoved { get; private set; }
        public bool IsPointerDown { get; private set; }
        public bool WasPointerPressed { get; private set; }
        public bool WasPointerReleased { get; private set; }

        public void Read()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool isEscape = keys is { escapeKey: { wasPressedThisFrame: true } };
            IsConfirmed = keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
                || pad is { buttonSouth: { wasPressedThisFrame: true } };
            IsBack = isEscape || keys is { backspaceKey: { wasPressedThisFrame: true } } || pad is { buttonEast: { wasPressedThisFrame: true } };
            IsMenu = isEscape || pad is { startButton: { wasPressedThisFrame: true } } || IsBound("pause");
            Turn = (keys is { tabKey: { wasPressedThisFrame: true } } || pad is { rightShoulder: { wasPressedThisFrame: true } } ? 1 : 0)
                - (pad is { leftShoulder: { wasPressedThisFrame: true } } ? 1 : 0);
            ReadSteps(keys, pad);
            ReadPointer();
            if (Step != Vector2Int.zero || IsConfirmed)
            {
                bool isPad = pad != null && (pad.dpad.IsActuated() || pad.leftStick.IsActuated(LeastTilt) || pad.buttonSouth.isPressed);
                Controls.InUse = isPad ? InputKind.Gamepad : InputKind.Keyboard;
            }
        }

        static bool IsBound(string act)
        {
            for (int i = 0; i < Bindings.KeySlots; i++)
            {
                string path = Bindings.Key(act, i);
                if (path != "" && InputSystem.FindControl(path) is UnityEngine.InputSystem.Controls.ButtonControl { wasPressedThisFrame: true }) return true;
            }
            return false;
        }

        void ReadSteps(Keyboard keys, Gamepad pad)
        {
            Vector2 way = Vector2.zero;
            if (keys != null)
            {
                way.x = Value(keys.rightArrowKey, keys.dKey) - Value(keys.leftArrowKey, keys.aKey);
                way.y = Value(keys.upArrowKey, keys.wKey) - Value(keys.downArrowKey, keys.sKey);
            }
            if (pad != null && way == Vector2.zero)
            {
                way = pad.dpad.ReadValue();
                if (way == Vector2.zero && pad.leftStick.ReadValue() is var tilt && tilt.magnitude > LeastTilt)
                    way = Mathf.Abs(tilt.x) > Mathf.Abs(tilt.y) ? new Vector2(tilt.x, 0f) : new Vector2(0f, tilt.y);
            }
            var now = new Vector2Int(way.x > 0.1f ? 1 : way.x < -0.1f ? -1 : 0, way.y > 0.1f ? 1 : way.y < -0.1f ? -1 : 0);
            Step = Vector2Int.zero;
            if (now != held)
            {
                held = Step = now;
                repeatsAt = Time.unscaledTime + FirstRepeat;
            }
            else if (now != Vector2Int.zero && Time.unscaledTime > repeatsAt)
            {
                Step = now;
                repeatsAt = Time.unscaledTime + NextRepeat;
            }
        }

        static float Value(InputControl<float> one, InputControl<float> other) => Mathf.Max(one.ReadValue(), other.ReadValue());

        void ReadPointer()
        {
            WasPointerPressed = WasPointerReleased = HasPointerMoved = false;
            if (Touchscreen.current is { primaryTouch: var touch } && (touch.press.isPressed || touch.press.wasPressedThisFrame || touch.press.wasReleasedThisFrame))
            {
                Controls.InUse = InputKind.Touch;
                Point(touch.position.ReadValue(), touch.press.wasPressedThisFrame, touch.press.wasReleasedThisFrame, touch.press.isPressed);
                return;
            }
            IsPointerDown = false;
            if (Controls.UsesTouch || Mouse.current is not { } mouse)
            {
                Pointer = null;
                return;
            }
            Point(mouse.position.ReadValue(), mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame, mouse.leftButton.isPressed);
            if (HasPointerMoved || WasPointerPressed) Controls.InUse = InputKind.Keyboard;
        }

        void Point(Vector2 place, bool wasPressed, bool wasReleased, bool isDown)
        {
            Pointer = place;
            HasPointerMoved = (place - lastPointer).sqrMagnitude > 1f;
            lastPointer = place;
            WasPointerPressed = wasPressed;
            WasPointerReleased = wasReleased;
            IsPointerDown = isDown;
        }
    }
}
