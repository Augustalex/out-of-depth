using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// Breaks up big rooms with ledges, pillars that grow from the floor and the roof, and rocks in between, so that
    /// there is always something to swim around and to hide behind. The same level always gets the same rocks.
    /// </summary>
    static class Interiors
    {
        const float SmallestRoom = 24f;
        /// <summary>Kept free around everything that is placed by hand.</summary>
        const float FreeSpace = 9f;
        const float FreeWater = 10f;

        public static List<LevelPlan.Shape> Furnish(LevelPlan plan)
        {
            var added = new List<LevelPlan.Shape>();
            var random = new System.Random((int)plan.Seed * 7919);
            float Between(float low, float high) => low + (high - low) * (float)random.NextDouble();

            foreach (LevelPlan.Shape room in plan.Shapes)
            {
                if (room.Kind != LevelPlan.ShapeKind.Room || room.B.x < SmallestRoom || IsArena(plan, room)) continue;
                int count = Mathf.RoundToInt(room.B.x * room.B.y / 150f);
                for (int tries = 0; tries < count * 12 && count > 0; tries++)
                {
                    LevelPlan.Shape rock = Invent(room, random.Next(4), Between);
                    if (!Fits(plan, added, rock)) continue;
                    added.Add(rock);
                    count--;
                }
            }
            return added;
        }

        static LevelPlan.Shape Invent(in LevelPlan.Shape room, int kind, System.Func<float, float, float> between)
        {
            float across = between(-0.8f, 0.8f);
            float x = room.A.x + across * room.B.x;
            float height = room.B.y * Mathf.Sqrt(1f - across * across);
            float floor = room.A.y - height, roof = room.A.y + height;
            switch (kind)
            {
                case 0: // A pillar from the floor.
                    return Wall(new Vector2(x, floor - 4f), new Vector2(x + between(-5f, 5f), floor + height * between(0.5f, 1.05f)), between(2f, 3.6f));
                case 1: // One that hangs from the roof.
                    return Wall(new Vector2(x, roof + 4f), new Vector2(x + between(-5f, 5f), roof - height * between(0.4f, 0.95f)), between(1.6f, 3f));
                case 2: // A ledge.
                    float level = between(floor * 0.7f + roof * 0.3f, roof * 0.65f + floor * 0.35f);
                    return Wall(new Vector2(x, level), new Vector2(x + between(9f, 17f), level + between(-4f, 4f)), between(1.4f, 2.4f));
                default: // A loose rock.
                    return new LevelPlan.Shape
                    {
                        Kind = LevelPlan.ShapeKind.Rock, A = new Vector2(x, between(floor * 0.7f + roof * 0.3f, roof * 0.7f + floor * 0.3f)),
                        B = new Vector2(between(3.5f, 9f), between(2.5f, 5f)),
                    };
            }
        }

        static LevelPlan.Shape Wall(Vector2 from, Vector2 to, float radius) =>
            new() { Kind = LevelPlan.ShapeKind.Wall, A = from, B = to, Radius = radius };

        /// <summary>Bosses need room to move.</summary>
        static bool IsArena(LevelPlan plan, in LevelPlan.Shape room)
        {
            foreach (LevelPlan.Thing thing in plan.Things)
                if (thing.Kind == "boss" && Mathf.Abs(thing.Position.x - room.A.x) < room.B.x && Mathf.Abs(thing.Position.y - room.A.y) < room.B.y + 6f)
                    return true;
            return false;
        }

        static bool Fits(LevelPlan plan, List<LevelPlan.Shape> added, in LevelPlan.Shape rock)
        {
            foreach (LevelPlan.Thing thing in plan.Things)
                if (thing.Kind is not ("hint" or "shoal" or "raiders") && DistanceTo(rock, thing.Position) < FreeSpace)
                    return false;
            foreach (LevelPlan.Shape shape in plan.Shapes)
            {
                // Keeps the ends of the tunnels open.
                if (shape.Kind == LevelPlan.ShapeKind.Tunnel
                    && (DistanceTo(rock, shape.A) < shape.Radius + FreeWater || DistanceTo(rock, shape.B) < shape.Radius + FreeWater))
                    return false;
                if (shape.Kind is LevelPlan.ShapeKind.Rock or LevelPlan.ShapeKind.Wall && AreClose(rock, shape)) return false;
            }
            foreach (LevelPlan.Shape other in added)
                if (AreClose(rock, other))
                    return false;
            return true;
        }

        static bool AreClose(in LevelPlan.Shape a, in LevelPlan.Shape b)
        {
            const int Steps = 5;
            Vector2 end = b.Kind == LevelPlan.ShapeKind.Rock ? b.A : b.B;
            float thickness = b.Kind == LevelPlan.ShapeKind.Rock ? Mathf.Max(b.B.x, b.B.y) : b.Radius;
            for (int i = 0; i <= Steps; i++)
                if (DistanceTo(a, Vector2.Lerp(b.A, end, i / (float)Steps)) < thickness + FreeWater)
                    return true;
            return false;
        }

        static float DistanceTo(in LevelPlan.Shape rock, Vector2 point)
        {
            if (rock.Kind == LevelPlan.ShapeKind.Rock) return Vector2.Distance(rock.A, point) - Mathf.Max(rock.B.x, rock.B.y);
            Vector2 path = rock.B - rock.A;
            float along = Mathf.Clamp01(Vector2.Dot(point - rock.A, path) / Mathf.Max(path.sqrMagnitude, 0.01f));
            return Vector2.Distance(rock.A + path * along, point) - rock.Radius;
        }
    }
}
