using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace LightSnack
{
    /// <summary>What is written on keys and buttons, in as few letters as possible.</summary>
    public static class KeyNames
    {
        enum Brand { Usual, PlayStation, Switch }

        static readonly Dictionary<string, string> special = new()
        {
            ["space"] = "space", ["leftShift"] = "shift", ["rightShift"] = "shift", ["leftCtrl"] = "ctrl", ["rightCtrl"] = "ctrl",
            ["leftAlt"] = "alt", ["rightAlt"] = "alt", ["leftArrow"] = "←", ["rightArrow"] = "→", ["upArrow"] = "↑", ["downArrow"] = "↓",
            ["tab"] = "tab", ["enter"] = "enter", ["numpadEnter"] = "enter", ["escape"] = "esc", ["backspace"] = "erase", ["delete"] = "del",
            ["insert"] = "ins", ["home"] = "home", ["end"] = "end", ["pageUp"] = "pg up", ["pageDown"] = "pg dn", ["capsLock"] = "caps",
            ["leftButton"] = "click", ["rightButton"] = "right click", ["middleButton"] = "wheel click", ["forwardButton"] = "side click",
            ["backButton"] = "side click",
        };

        /// <summary>The usual names, on a PlayStation, and on a Switch.</summary>
        static readonly Dictionary<string, string[]> buttons = new()
        {
            ["leftTrigger"] = new[] { "LT", "L2", "ZL" }, ["rightTrigger"] = new[] { "RT", "R2", "ZR" },
            ["leftShoulder"] = new[] { "LB", "L1", "L" }, ["rightShoulder"] = new[] { "RB", "R1", "R" },
            ["buttonSouth"] = new[] { "A", "✕", "B" }, ["buttonEast"] = new[] { "B", "○", "A" },
            ["buttonWest"] = new[] { "X", "□", "Y" }, ["buttonNorth"] = new[] { "Y", "△", "X" },
            ["leftStickPress"] = new[] { "L3", "L3", "L3" }, ["rightStickPress"] = new[] { "R3", "R3", "R3" },
            ["select"] = new[] { "view", "share", "-" }, ["start"] = new[] { "menu", "options", "+" },
            ["dpad/up"] = new[] { "↑", "↑", "↑" }, ["dpad/down"] = new[] { "↓", "↓", "↓" },
            ["dpad/left"] = new[] { "←", "←", "←" }, ["dpad/right"] = new[] { "→", "→", "→" },
        };

        static Brand BrandInUse => Gamepad.current switch
        {
            DualShockGamepad => Brand.PlayStation,
            // Not every system has a type of its own for these.
            { } pad when pad.layout.StartsWith("Switch") || pad.description.product is { } name && name.Contains("Pro Controller") => Brand.Switch,
            _ => Brand.Usual,
        };

        static string ControlOf(string path) => path[(path.IndexOf('/') + 1)..];

        /// <summary>The name of a key, mouse button or gamepad button.</summary>
        public static string Of(string path)
        {
            if (path == "") return "";
            string control = ControlOf(path);
            if (path[1] == 'G') return buttons[control][(int)BrandInUse];
            if (special.TryGetValue(control, out string name)) return name;
            // What is printed on the key, which depends on the country.
            string printed = Keyboard.current?.TryGetChildControl(control)?.displayName;
            return !string.IsNullOrEmpty(printed) && Letters.CanWrite(printed) ? printed : control;
        }

        public static bool IsMouse(string path) => path.StartsWith("<Mouse>");

        /// <summary>The four keys that it swims with, together.</summary>
        public static string OfSteering()
        {
            string up = Of(Bindings.Key("up")), left = Of(Bindings.Key("left")), down = Of(Bindings.Key("down")), right = Of(Bindings.Key("right"));
            bool areLetters = up.Length + left.Length + down.Length + right.Length == 4;
            return areLetters ? up + left + down + right : string.Join(" ", up, left, down, right);
        }
    }
}
