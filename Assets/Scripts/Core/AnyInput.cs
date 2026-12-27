using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace LightSnack
{
    public static class AnyInput
    {
        /// <summary>True on the frame a key, mouse button, gamepad button or finger goes down, unless that was meant for the menu.</summary>
        public static bool WasPressedThisFrame => !Menu.TakesInput && IsPressedAnew;

        static bool IsPressedAnew =>
            Keyboard.current is { anyKey: { wasPressedThisFrame: true } } ||
            Mouse.current is { leftButton: { wasPressedThisFrame: true } } ||
            Touchscreen.current is { primaryTouch: { press: { wasPressedThisFrame: true } } } ||
            WasGamepadPressed;

        static bool WasGamepadPressed
        {
            get
            {
                if (Gamepad.current is not { } gamepad) return false;
                foreach (InputControl control in gamepad.allControls)
                    if (control is ButtonControl { synthetic: false, wasPressedThisFrame: true })
                        return true;
                return false;
            }
        }
    }
}
