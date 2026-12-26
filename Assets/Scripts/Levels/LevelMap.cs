using System;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// The shape of the level as the distance to the nearest rock: positive in the water and negative inside rock.
    /// Terrain, collision, light, path finding and the drawn map all read this one field.
    /// </summary>
    public sealed class LevelMap : IDisposable
    {
        /// <summary>Highest distance kept. Further out it doesn't matter.</summary>
        const float FarAway = 1000f;

        NativeArray<float> distance;
        NativeArray<float> sky;

        /// <summary>The level being played, or null where there is only open sea.</summary>
        public static LevelMap Current { get; private set; }

        /// <summary>Points in each direction, one world unit apart, from the origin.</summary>
        public int2 Points { get; }
        public Vector2 Size => new(Points.x - 1, Points.y - 1);
        public float Surface { get; }
        /// <summary>Red is the distance and green how much of the sky reaches the point.</summary>
        public Texture2D Texture { get; }
        internal NativeArray<float> Distances => distance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public LevelMap(LevelPlan plan)
        {
            Points = new int2((int)plan.Size.x + 1, (int)plan.Size.y + 1);
            Surface = plan.Surface;
            int count = Points.x * Points.y;
            distance = new NativeArray<float>(count, Allocator.Persistent);
            sky = new NativeArray<float>(count, Allocator.Persistent);
            var shapes = new NativeArray<LevelPlan.Shape>(plan.Shapes.Count, Allocator.TempJob);
            for (int i = 0; i < shapes.Length; i++) shapes[i] = plan.Shapes[i];

            var carved = new NativeArray<float>(count, Allocator.TempJob);
            new CarveJob
            {
                Shapes = shapes, Points = Points, Roughness = plan.Roughness,
                Shift = new float2(plan.Seed * 37.7f, plan.Seed * 91.3f), Field = carved,
            }.Schedule(count, 512).Complete();
            new DistanceJob { Points = Points, Carved = carved, Distance = distance }.Run();
            new SkyJob { Points = Points, Surface = Surface, Distance = distance, Sky = sky }.Run();
            shapes.Dispose();
            carved.Dispose();

            Texture = new Texture2D(Points.x, Points.y, TextureFormat.RGHalf, false, true)
            {
                name = "Level Shape", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
            };
            NativeArray<half2> pixels = Texture.GetPixelData<half2>(0);
            for (int i = 0; i < count; i++) pixels[i] = new half2((half)distance[i], (half)sky[i]);
            Texture.Apply(false, false);
            Current = this;
        }

        public void Dispose()
        {
            if (Current == this) Current = null;
            distance.Dispose();
            sky.Dispose();
            if (Application.isPlaying) UnityEngine.Object.Destroy(Texture);
            else UnityEngine.Object.DestroyImmediate(Texture);
        }

        /// <summary>Distance to the nearest rock. Negative inside it.</summary>
        public float Distance(Vector2 position) => Sample(distance, Points, position);

        /// <summary>How much daylight comes down to a place, from 0 to 1.</summary>
        public float Sky(Vector2 position) => Sample(sky, Points, position);

        /// <summary>Points away from the nearest rock.</summary>
        public Vector2 AwayFromRock(Vector2 position) => math.normalizesafe(Gradient(distance, Points, position));

        public bool IsOpen(Vector2 position, float room) =>
            position.y < Surface - room && Distance(position) >= room;

        /// <summary>True when nothing solid is between two places.</summary>
        public bool CanSee(Vector2 from, Vector2 to, float room = 0.2f)
        {
            Vector2 path = to - from;
            float length = path.magnitude;
            if (length < 0.01f) return true;
            Vector2 direction = path / length;
            for (float travelled = 0f; travelled < length;)
            {
                float free = Distance(from + direction * travelled) - room;
                if (free < 0f) return false;
                travelled += Mathf.Max(free, 0.4f);
            }
            return true;
        }

        /// <summary>The ground straight below a place in the water.</summary>
        public Vector2 FloorBelow(Vector2 position)
        {
            while (Distance(position) < 0f && position.y < Points.y) position.y += 0.5f;
            while (position.y > 0f)
            {
                float free = Distance(position);
                if (free < 0.02f) break;
                position.y -= Mathf.Max(free * 0.7f, 0.02f);
            }
            return position;
        }

        /// <summary>The rock straight above a place in the water, or null when there is only the surface.</summary>
        public Vector2? RoofAbove(Vector2 position)
        {
            while (position.y < Mathf.Min(Surface, Points.y - 1))
            {
                float free = Distance(position);
                if (free < 0.02f) return position;
                position.y += Mathf.Max(free * 0.7f, 0.02f);
            }
            return null;
        }

        /// <summary>The closest place with room around it.</summary>
        public Vector2 NearestOpen(Vector2 position, float room)
        {
            for (int i = 0; i < 60 && !IsOpen(position, room); i++)
            {
                Vector2 away = AwayFromRock(position);
                if (away == Vector2.zero) away = Vector2.up;
                if (position.y > Surface - room) away = Vector2.down;
                position += away * 0.5f;
            }
            return position;
        }

        /// <summary>Opens a round hole in the rock.</summary>
        public void Carve(Vector2 centre, float radius)
        {
            int2 from = math.max((int2)math.floor((float2)centre - radius - 6f), 4);
            int2 to = math.min((int2)math.ceil((float2)centre + radius + 6f), Points - 5);
            using var carved = new NativeArray<float>(distance, Allocator.TempJob);
            for (int y = from.y; y <= to.y; y++)
            for (int x = from.x; x <= to.x; x++)
            {
                int at = y * Points.x + x;
                float ragged = noise.snoise(new float2(x, y) * 0.35f) * 0.8f;
                carved.AsSpan()[at] = math.max(distance[at], radius + ragged - math.distance(new float2(x, y), centre));
            }
            // The hole and what it opens into are one now, so everything near them is further from the rock.
            new DistanceJob { Points = Points, Carved = carved, Distance = distance }.Run();
            NativeArray<half2> pixels = Texture.GetPixelData<half2>(0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new half2((half)distance[i], (half)sky[i]);
            Texture.Apply(false, false);
        }

        internal static float Sample(in NativeArray<float> field, int2 points, float2 position)
        {
            position = math.clamp(position, 0f, (float2)points - 1.001f);
            int2 cell = (int2)position;
            float2 part = position - cell;
            int i = cell.y * points.x + cell.x;
            return math.lerp(math.lerp(field[i], field[i + 1], part.x),
                math.lerp(field[i + points.x], field[i + points.x + 1], part.x), part.y);
        }

        internal static float2 Gradient(in NativeArray<float> field, int2 points, float2 position) => new(
            Sample(field, points, position + new float2(0.75f, 0f)) - Sample(field, points, position - new float2(0.75f, 0f)),
            Sample(field, points, position + new float2(0f, 0.75f)) - Sample(field, points, position - new float2(0f, 0.75f)));

        /// <summary>Unites the open shapes, puts back the rocks, and roughens the result. Positive is open water.</summary>
        [BurstCompile]
        struct CarveJob : IJobParallelFor
        {
            const float Blend = 7f;

            [ReadOnly] public NativeArray<LevelPlan.Shape> Shapes;
            public int2 Points;
            public float Roughness;
            public float2 Shift;
            [WriteOnly] public NativeArray<float> Field;

            public void Execute(int index)
            {
                var position = new float2(index % Points.x, index / Points.x);
                float2 noisy = position + Shift;
                // Bends the shapes a little, so that no tunnel is straight.
                float2 warped = position + Roughness * 3.5f * new float2(
                    noise.snoise(noisy * 0.028f), noise.snoise(noisy * 0.028f + 71.3f));

                float open = -40f;
                foreach (LevelPlan.Shape shape in Shapes)
                    if (shape.Kind is LevelPlan.ShapeKind.Room or LevelPlan.ShapeKind.Box or LevelPlan.ShapeKind.Tunnel)
                        open = SmoothMax(open, Inside(shape, warped));
                foreach (LevelPlan.Shape shape in Shapes)
                    if (shape.Kind is LevelPlan.ShapeKind.Rock or LevelPlan.ShapeKind.Wall)
                        open = -SmoothMax(-open, Inside(shape, warped));

                float crags = noise.snoise(noisy * 0.075f) * 1.5f + noise.snoise(noisy * 0.17f + 19f) * 0.75f
                    + noise.snoise(noisy * 0.41f + 43f) * 0.3f;
                // Ledges: rock breaks along layers that lean slightly.
                float layers = math.abs(math.frac((noisy.y + noisy.x * 0.12f) * 0.105f) - 0.5f) * 2f - 0.5f;
                open += Roughness * (crags + layers * 1.1f);

                float edge = math.cmin(math.min(position, (float2)Points - 1f - position)) - 3f;
                // The top may be open sea, but the sides and the bottom are always rock.
                if (position.y > Points.y * 0.5f) edge = math.min(position.x, Points.x - 1f - position.x) - 3f;
                Field[index] = math.min(open, edge);
            }

            static float SmoothMax(float a, float b)
            {
                float mix = math.saturate(0.5f + 0.5f * (a - b) / Blend);
                return math.lerp(b, a, mix) + Blend * mix * (1f - mix);
            }

            static float Inside(in LevelPlan.Shape shape, float2 position)
            {
                switch (shape.Kind)
                {
                    case LevelPlan.ShapeKind.Box:
                    {
                        float2 outside = math.abs(position - (float2)shape.A) - (float2)shape.B;
                        return -(math.length(math.max(outside, 0f)) + math.min(math.cmax(outside), 0f));
                    }
                    case LevelPlan.ShapeKind.Tunnel:
                    case LevelPlan.ShapeKind.Wall:
                    {
                        float2 path = shape.B - shape.A;
                        float2 offset = position - (float2)shape.A;
                        float along = math.saturate(math.dot(offset, path) / math.max(math.lengthsq(path), 0.01f));
                        return shape.Radius - math.length(offset - path * along);
                    }
                    default:
                    {
                        float2 radii = shape.B;
                        float2 offset = position - (float2)shape.A;
                        float scaled = math.length(offset / radii);
                        float slope = math.length(offset / (radii * radii));
                        return scaled < 0.01f ? math.cmin(radii) : scaled * (1f - scaled) / math.max(slope, 0.0001f);
                    }
                }
            }
        }

        /// <summary>Turns the carved field into true distances, by sweeping outwards from where it is zero.</summary>
        [BurstCompile]
        struct DistanceJob : IJob
        {
            public int2 Points;
            [ReadOnly] public NativeArray<float> Carved;
            public NativeArray<float> Distance;

            public void Execute()
            {
                for (int y = 0; y < Points.y; y++)
                for (int x = 0; x < Points.x; x++)
                    Distance[y * Points.x + x] = NearEdge(x, y);

                for (int round = 0; round < 2; round++)
                {
                    Sweep(1, 1);
                    Sweep(-1, 1);
                    Sweep(-1, -1);
                    Sweep(1, -1);
                }
                for (int i = 0; i < Distance.Length; i++)
                    if (Carved[i] < 0f) Distance[i] = -Distance[i];
            }

            float NearEdge(int x, int y)
            {
                float here = Carved[y * Points.x + x];
                float across = math.min(Crossing(here, x - 1, y), Crossing(here, x + 1, y));
                float up = math.min(Crossing(here, x, y - 1), Crossing(here, x, y + 1));
                if (across > 1f) return up > 1f ? FarAway : up;
                return up > 1f ? across : across * up / math.max(math.sqrt(across * across + up * up), 1e-5f);
            }

            float Crossing(float here, int x, int y)
            {
                if (x < 0 || y < 0 || x >= Points.x || y >= Points.y) return FarAway;
                float there = Carved[y * Points.x + x];
                return here < 0f == there < 0f ? FarAway : here / (here - there);
            }

            void Sweep(int stepX, int stepY)
            {
                for (int j = 0; j < Points.y; j++)
                for (int i = 0; i < Points.x; i++)
                {
                    int x = stepX > 0 ? i : Points.x - 1 - i;
                    int y = stepY > 0 ? j : Points.y - 1 - j;
                    int at = y * Points.x + x;
                    float a = math.min(x > 0 ? Distance[at - 1] : FarAway, x < Points.x - 1 ? Distance[at + 1] : FarAway);
                    float b = math.min(y > 0 ? Distance[at - Points.x] : FarAway,
                        y < Points.y - 1 ? Distance[at + Points.x] : FarAway);
                    float apart = a - b;
                    float reached = math.abs(apart) >= 1f
                        ? math.min(a, b) + 1f
                        : (a + b + math.sqrt(2f - apart * apart)) * 0.5f;
                    Distance[at] = math.min(Distance[at], reached);
                }
            }
        }

        /// <summary>Lets daylight fall from the top along the slant of the sun, spreading a little on its way.</summary>
        [BurstCompile]
        struct SkyJob : IJob
        {
            const float Slant = 0.38f;

            public int2 Points;
            public float Surface;
            [ReadOnly] public NativeArray<float> Distance;
            public NativeArray<float> Sky;

            public void Execute()
            {
                for (int y = Points.y - 1; y >= 0; y--)
                for (int x = 0; x < Points.x; x++)
                {
                    int at = y * Points.x + x;
                    // A roof of rock above the level lets nothing through.
                    float above = y == Points.y - 1 ? (Surface <= Points.y ? 1f : 0f)
                        : 0.6f * Above(x + Slant, y + 1) + 0.2f * Above(x + Slant - 1f, y + 1) + 0.2f * Above(x + Slant + 1f, y + 1);
                    Sky[at] = above * math.saturate(Distance[at] * 0.8f + 0.6f);
                }
            }

            float Above(float x, int y)
            {
                x = math.clamp(x, 0f, Points.x - 1.001f);
                int left = (int)x;
                int at = y * Points.x + left;
                return math.lerp(Sky[at], Sky[at + 1], x - left);
            }
        }
    }
}
