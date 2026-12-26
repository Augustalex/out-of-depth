using System.Collections.Generic;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// Traces the edge of the rock into closed shapes for collision, one square piece of the level at a time.
    /// Marching squares over the same points that the terrain is drawn from, so what you see is what you hit.
    /// </summary>
    public static class TerrainOutline
    {
        public const int PieceSize = 32;
        const float Tolerance = 0.05f;

        /// <summary>Closed loops around the rock inside one piece. The piece's own border closes them.</summary>
        public static List<List<Vector2>> Trace(LevelMap map, int2 corner)
        {
            // Each crossing on the grid is named by its point and direction, and leads to the next one.
            var next = new Dictionary<int, int>();
            var places = new Dictionary<int, Vector2>();
            NativeArray<float> field = map.Distances;
            int stride = PieceSize + 3;

            float Value(int x, int y)
            {
                if (x < 0 || y < 0 || x > PieceSize || y > PieceSize) return 1f;
                int2 at = math.min(corner + new int2(x, y), map.Points - 1);
                return field[at.y * map.Points.x + at.x];
            }

            int Crossing(int x, int y, int alongX, int alongY)
            {
                int key = ((y + 1) * stride + x + 1) * 2 + alongY;
                if (places.ContainsKey(key)) return key;
                float a = Value(x, y), b = Value(x + alongX, y + alongY);
                bool leaves = x < 0 || y < 0 || x + alongX > PieceSize || y + alongY > PieceSize;
                // At the border of the piece the shape is cut straight off.
                float part = !leaves ? a / (a - b) : x < 0 || y < 0 ? 1f : 0f;
                places.Add(key, (Vector2)(float2)corner + new Vector2(x + alongX * part, y + alongY * part));
                return key;
            }

            for (int y = -1; y <= PieceSize; y++)
            for (int x = -1; x <= PieceSize; x++)
            {
                bool a = Value(x, y) < 0f, b = Value(x + 1, y) < 0f, c = Value(x + 1, y + 1) < 0f, d = Value(x, y + 1) < 0f;
                int solid = (a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0);
                if (solid is 0 or 15) continue;

                int Bottom() => Crossing(x, y, 1, 0);
                int Top() => Crossing(x, y + 1, 1, 0);
                int Left() => Crossing(x, y, 0, 1);
                int Right() => Crossing(x + 1, y, 0, 1);
                // Always with the rock on the left.
                switch (solid)
                {
                    case 1: next[Bottom()] = Left(); break;
                    case 2: next[Right()] = Bottom(); break;
                    case 3: next[Right()] = Left(); break;
                    case 4: next[Top()] = Right(); break;
                    case 5: next[Bottom()] = Left(); next[Top()] = Right(); break;
                    case 6: next[Top()] = Bottom(); break;
                    case 7: next[Top()] = Left(); break;
                    case 8: next[Left()] = Top(); break;
                    case 9: next[Bottom()] = Top(); break;
                    case 10: next[Right()] = Bottom(); next[Left()] = Top(); break;
                    case 11: next[Right()] = Top(); break;
                    case 12: next[Left()] = Right(); break;
                    case 13: next[Bottom()] = Right(); break;
                    case 14: next[Left()] = Bottom(); break;
                }
            }
            return Join(next, places);
        }

        static List<List<Vector2>> Join(Dictionary<int, int> next, Dictionary<int, Vector2> places)
        {
            var loops = new List<List<Vector2>>();
            var loop = new List<Vector2>();
            var keys = new List<int>(next.Keys);
            foreach (int start in keys)
            {
                loop.Clear();
                int at = start;
                while (next.Remove(at, out int following))
                {
                    if (loop.Count == 0 || Vector2.SqrMagnitude(loop[^1] - places[at]) > 1e-4f) loop.Add(places[at]);
                    at = following;
                }
                if (loop.Count < 3) continue;

                loop.Add(loop[0]);
                var simple = new List<Vector2>();
                LineUtility.Simplify(loop, Tolerance, simple);
                simple.RemoveAt(simple.Count - 1);
                if (simple.Count >= 3) loops.Add(simple);
            }
            return loops;
        }
    }
}
