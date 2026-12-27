using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Where the buttons on a touch screen are, and what they and the gestures do. The player can change all of it, and
    /// that is remembered.
    /// </summary>
    public static class TouchLayout
    {
        public const string Saved = "controls.touch.";
        static readonly float[] scales = { 0.85f, 1f, 1.2f };

        /// <summary>A button. Its place is measured from the corner by the thumb, which is on the other side for left hands.</summary>
        public sealed class Spot
        {
            public string Name { get; internal set; }
            public string Act { get; internal set; }
            public Vector2 Place { get; internal set; }
            /// <summary>Hangs from the top of the screen instead of standing on the bottom.</summary>
            public bool IsAtTop { get; internal set; }
            public float Size { get; internal set; }
            internal string DefaultAct, ActBefore;
            internal Vector2 DefaultPlace;
            internal bool IsDefaultAtTop;
        }

        /// <summary>Something else that a finger can do.</summary>
        public sealed class Gesture
        {
            public string Name { get; internal set; }
            public string Title { get; internal set; }
            public string Act { get; internal set; }
            /// <summary>What it can be set to. The first is the usual one.</summary>
            public string[] Choices { get; internal set; }
        }

        /// <summary>What a button can be set to do.</summary>
        public static readonly string[] ButtonActs =
        {
            "mouth", "shine", "spit", "dodge", "stay", "browse", "ram", "map", "dash", "sprint", "happy",
        };

        static readonly List<Spot> spots = new();
        /// <summary>The button that was changed last.</summary>
        static Spot changing;
        static readonly List<Gesture> gestures = new();

        public static IReadOnlyList<Spot> Spots => spots;
        public static IReadOnlyList<Gesture> Gestures => gestures;
        /// <summary>Everything is mirrored.</summary>
        public static bool IsLeftHanded { get; private set; }
        /// <summary>0 is small, 1 normal and 2 big.</summary>
        public static int Size { get; private set; }
        public static float Scale => scales[Size];

        public static event Action Changed;

        static TouchLayout()
        {
            // Around the right thumb, the most important ones closest to it.
            Add("thumb", "mouth", 148f, 142f, 178f);
            Add("beside", "shine", 342f, 104f, 130f);
            Add("between", "spit", 302f, 268f, 130f);
            Add("above", "dodge", 134f, 326f, 124f);
            Add("far beside", "stay", 498f, 92f, 100f);
            Add("far between", "browse", 432f, 322f, 86f);
            Add("far above", "ram", 262f, 420f, 120f);
            Add("corner", "map", 176f, 70f, 92f, isAtTop: true);

            AddGesture("push", "push the stick far", "sprint", Bindings.Nothing);
            AddGesture("flick", "flick the stick", "dash", "dodge", Bindings.Nothing);
            AddGesture("water", "touch the water", "spit", "mouth", Bindings.Nothing);
            AddGesture("self", "touch your fish", "happy", "dodge", Bindings.Nothing);
            Load();
        }

        static void Add(string name, string act, float x, float y, float size, bool isAtTop = false) => spots.Add(new Spot
        {
            Name = name, DefaultAct = act, DefaultPlace = new Vector2(x, y), IsDefaultAtTop = isAtTop, Size = size,
        });

        static void AddGesture(string name, string title, params string[] choices) =>
            gestures.Add(new Gesture { Name = name, Title = title, Choices = choices });

        /// <summary>Reads again what was saved.</summary>
        public static void Load()
        {
            changing = null;
            foreach (Spot spot in spots) Load(spot);
            foreach (Gesture gesture in gestures)
            {
                gesture.Act = PlayerPrefs.GetString(Saved + gesture.Name, gesture.Choices[0]);
                if (Array.IndexOf(gesture.Choices, gesture.Act) < 0) gesture.Act = gesture.Choices[0];
            }
            IsLeftHanded = PlayerPrefs.GetInt(Saved + "left handed", 0) > 0;
            Size = Mathf.Clamp(PlayerPrefs.GetInt(Saved + "size", 1), 0, scales.Length - 1);
            Changed?.Invoke();
        }

        static void Load(Spot spot)
        {
            spot.Act = spot.DefaultAct;
            spot.Place = spot.DefaultPlace;
            spot.IsAtTop = spot.IsDefaultAtTop;
            string[] parts = PlayerPrefs.GetString(Saved + spot.Name, "").Split('|');
            if (parts.Length != 4 || Array.IndexOf(ButtonActs, parts[0]) < 0) return;
            spot.Act = parts[0];
            spot.Place = new Vector2(float.Parse(parts[1], CultureInfo.InvariantCulture), float.Parse(parts[2], CultureInfo.InvariantCulture));
            spot.IsAtTop = parts[3] == "top";
        }

        static void Save(Spot spot)
        {
            string place = $"{spot.Place.x.ToString("0", CultureInfo.InvariantCulture)}|{spot.Place.y.ToString("0", CultureInfo.InvariantCulture)}";
            PlayerPrefs.SetString(Saved + spot.Name, $"{spot.Act}|{place}|{(spot.IsAtTop ? "top" : "bottom")}");
        }

        public static string ActOf(string gesture) => gestures.Find(one => one.Name == gesture).Act;

        public static void Move(Spot spot, Vector2 place, bool isAtTop)
        {
            spot.Place = place;
            spot.IsAtTop = isAtTop;
            Save(spot);
            Changed?.Invoke();
        }

        /// <summary>
        /// The next thing that a button could do. If another button does that, it gets the old one, but only for as long as
        /// this one keeps it.
        /// </summary>
        public static void Change(Spot spot, int step)
        {
            if (changing != spot)
            {
                changing = spot;
                foreach (Spot one in spots) one.ActBefore = one.Act;
            }
            int at = Array.IndexOf(ButtonActs, spot.Act);
            string next = ButtonActs[(at + step + ButtonActs.Length) % ButtonActs.Length];
            foreach (Spot one in spots)
            {
                one.Act = one == spot ? next : one.ActBefore == next ? spot.ActBefore : one.ActBefore;
                Save(one);
            }
            Changed?.Invoke();
        }

        public static void Change(Gesture gesture, int step)
        {
            int count = gesture.Choices.Length;
            gesture.Act = gesture.Choices[(Array.IndexOf(gesture.Choices, gesture.Act) + step + count) % count];
            PlayerPrefs.SetString(Saved + gesture.Name, gesture.Act);
            Changed?.Invoke();
        }

        public static void SetLeftHanded(bool isLeft)
        {
            IsLeftHanded = isLeft;
            PlayerPrefs.SetInt(Saved + "left handed", isLeft ? 1 : 0);
            Changed?.Invoke();
        }

        public static void SetSize(int size)
        {
            Size = Mathf.Clamp(size, 0, scales.Length - 1);
            PlayerPrefs.SetInt(Saved + "size", Size);
            Changed?.Invoke();
        }

        public static void Reset()
        {
            foreach (Spot spot in spots) PlayerPrefs.DeleteKey(Saved + spot.Name);
            foreach (Gesture gesture in gestures) PlayerPrefs.DeleteKey(Saved + gesture.Name);
            PlayerPrefs.DeleteKey(Saved + "left handed");
            PlayerPrefs.DeleteKey(Saved + "size");
            Load();
        }
    }
}
