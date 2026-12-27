using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>What the player uses to play.</summary>
    public enum InputKind { Keyboard, Gamepad, Touch }

    /// <summary>Every key and button in the game, and how it is held right now. <see cref="Bindings"/> says which they are.</summary>
    public sealed class Controls : IDisposable
    {
        /// <summary>A stick that doesn't quite return to the middle should not make the fish drift.</summary>
        const float StickDrift = 0.1f;
        /// <summary>Aiming needs a clear direction.</summary>
        const float LeastAim = 0.35f;
        /// <summary>A mouse that moves less is only being bumped into (pixels).</summary>
        const float LeastMouseMove = 1.5f;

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
            Dash = Add("dash", others);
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
            Bindings.Changed += Bind;
        }

        /// <summary>What the fingers do, which has to be filled in before <see cref="Read"/>.</summary>
        public TouchPresses Touch { get; } = new();

        public GameButton Sprint { get; }
        public GameButton Dash { get; }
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

        /// <summary>What was touched last.</summary>
        public static InputKind InUse { get; internal set; }
        public static bool UsesGamepad => InUse == InputKind.Gamepad;
        public static bool UsesTouch => InUse == InputKind.Touch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => InUse = Application.isMobilePlatform ? InputKind.Touch : InputKind.Keyboard;

        /// <summary>What to press, for hints. "move" is everything that it swims with, and "aim" what it points with.</summary>
        public static string Name(string act) => InUse switch
        {
            InputKind.Touch => act switch
            {
                "mouth" => "the teeth", "shine" => "the light", "stay" => "the anchor", "spit" => "the weapon", "move" => "the stick", "aim" => "the weapon",
                _ => Bindings.Title(act),
            },
            InputKind.Gamepad => act switch
            {
                "move" => Bindings.AreSticksSwapped ? "right stick" : "left stick",
                "aim" => Bindings.AreSticksSwapped ? "left stick" : "right stick",
                _ => PadName(act),
            },
            _ => act switch { "move" => KeyNames.OfSteering(), "aim" => "mouse", _ => Known(KeyNames.Of(Bindings.Key(act))) },
        };

        static string PadName(string act)
        {
            foreach (Bindings.PadButton button in Bindings.Pad)
                if (button.Act == act) return KeyNames.Of(button.Path);
            return Known("");
        }

        /// <summary>For something that the player took all keys away from.</summary>
        static string Known(string name) => name == "" ? "(no key)" : name;

        static GameButton Add(string act, List<GameButton> group)
        {
            var button = new GameButton(act);
            group.Add(button);
            return button;
        }

        void Bind()
        {
            foreach (GameButton button in steering) button.Bind();
            foreach (GameButton button in others) button.Bind();
            Mute();
        }

        public void Dispose()
        {
            Bindings.Changed -= Bind;
            foreach (GameButton button in steering) button.Dispose();
            foreach (GameButton button in others) button.Dispose();
        }

        /// <summary>Once per frame, before anything uses them.</summary>
        public void Read()
        {
            foreach (GameButton button in steering) button.Read(Touch);
            foreach (GameButton button in others) button.Read(Touch);

            var keys = new Vector2(horizontal.Read(), vertical.Read());
            Vector2 stick = ReadStick(Bindings.AreSticksSwapped);
            float tilt = Mathf.InverseLerp(StickDrift, 1f, stick.magnitude);
            // Keys win, so that a gamepad on the table can't get in the way.
            Move = keys != Vector2.zero ? Vector2.ClampMagnitude(keys, 1f) : Touch.Stick != Vector2.zero ? Touch.Stick : stick.normalized * tilt;
            if (keys == Vector2.zero && tilt > 0.5f) InUse = InputKind.Gamepad;

            Scroll = Touch.Zoom != 0f ? Touch.Zoom : Mouse.current?.scroll.y.ReadValue() ?? 0f;
            ZoomOut = (zoomOut.IsHeld ? 1f : 0f) - (zoomIn.IsHeld ? 1f : 0f);
            ReadAim();
        }

        static Vector2 ReadStick(bool isRight) => Gamepad.current is not { } pad ? Vector2.zero
            : isRight ? pad.rightStick.ReadValue() : pad.leftStick.ReadValue();

        void ReadAim()
        {
            Vector2 stick = ReadStick(!Bindings.AreSticksSwapped);
            AimStick = stick.magnitude < LeastAim ? Vector2.zero : stick.normalized;
            if (AimStick != Vector2.zero) InUse = InputKind.Gamepad;
            Mouse mouse = Mouse.current;
            // Touching a screen can move the mouse too.
            IsPointing = mouse != null && !UsesTouch && (mouse.delta.ReadValue().magnitude > LeastMouseMove || mouse.leftButton.isPressed);
            if (IsPointing) InUse = InputKind.Keyboard;
            Pointer = mouse == null || InUse != InputKind.Keyboard ? null : mouse.position.ReadValue();
            if (!UsesTouch) return;
            AimStick = Touch.Aim;
            Pointer = Touch.Pointer;
            IsPointing = Pointer.HasValue;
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
