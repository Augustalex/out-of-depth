using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>A line through the water that the player swims along by itself.</summary>
    public sealed class Route
    {
        /// <summary>Aims at a place this far ahead, which rounds the corners.</summary>
        const float LookAhead = 7f;

        readonly List<Vector2> points = new();
        readonly List<float> lengths = new() { 0f };
        float ahead;

        public Route(params Vector2[] through)
        {
            foreach (Vector2 point in through) Add(point);
        }

        /// <summary>A line of the level's plan that is made of places.</summary>
        public static Route Of(LevelPlan.Thing thing)
        {
            var route = new Route(thing.Position);
            for (int i = 0; i + 1 < thing.Words.Length; i += 2) route.Add(new Vector2(thing.Number(i, 0f), thing.Number(i + 1, 0f)));
            return route;
        }

        public IReadOnlyList<Vector2> Points => points;
        public float Length => lengths[^1];
        /// <summary>How far along the player has come, from 0 to 1.</summary>
        public float Progress => Mathf.Clamp01((ahead - LookAhead) / Mathf.Max(Length - LookAhead, 0.1f));

        void Add(Vector2 point)
        {
            if (points.Count > 0) lengths.Add(Length + Vector2.Distance(points[^1], point));
            points.Add(point);
        }

        public Vector2 At(float distance)
        {
            for (int i = 1; i < points.Count; i++)
                if (distance <= lengths[i])
                    return Vector2.Lerp(points[i - 1], points[i], Mathf.InverseLerp(lengths[i - 1], lengths[i], distance));
            return points[^1];
        }

        /// <summary>Which way to swim from here. Call every frame.</summary>
        public Vector2 Steer(Vector2 from)
        {
            while (ahead < Length && Vector2.Distance(At(ahead), from) < LookAhead) ahead += 0.25f;
            return (At(ahead) - from).normalized;
        }
    }
}
