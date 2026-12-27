using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>Every key and button in the game: what it is bound to, what it is called, and how it is held right now.</summary>
    public sealed class Controls : IDisposable
    {
        /// <summary>A stick that doesn't quite return to the middle should not make the fish drift.</summary>
        const float StickDrift = 0.1f;
        /// <summary>Aiming needs a clear direction.</summary>
        const float LeastAim = 0.35f;
        /// <summary>A mouse that moves less is only being bumped into (pixels).</summary>
        const float LeastMouseMove = 1.5f;

        sealed class Binding
        {
            /// <summary>What hints call it, in as few letters as possible.</summary>
            public string Key = "?", Pad = "?";
            public string[] Paths = Array.Empty<string>();
        }

        static readonly Dictionary<string, Binding> bindings = new()
        {
            ["move"] = new() { Key = "WASD", Pad = "STICK" },
            ["left"] = new() { Paths = new[] { "<Keyboard>/a", "<Keyboard>/leftArrow" } },
            ["right"] = new() { Paths = new[] { "<Keyboard>/d", "<Keyboard>/rightArrow" } },
            ["up"] = new() { Paths = new[] { "<Keyboard>/w", "<Keyboard>/upArrow" } },
            ["down"] = new() { Paths = new[] { "<Keyboard>/s", "<Keyboard>/downArrow" } },
            ["sprint"] = new()
            {
                Key = "SHIFT", Pad = "RB",
                Paths = new[] { "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/rightShoulder", "<Touchscreen>/touch1/press" },
            },
            ["mouth"] = new()
            {
                Key = "SPACE", Pad = "A", Paths = new[] { "<Keyboard>/space", "<Gamepad>/buttonSouth", "<Touchscreen>/primaryTouch/press" },
            },
            ["shine"] = new()
            {
                Key = "F", Pad = "LT", Paths = new[] { "<Keyboard>/f", "<Keyboard>/l", "<Mouse>/rightButton", "<Gamepad>/leftTrigger" },
            },
            ["stay"] = new() { Key = "R", Pad = "X", Paths = new[] { "<Keyboard>/r", "<Mouse>/middleButton", "<Gamepad>/buttonWest" } },
            // Not on control: together with an arrow key that switches desktops on a Mac, which takes the keyboard away.
            ["dodge"] = new() { Key = "C", Pad = "B", Paths = new[] { "<Keyboard>/c", "<Keyboard>/k", "<Gamepad>/buttonEast" } },
            ["aim"] = new() { Key = "MOUSE", Pad = "RIGHT STICK" },
            ["spit"] = new() { Key = "CLICK", Pad = "RT", Paths = new[] { "<Mouse>/leftButton", "<Gamepad>/rightTrigger" } },
            ["browse"] = new()
            {
                Key = "Q", Pad = "LB", Paths = new[] { "<Keyboard>/tab", "<Keyboard>/q", "<Gamepad>/leftShoulder", "<Gamepad>/dpad/right" },
            },
            ["browse back"] = new() { Paths = new[] { "<Gamepad>/dpad/left" } },
            ["weapon 1"] = new() { Paths = new[] { "<Keyboard>/1" } },
            ["weapon 2"] = new() { Paths = new[] { "<Keyboard>/2" } },
            ["weapon 3"] = new() { Paths = new[] { "<Keyboard>/3" } },
            ["weapon 4"] = new() { Paths = new[] { "<Keyboard>/4" } },
            ["weapon 5"] = new() { Paths = new[] { "<Keyboard>/5" } },
            ["ram"] = new() { Key = "E", Pad = "Y", Paths = new[] { "<Keyboard>/e", "<Gamepad>/buttonNorth" } },
            ["map"] = new() { Key = "M", Pad = "SELECT", Paths = new[] { "<Keyboard>/m", "<Gamepad>/select" } },
            ["happy"] = new() { Key = "H", Pad = "R3", Paths = new[] { "<Keyboard>/h", "<Gamepad>/rightStickPress" } },
            ["zoom out"] = new() { Paths = new[] { "<Gamepad>/dpad/up" } },
            ["zoom in"] = new() { Paths = new[] { "<Gamepad>/dpad/down" } },
        };

        readonly List<GameButton> steering = new();
        readonly List<GameButton> others = new();
        readonly GameButton[] weapons = new GameButton[5];
        readonly GameButton zoomOut;
        readonly GameButton zoomIn;
        readonly KeyPair horizontal;
        readonly KeyPair vertical;

        public Controls()
        {
            horizontal = new KeyPair(Add("left", steering), Add("right", steering));
            vertical = new KeyPair(Add("down", steering), Add("up", steering));
            Sprint = Add("sprint", steering);
            Mouth = Add("mouth", others);
            Shine = Add("shine", others);
            Stay = Add("stay", others);
            Dodge = Add("dodge", others);
            Spit = Add("spit", others);
            Browse = Add("browse", others);
            BrowseBack = Add("browse back", others);
            for (int i = 0; i < weapons.Length; i++) weapons[i] = Add($"weapon {i + 1}", others);
            Ram = Add("ram", others);
            Map = Add("map", others);
            Happy = Add("happy", others);
            zoomOut = Add("zoom out", others);
            zoomIn = Add("zoom in", others);
        }

        public GameButton Sprint { get; }
        public GameButton Mouth { get; }
        public GameButton Shine { get; }
        public GameButton Stay { get; }
        public GameButton Dodge { get; }
        public GameButton Spit { get; }
        public GameButton Browse { get; }
        public GameButton BrowseBack { get; }
        /// <summary>One for each kind of weapon.</summary>
        public IReadOnlyList<GameButton> Weapons => weapons;
        public GameButton Ram { get; }
        public GameButton Map { get; }
        public GameButton Happy { get; }

        /// <summary>Where to swim, at most 1 long.</summary>
        public Vector2 Move { get; private set; }
        /// <summary>Where the right stick points, or zero.</summary>
        public Vector2 AimStick { get; private set; }
        /// <summary>Where the mouse is, in pixels. Null without a mouse, or when a gamepad is used in its place.</summary>
        public Vector2? Pointer { get; private set; }
        /// <summary>The mouse was moved or clicked right now.</summary>
        public bool IsPointing { get; private set; }
        /// <summary>Above 0 zooms in and below 0 out, one step at a time.</summary>
        public float Scroll { get; private set; }
        /// <summary>From -1 to 1: how fast to zoom out.</summary>
        public float ZoomOut { get; private set; }

        /// <summary>Whether the last thing pressed was on a gamepad.</summary>
        public static bool UsesGamepad { get; internal set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => UsesGamepad = false;

        /// <summary>What to press, for hints.</summary>
        public static string Name(string button) => UsesGamepad ? bindings[button].Pad : bindings[button].Key;

        static GameButton Add(string name, List<GameButton> group)
        {
            var button = new GameButton(bindings[name].Paths);
            group.Add(button);
            return button;
        }

        public void Dispose()
        {
            foreach (GameButton button in steering) button.Dispose();
            foreach (GameButton button in others) button.Dispose();
        }

        /// <summary>Once per frame, before anything uses them.</summary>
        public void Read()
        {
            foreach (GameButton button in steering) button.Read();
            foreach (GameButton button in others) button.Read();

            var keys = new Vector2(horizontal.Read(), vertical.Read());
            Vector2 stick = Gamepad.current is { } pad ? pad.leftStick.ReadValue() : Vector2.zero;
            float tilt = Mathf.InverseLerp(StickDrift, 1f, stick.magnitude);
            // Keys win, so that a gamepad on the table can't get in the way.
            Move = keys != Vector2.zero ? Vector2.ClampMagnitude(keys, 1f) : stick.normalized * tilt;
            if (keys == Vector2.zero && tilt > 0.5f) UsesGamepad = true;

            Scroll = Mouse.current?.scroll.y.ReadValue() ?? 0f;
            ZoomOut = (zoomOut.IsHeld ? 1f : 0f) - (zoomIn.IsHeld ? 1f : 0f);
            ReadAim();
        }

        void ReadAim()
        {
            Vector2 stick = Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
            AimStick = stick.magnitude < LeastAim ? Vector2.zero : stick.normalized;
            if (AimStick != Vector2.zero) UsesGamepad = true;
            Mouse mouse = Mouse.current;
            IsPointing = mouse != null && (mouse.delta.ReadValue().magnitude > LeastMouseMove || mouse.leftButton.isPressed);
            if (IsPointing) UsesGamepad = false;
            Pointer = mouse == null || UsesGamepad ? null : mouse.position.ReadValue();
        }

        /// <summary>
        /// Lets go of everything, for when the player isn't in control. Afterwards, directions that are still held count
        /// again at once, but everything else has to be pressed anew.
        /// </summary>
        public void Release()
        {
            foreach (GameButton button in steering) button.Forget();
            foreach (GameButton button in others) button.Mute();
            Move = Vector2.zero;
            Scroll = ZoomOut = 0f;
            AimStick = Vector2.zero;
            Pointer = null;
            IsPointing = false;
        }

        /// <summary>Lets go of everything until it is pressed anew, for when what the system says about the keys can't be trusted.</summary>
        public void Mute()
        {
            Release();
            foreach (GameButton button in steering) button.Mute();
        }

        /// <summary>Two opposite keys. The one that was pressed last wins, so that changing direction never stops halfway.</summary>
        sealed class KeyPair
        {
            readonly GameButton low;
            readonly GameButton high;
            bool isHighLatest;

            public KeyPair(GameButton low, GameButton high)
            {
                this.low = low;
                this.high = high;
            }

            public float Read()
            {
                if (low.WasPressed) isHighLatest = false;
                if (high.WasPressed) isHighLatest = true;
                if (low.IsHeld && high.IsHeld) return isHighLatest ? 1f : -1f;
                return high.IsHeld ? 1f : low.IsHeld ? -1f : 0f;
            }
        }
    }
}
