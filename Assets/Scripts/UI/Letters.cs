using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LightSnack
{
    /// <summary>How each letter is drawn. Lines go from corner to corner, and those that start with ~ are curves.</summary>
    static class Letters
    {
        const float Units = 14f;
        const int CurveSteps = 6;

        public sealed class Letter
        {
            /// <summary>In heights of a capital letter.</summary>
            public float Width;
            public List<Vector2[]> Strokes = new();
        }

        static readonly Dictionary<char, Letter> letters = new();

        public static Letter Get(char symbol) => letters.TryGetValue(symbol, out Letter letter) ? letter : letters['?'];

        static void Add(char symbol, double width, string strokes)
        {
            var letter = new Letter { Width = (float)width / Units };
            foreach (string stroke in strokes.Split(';', System.StringSplitOptions.RemoveEmptyEntries))
            {
                bool isCurve = stroke[0] == '~';
                var points = new List<Vector2>();
                foreach (string pair in stroke.TrimStart('~').Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] numbers = pair.Split(',');
                    points.Add(new Vector2(float.Parse(numbers[0], CultureInfo.InvariantCulture),
                        float.Parse(numbers[1], CultureInfo.InvariantCulture)) / Units);
                }
                letter.Strokes.Add(isCurve ? Smooth(points) : points.ToArray());
            }
            letters[symbol] = letter;
        }

        static Vector2[] Smooth(List<Vector2> points)
        {
            var line = new List<Vector2>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 a = points[Mathf.Max(i - 1, 0)], b = points[i], c = points[i + 1], d = points[Mathf.Min(i + 2, points.Count - 1)];
                for (int s = 0; s < CurveSteps; s++)
                {
                    float t = s / (float)CurveSteps;
                    line.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t)));
                }
            }
            line.Add(points[^1]);
            return line.ToArray();
        }

        static Letters()
        {
            Add(' ', 5, "");
            Add('A', 9, "0,0 4.6,14 9,0;1.6,4.6 7.6,5");
            Add('B', 8, "0.4,0 0,14;~0,13.8 5,13.6 6.6,11 5,8 0.6,7.4;~0.6,7.4 6,7.2 8,4 6,0.8 0.4,0.2");
            Add('C', 8.5, "~8.3,11.6 6,14 2.4,13 0.2,8.6 0.4,4 2.8,0.6 6,0.2 8.4,2.6");
            Add('D', 9, "0.4,0 0,14;~0,13.8 5,13 8.6,9 8.4,4.4 5,0.8 0.4,0.2");
            Add('E', 7.5, "7.4,13.7 0.2,13.9 0.4,0.2 7.6,0;0.3,7.2 6.2,7.4");
            Add('F', 7.5, "7.6,13.6 0,14 0.4,0;0.2,7.2 6,7.4");
            Add('G', 9, "~8.4,11.8 6,14 2.4,13 0.2,8.6 0.4,4 2.8,0.6 6,0.2 8.6,2.4;5,6 8.7,6.2 8.6,0.2");
            Add('H', 8.8, "0.2,14 0.4,0;8.6,14 8.5,0;0.3,7 8.5,7.3");
            Add('I', 1.6, "0.8,14 0.9,0");
            Add('J', 6.6, "~6,14 6.2,5 5,1 2.6,0 0.2,2.4");
            Add('K', 8.4, "0.2,14 0.4,0;7.6,13.8 0.5,6;2.8,8.2 8.4,0");
            Add('L', 7, "0.2,14 0.3,0.2 7,0");
            Add('M', 11, "0,0 1.2,14 5.6,4.4 10,14 11,0");
            Add('N', 9, "0.2,0 0.4,14 8.4,0.2 8.8,14");
            Add('O', 9.6, "~4.8,14 1.4,12 0.1,7 1.4,2 4.8,0 8.2,2 9.5,7 8.2,12 4.4,14");
            Add('P', 7.8, "0.4,0 0,14;~0,13.8 5.4,13.5 7.6,10.4 5.8,7 0.4,6.2");
            Add('Q', 9.8, "~4.8,14 1.4,12 0.1,7 1.4,2 4.8,0 8.2,2 9.5,7 8.2,12 4.4,14;5.8,4 9.8,-1");
            Add('R', 8.2, "0.4,0 0,14;~0,13.8 5.4,13.5 7.4,10.6 5.6,7.4 0.4,6.8;3.6,7 8.2,0");
            Add('S', 7.6, "~7.2,11.8 5,14 1.8,13.4 0.6,10.8 2.4,8 5.6,6.4 7.4,3.6 5.6,0.4 2.4,0 0,2.4");
            Add('T', 8.6, "0,13.7 8.6,14;4.4,13.8 4.2,0");
            Add('U', 8.8, "~0.2,14 0.2,5 1.6,1 4.4,0 7.2,1 8.6,5 8.6,14");
            Add('V', 9, "0,14 4.6,0 9,14");
            Add('W', 12.4, "0,14 3,0 6.2,10 9.4,0 12.4,14");
            Add('X', 8.6, "0,14 8.6,0;8.4,14 0.2,0");
            Add('Y', 8.6, "0,14 4.4,6.8 8.6,14;4.4,6.8 4.2,0");
            Add('Z', 8.4, "0.2,13.8 8.2,14 0,0.2 8.4,0");
            Add('Å', 9, "0,0 4.6,11.4 9,0;1.6,4 7.6,4.2;~4.6,15.6 3.2,14.2 4.6,12.8 6,14.2 4.6,15.6");
            Add('Ä', 9, "0,0 4.6,12 9,0;1.6,4 7.6,4.2;2.4,14.6 2.5,14.5;6.8,14.6 6.9,14.5");
            Add('Ö', 9.6, "~4.8,12 1.4,10.4 0.1,6 1.4,1.6 4.8,0 8.2,1.6 9.5,6 8.2,10.4 4.4,12;2.8,14.8 2.9,14.7;6.8,14.8 6.9,14.7");
            Add('0', 8, "~4,14 1.2,12 0.1,7 1.2,2 4,0 6.8,2 7.9,7 6.8,12 3.6,14");
            Add('1', 4, "0,11 3,14 3,0");
            Add('2', 7.8, "~0.4,11 2.4,13.8 5.6,13.6 7.2,10.6 5.4,6.4 0,0.2;0,0.2 7.8,0");
            Add('3', 7.4, "~0.4,12.4 3,14 6.2,12.6 6.2,9.4 2.8,7.4;~2.8,7.4 6.6,6.4 7.2,3 5,0.4 2,0 0,2");
            Add('4', 8.4, "5.8,0 6,14 0,4 8.4,4.4");
            Add('5', 7.6, "7,14 1.2,13.6 0.6,8;~0.6,8 4.4,8.8 7.4,6 6.8,2 3.6,0 0,1.8");
            Add('6', 7.8, "~6.6,13.4 3,11.4 0.4,6.4 1,1.8 4,0 7.2,1.8 7.4,5.4 4.6,7.8 0.8,5.6");
            Add('7', 7.8, "0,13.7 7.8,14 2.4,0");
            Add('8', 7.8, "~4,7.4 1,9.8 1.6,13 4,14 6.6,12.8 6.8,9.8 3.8,7.4 0.4,4.6 1,1 4,0 7,1.2 7.4,4.6 4,7.4");
            Add('9', 7.6, "~7,8.6 4,6.4 0.6,8.4 0.8,12.2 3.8,14 6.8,12.4 7.2,8 5.6,3 2.4,0");
            Add('.', 1.6, "0.8,0.2 0.9,0.3");
            Add(',', 1.8, "1.2,0.8 0.2,-2");
            Add('\'', 1.6, "1,14 0.6,10.8");
            Add('-', 5, "0.2,6.8 4.8,7");
            Add('+', 7, "3.5,11 3.5,3.4;0,7.2 7,7.2");
            Add('!', 1.8, "1,14 0.8,4.4;0.8,0.3 0.9,0.2");
            Add('?', 7, "~0.2,11 2,13.8 5,13.6 6.6,11 5.4,8 3.2,6.4 3.2,4.2;3.2,0.3 3.3,0.2");
            Add(':', 1.6, "0.8,2.4 0.9,2.3;0.8,9 0.9,8.9");
            Add('_', 7, "0,-1 7,-1");
            Add('/', 6, "0,-0.6 6,14.6");
            Add('(', 3.4, "~3.2,15 0.6,10.6 0.6,4 3.2,-0.8");
            Add(')', 3.4, "~0.2,15 2.8,10.6 2.8,4 0.2,-0.8");
            Add('"', 3.6, "0.6,14 0.5,11;3,14 2.8,11");
        }
    }
}
