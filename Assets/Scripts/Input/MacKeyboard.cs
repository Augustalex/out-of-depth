#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>What only a Mac needs to make the keyboard behave in a game.</summary>
    public static class MacKeyboard
    {
        const int SessionState = 0;

        /// <summary>The Mac's own numbers for where the keys sit.</summary>
        static readonly Dictionary<Key, ushort> numbers = new()
        {
            [Key.A] = 0, [Key.S] = 1, [Key.D] = 2, [Key.F] = 3, [Key.H] = 4, [Key.G] = 5, [Key.Z] = 6, [Key.X] = 7, [Key.C] = 8,
            [Key.V] = 9, [Key.B] = 11, [Key.Q] = 12, [Key.W] = 13, [Key.E] = 14, [Key.R] = 15, [Key.Y] = 16, [Key.T] = 17,
            [Key.O] = 31, [Key.U] = 32, [Key.I] = 34, [Key.P] = 35, [Key.L] = 37, [Key.J] = 38, [Key.K] = 40, [Key.N] = 45, [Key.M] = 46,
            [Key.Digit1] = 18, [Key.Digit2] = 19, [Key.Digit3] = 20, [Key.Digit4] = 21, [Key.Digit5] = 23, [Key.Digit6] = 22,
            [Key.Digit7] = 26, [Key.Digit8] = 28, [Key.Digit9] = 25, [Key.Digit0] = 29, [Key.Equals] = 24, [Key.Minus] = 27,
            [Key.RightBracket] = 30, [Key.LeftBracket] = 33, [Key.Quote] = 39, [Key.Semicolon] = 41, [Key.Backslash] = 42,
            [Key.Comma] = 43, [Key.Slash] = 44, [Key.Period] = 47, [Key.Enter] = 36, [Key.Tab] = 48, [Key.Space] = 49, [Key.Backspace] = 51,
            [Key.LeftAlt] = 58, [Key.LeftCtrl] = 59, [Key.RightAlt] = 61, [Key.RightCtrl] = 62,
            [Key.LeftArrow] = 123, [Key.RightArrow] = 124, [Key.DownArrow] = 125, [Key.UpArrow] = 126,
        };

        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
        [return: MarshalAs(UnmanagedType.I1)]
        static extern bool CGEventSourceKeyState(int state, ushort key);

        [DllImport("/usr/lib/libobjc.A.dylib")] static extern IntPtr objc_getClass(string name);
        [DllImport("/usr/lib/libobjc.A.dylib")] static extern IntPtr sel_registerName(string name);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr to, IntPtr message);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr to, IntPtr message, string text);
        [DllImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        static extern void Send(IntPtr to, IntPtr message, [MarshalAs(UnmanagedType.I1)] bool value, IntPtr key);

        [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
        static extern ulong CGEventSourceFlagsState(int state);

        const ulong ShiftFlag = 0x20000;

        /// <summary>
        /// The right shift is often reported as not held although it is, so both count as held while the system says that
        /// either of them is.
        /// </summary>
        static bool IsDown(Key key) => key is Key.LeftShift or Key.RightShift
            ? (CGEventSourceFlagsState(SessionState) & ShiftFlag) != 0
            : CGEventSourceKeyState(SessionState, numbers[key]);

        /// <summary>Null if the system can't be asked.</summary>
        public static StuckKeys Watch()
        {
            try
            {
                CGEventSourceKeyState(SessionState, numbers[Key.Space]);
                Debug.Log("Keyboard: watching for stuck keys");
                var watched = new List<Key>(numbers.Keys) { Key.LeftShift, Key.RightShift };
                return new StuckKeys(watched, IsDown);
            }
            catch (Exception problem)
            {
                Debug.LogWarning("Keyboard: can't watch for stuck keys: " + problem.Message);
                return null;
            }
        }

        /// <summary>Holding a letter brings up a menu of accents, which takes the keyboard from the game. Off for this game only.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void TurnOffAccentMenu()
        {
            try
            {
                IntPtr name = Send(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), "ApplePressAndHoldEnabled");
                IntPtr settings = Send(objc_getClass("NSUserDefaults"), sel_registerName("standardUserDefaults"));
                Send(settings, sel_registerName("setBool:forKey:"), false, name);
            }
            catch (Exception problem)
            {
                Debug.LogWarning("Could not turn off the accent menu: " + problem.Message);
            }
        }
    }
}
#endif
