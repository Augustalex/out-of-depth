using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Which keys and buttons do what. The player can change all of it, and that is remembered. Taking a key from
    /// something else gives that the old key in exchange.
    /// </summary>
    public static class Bindings
    {
        /// <summary>Everything can be on two keys.</summary>
        public const int KeySlots = 2;
        /// <summary>For a button that does nothing.</summary>
        public const string Nothing = "nothing";
        public const string SavedKeys = "controls.keys.", SavedPad = "controls.pad.", SavedSticks = "controls.pad.sticks swapped";

        /// <summary>Something that a key or button can do.</summary>
        public sealed class Act
        {
            public string Name { get; internal set; }
            /// <summary>What it is called in the menu.</summary>
            public string Title { get; internal set; }
            internal string[] DefaultKeys;
            internal string[] Keys;
        }

        /// <summary>A button on a gamepad.</summary>
        public sealed class PadButton
        {
            public string Path { get; internal set; }
            internal string DefaultAct;
            public string Act { get; internal set; }
        }

        static readonly List<Act> acts = new();
        static readonly Dictionary<string, Act> byName = new();
        static readonly List<PadButton> pad = new();

        /// <summary>Something does what something else did before.</summary>
        public static event Action Changed;

        public static IReadOnlyList<Act> Acts => acts;
        public static IReadOnlyList<PadButton> Pad => pad;
        /// <summary>Swims with the right stick and aims with the left.</summary>
        public static bool AreSticksSwapped { get; private set; }

        static Bindings()
        {
            Add("up", "up", "<Keyboard>/w", "<Keyboard>/upArrow");
            Add("left", "left", "<Keyboard>/a", "<Keyboard>/leftArrow");
            Add("down", "down", "<Keyboard>/s", "<Keyboard>/downArrow");
            Add("right", "right", "<Keyboard>/d", "<Keyboard>/rightArrow");
            Add("sprint", "sprint, tap: dash", "<Keyboard>/leftShift", "<Keyboard>/rightShift");
            Add("dash", "dash");
            // Not on control: together with an arrow key that switches desktops on a Mac, which takes the keyboard away.
            Add("dodge", "dodge", "<Keyboard>/c", "<Keyboard>/k");
            Add("mouth", "bite", "<Keyboard>/space");
            Add("spit", "spit a weapon", "<Mouse>/leftButton");
            Add("browse", "next weapon", "<Keyboard>/q", "<Keyboard>/tab");
            Add("browse back", "weapon before");
            for (int i = 1; i <= 5; i++) Add($"weapon {i}", $"weapon {i}", $"<Keyboard>/{i}");
            Add("shine", "light", "<Keyboard>/f", "<Mouse>/rightButton");
            Add("stay", "stay here", "<Keyboard>/r", "<Mouse>/middleButton");
            Add("ram", "ram together", "<Keyboard>/e");
            Add("happy", "be happy", "<Keyboard>/h");
            Add("map", "map", "<Keyboard>/m");
            Add("zoom in", "closer", "<Keyboard>/pageUp");
            Add("zoom out", "further away", "<Keyboard>/pageDown");
            Add("pause", "menu", "<Keyboard>/p");

            AddPad("leftTrigger", "shine");
            AddPad("leftShoulder", "browse");
            AddPad("leftStickPress", Nothing);
            AddPad("dpad/up", "zoom out");
            AddPad("dpad/left", "browse back");
            AddPad("dpad/right", "browse");
            AddPad("dpad/down", "zoom in");
            AddPad("select", "map");
            AddPad("rightTrigger", "spit");
            AddPad("rightShoulder", "sprint");
            AddPad("buttonNorth", "ram");
            AddPad("buttonWest", "stay");
            AddPad("buttonEast", "dodge");
            AddPad("buttonSouth", "mouth");
            AddPad("rightStickPress", "happy");
            Load();
        }

        static void Add(string name, string title, string key = "", string other = "")
        {
            var act = new Act { Name = name, Title = title, DefaultKeys = new[] { key, other }, Keys = new string[KeySlots] };
            acts.Add(act);
            byName[name] = act;
        }

        static void AddPad(string control, string act) => pad.Add(new PadButton { Path = "<Gamepad>/" + control, DefaultAct = act });

        /// <summary>Reads again what was saved.</summary>
        public static void Load()
        {
            foreach (Act act in acts)
                for (int i = 0; i < KeySlots; i++) act.Keys[i] = PlayerPrefs.GetString(SavedKeys + act.Name + i, act.DefaultKeys[i]);
            foreach (PadButton button in pad)
            {
                button.Act = PlayerPrefs.GetString(SavedPad + button.Path, button.DefaultAct);
                if (button.Act != Nothing && !byName.ContainsKey(button.Act)) button.Act = button.DefaultAct;
            }
            AreSticksSwapped = PlayerPrefs.GetInt(SavedSticks, 0) > 0;
            Changed?.Invoke();
        }

        public static string Title(string act) => byName.TryGetValue(act, out Act found) ? found.Title : act;

        // ---- Keys and mouse buttons ----

        /// <summary>The key in one of its places, or an empty text.</summary>
        public static string Key(string act, int slot) => byName[act].Keys[slot];

        /// <summary>The first key that it has, or an empty text.</summary>
        public static string Key(string act) => Key(act, 0) != "" ? Key(act, 0) : Key(act, 1);

        /// <summary>Everything that does it, on any device.</summary>
        public static string[] Paths(string act)
        {
            var paths = new List<string>();
            foreach (string key in byName[act].Keys)
                if (key != "") paths.Add(key);
            foreach (PadButton button in pad)
                if (button.Act == act) paths.Add(button.Path);
            return paths.ToArray();
        }

        /// <summary>Puts something on a key. An empty text takes its key away.</summary>
        /// <returns>What was on that key before, which has the old one now. Null if it was free.</returns>
        public static Act SetKey(string act, int slot, string path)
        {
            Act changed = byName[act], robbed = null;
            string old = changed.Keys[slot];
            if (path == old) return null;
            if (path != "")
                foreach (Act other in acts)
                    for (int i = 0; i < KeySlots; i++)
                    {
                        if (other.Keys[i] != path) continue;
                        other.Keys[i] = old;
                        if (other != changed) robbed = other;
                    }
            changed.Keys[slot] = path;
            SaveKeys();
            return robbed;
        }

        static void SaveKeys()
        {
            foreach (Act act in acts)
                for (int i = 0; i < KeySlots; i++) Save(SavedKeys + act.Name + i, act.Keys[i], act.DefaultKeys[i]);
            Changed?.Invoke();
        }

        public static void ResetKeys()
        {
            foreach (Act act in acts) act.DefaultKeys.CopyTo(act.Keys, 0);
            SaveKeys();
        }

        // ---- Gamepad ----

        /// <summary>Two buttons do what the other one did.</summary>
        public static void Swap(PadButton one, PadButton other)
        {
            (one.Act, other.Act) = (other.Act, one.Act);
            SavePad();
        }

        public static void SwapSticks()
        {
            AreSticksSwapped = !AreSticksSwapped;
            SavePad();
        }

        static void SavePad()
        {
            foreach (PadButton button in pad) Save(SavedPad + button.Path, button.Act, button.DefaultAct);
            PlayerPrefs.SetInt(SavedSticks, AreSticksSwapped ? 1 : 0);
            Changed?.Invoke();
        }

        public static void ResetPad()
        {
            foreach (PadButton button in pad) button.Act = button.DefaultAct;
            AreSticksSwapped = false;
            SavePad();
        }

        /// <summary>Only what the player has changed, so that better defaults still reach everyone else.</summary>
        static void Save(string name, string value, string usual)
        {
            if (value == usual) PlayerPrefs.DeleteKey(name);
            else PlayerPrefs.SetString(name, value);
        }
    }
}
