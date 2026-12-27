using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;
using Random = System.Random;

namespace LightSnack
{
    /// <summary>Leaves pebbles on the ground, for the player to pick up and spit.</summary>
    public static class Pebbles
    {
        const float Spacing = 0.95f;
        /// <summary>About how far apart the piles are.</summary>
        const float PileSpacing = 26f;
        /// <summary>How many of the places that would do have any. Boulders are the better source.</summary>
        const double Chance = 0.4;
        /// <summary>Room that the player needs above them.</summary>
        const float Headroom = 2.4f;

        public static void Pile(Transform parent, Vector2 place, int count)
        {
            LevelMap map = LevelMap.Current;
            for (int i = 0; i < count; i++)
            {
                Vector2 above = place + new Vector2((i - (count - 1) * 0.5f) * Spacing, 1f);
                Pickup.CreatePebble(parent, map.NearestOpen(map.FloorBelow(above) + Vector2.up * 0.45f, 0.4f));
            }
        }

        /// <summary>A few on level ground here and there, all over the level.</summary>
        public static void Scatter(Stage stage, Transform parent)
        {
            LevelMap map = stage.Map;
            var random = new Random((int)stage.Plan.Seed + 7);
            for (float x = PileSpacing * 0.5f; x < map.Size.x; x += PileSpacing)
            for (float y = PileSpacing * 0.5f; y < Mathf.Min(map.Size.y, map.Surface); y += PileSpacing)
            {
                // A few tries in each square, since most of it is rock.
                for (int i = 0; i < 6; i++)
                {
                    var place = new Vector2(x + ((float)random.NextDouble() - 0.5f) * PileSpacing, y + ((float)random.NextDouble() - 0.5f) * PileSpacing);
                    if (!map.IsOpen(place, Headroom)) continue;
                    Vector2 floor = map.FloorBelow(place);
                    if (place.y - floor.y > PileSpacing || map.AwayFromRock(floor + Vector2.up * 0.2f).y < 0.85f) continue;
                    if (!map.IsOpen(floor + Vector2.up * Headroom, Headroom * 0.8f) || IsUnderStone(stage.Plan, floor)) continue;
                    if (random.NextDouble() < Chance) Pile(parent, floor, random.Next(1, 3));
                    break;
                }
            }
        }

        /// <summary>Boulders and gates would press them into the ground.</summary>
        static bool IsUnderStone(LevelPlan plan, Vector2 place)
        {
            foreach (LevelPlan.Thing thing in plan.Things)
                if (thing.Kind is "boulder" or "gate" && Vector2.Distance(thing.Position, place) < thing.Number(0, 6f) + 4f)
                    return true;
            return false;
        }
    }
}
