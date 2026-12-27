using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// A level as written in Assets/Levels/*.txt: open water carved out of rock, and what lives where. The format is
    /// described in Assets/Levels/README.md.
    /// </summary>
    public sealed class LevelPlan
    {
        public enum ShapeKind { Room, Box, Tunnel, Rock, Wall }

        public struct Shape
        {
            public ShapeKind Kind;
            /// <summary>Centre, or the start of a tunnel.</summary>
            public Vector2 A;
            /// <summary>Half the size, or the end of a tunnel.</summary>
            public Vector2 B;
            /// <summary>Half the width of a tunnel.</summary>
            public float Radius;
        }

        /// <summary>Something in the level: a word for what it is, where it is, and further words about it.</summary>
        public readonly struct Thing
        {
            public readonly string Kind;
            public readonly Vector2 Position;
            public readonly string[] Words;

            public Thing(string kind, Vector2 position, string[] words)
            {
                Kind = kind;
                Position = position;
                Words = words;
            }

            public string Word(int index, string otherwise = "") => index < Words.Length ? Words[index] : otherwise;

            public float Number(int index, float otherwise) => index < Words.Length ? Parse(Words[index]) : otherwise;
        }

        public string Name { get; private set; } = "";
        public string Subtitle { get; private set; } = "";
        public Vector2 Size { get; private set; } = new(400f, 200f);
        /// <summary>Height of the water's surface. Levels deep down have it far above their roof.</summary>
        public float Surface { get; private set; } = 400f;
        public float SunBrightness { get; private set; } = 1f;
        /// <summary>The sky above it: 0 at dawn, 0.5 at dusk and 1 at night.</summary>
        public float Night { get; private set; }
        public Color Water { get; private set; } = new(0.35f, 0.75f, 0.9f);
        public Color Rock { get; private set; } = new(0.36f, 0.62f, 0.55f);
        public float Roughness { get; private set; } = 1f;
        public uint Seed { get; private set; } = 1;
        public string Music { get; private set; } = "";
        /// <summary>What grows here.</summary>
        public string[] Flora { get; private set; } = Array.Empty<string>();
        public IReadOnlyList<Shape> Shapes => shapes;
        public IReadOnlyList<Thing> Things => things;

        readonly List<Shape> shapes = new();
        readonly List<Thing> things = new();

        public static LevelPlan Read(string text)
        {
            var plan = new LevelPlan();
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int comment = line.IndexOf('#');
                if (comment >= 0) line = line[..comment];
                string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                try
                {
                    plan.ReadLine(words);
                }
                catch (Exception problem) when (problem is FormatException or IndexOutOfRangeException)
                {
                    throw new FormatException($"Line {i + 1} of the level is wrong: {lines[i]}", problem);
                }
            }
            plan.shapes.AddRange(Interiors.Furnish(plan));
            return plan;
        }

        /// <summary>Other music from now on.</summary>
        public void UseMusic(string piece) => Music = piece;

        public Thing Find(string kind)
        {
            foreach (Thing thing in things)
                if (thing.Kind == kind)
                    return thing;
            throw new KeyNotFoundException($"The level {Name} has no {kind}");
        }

        public bool TryFind(string kind, out Thing found)
        {
            found = default;
            foreach (Thing thing in things)
            {
                if (thing.Kind != kind) continue;
                found = thing;
                return true;
            }
            return false;
        }

        void ReadLine(string[] words)
        {
            float Number(int index) => Parse(words[index]);
            Vector2 Point(int index) => new(Number(index), Number(index + 1));

            switch (words[0])
            {
                case "name": Name = string.Join(" ", words, 1, words.Length - 1); break;
                case "subtitle": Subtitle = string.Join(" ", words, 1, words.Length - 1); break;
                case "size": Size = Point(1); break;
                case "surface": Surface = Number(1); break;
                case "sun": SunBrightness = Number(1); break;
                case "night": Night = Number(1); break;
                case "water": Water = new Color(Number(1), Number(2), Number(3)); break;
                case "stone": Rock = new Color(Number(1), Number(2), Number(3)); break;
                case "roughness": Roughness = Number(1); break;
                case "seed": Seed = (uint)Number(1); break;
                case "flora": Flora = words[1..]; break;
                case "music": Music = words[1]; break;
                case "room": Add(ShapeKind.Room, Point(1), Point(3), 0f); break;
                case "rock": Add(ShapeKind.Rock, Point(1), Point(3), 0f); break;
                case "box": Add(ShapeKind.Box, (Point(1) + Point(3)) * 0.5f, (Point(3) - Point(1)) * 0.5f, 0f); break;
                case "tunnel":
                case "wall":
                    ShapeKind kind = words[0] == "wall" ? ShapeKind.Wall : ShapeKind.Tunnel;
                    for (int i = 2; i + 3 < words.Length; i += 2) Add(kind, Point(i), Point(i + 2), Number(1) * 0.5f);
                    break;
                case "crack":
                    // Closed until something blows it open.
                    Add(ShapeKind.Rock, Point(1), Vector2.one * Number(3), 0f);
                    goto default;
                default:
                    things.Add(new Thing(words[0], Point(1), words.Length > 3 ? words[3..] : Array.Empty<string>()));
                    break;
            }
        }

        void Add(ShapeKind kind, Vector2 a, Vector2 b, float radius) =>
            shapes.Add(new Shape { Kind = kind, A = a, B = b, Radius = radius });

        static float Parse(string word) => float.Parse(word, CultureInfo.InvariantCulture);
    }
}
