using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace LightSnack
{
    /// <summary>
    /// Lets the mouse be a finger on a phone, to try that out on a computer. Start the game with -touch, or with -tablet.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class MouseFinger : MonoBehaviour
    {
        const float PhoneInches = 2.6f, TabletInches = 6.1f;

        static MouseFinger current;
        Touchscreen screen;
        int touches;

        public static void CreateIfAsked()
        {
            string[] words = Environment.GetCommandLineArgs();
            bool isTablet = Array.IndexOf(words, "-tablet") >= 0;
            if (current != null || !isTablet && Array.IndexOf(words, "-touch") < 0) return;
            ScreenFit.Pretend = (isTablet ? TabletInches : PhoneInches, Vector4.zero);
            Controls.InUse = InputKind.Touch;
            current = new GameObject("Mouse Finger").AddComponent<MouseFinger>();
            DontDestroyOnLoad(current.gameObject);
        }

        void OnEnable() => screen = InputSystem.AddDevice<Touchscreen>();
        void OnDisable() => InputSystem.RemoveDevice(screen);

        void Update()
        {
            if (Mouse.current is not { } mouse) return;
            if (mouse.leftButton.wasPressedThisFrame) Send(++touches, TouchPhase.Began, mouse);
            else if (mouse.leftButton.wasReleasedThisFrame) Send(touches, TouchPhase.Ended, mouse);
            else if (mouse.leftButton.isPressed && mouse.delta.ReadValue() != Vector2.zero) Send(touches, TouchPhase.Moved, mouse);
        }

        void Send(int id, TouchPhase phase, Mouse mouse) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = mouse.position.ReadValue() });
    }
}
