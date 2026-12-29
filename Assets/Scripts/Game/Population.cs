using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Puts everything that a level's plan mentions in its place.</summary>
    public static class Population
    {
        const float Scatter = 1.6f;

        public static void Create(LevelPlan plan, Transform parent)
        {
            foreach (LevelPlan.Thing thing in plan.Things)
            {
                Vector2 place = thing.Position;
                switch (thing.Kind)
                {
                    case "shoal": Shoal.Create(parent, place, thing.Word(0), (int)thing.Number(1, 5f), thing.Number(2, 10f)); break;
                    case "reef": Reef.Create(parent, place, thing.Word(0), (int)thing.Number(1, 5f)); break;
                    case "raiders":
                        for (int i = 0; i < (int)thing.Number(1, 2f); i++)
                            ColonyFish.Spawn(thing.Word(0), place + Random.insideUnitCircle * 4f, Life.Raiding, place, thing.Number(2, 6f), parent);
                        break;
                    case "camp": Camp.Create(parent, place, thing.Word(0), (int)thing.Number(1, 5f)); break;
                    case "big": DeepHunter.Create(parent, place); break;
                    case "berries": BerryPatch.Create(parent, place, (int)thing.Number(0, 2f)); break;
                    case "food": Provisions.Create(parent, OnFloor(place), thing.Word(0)); break;
                    case "pebbles": Pebbles.Pile(parent, LevelMap.Current.FloorBelow(place), (int)thing.Number(0, 3f)); break;
                    case "item":
                        int count = (int)thing.Number(1, 1f);
                        for (int i = 0; i < count; i++)
                            Pickup.Create(parent, OnFloor(place + Vector2.right * ((i - (count - 1) * 0.5f) * Scatter)), thing.Word(0));
                        break;
                    case "crack": CrackedWall.Create(parent, place, thing.Number(0, 6f)); break;
                    case "boulder": Boulder.Create(parent, place, thing.Number(0, 6f), (int)thing.Number(1, 6f)); break;
                    case "gate": Gate.Create(parent, place, thing.Number(0, 6f)); break;
                    case "boss": Boss.Create(parent, place, thing.Word(0)); break;
                    case "grate": Grate.Create(parent, place, thing.Number(0, 0f), thing.Number(1, 11f)); break;
                    case "exit": WayOut.Create(parent, new Vector2(thing.Number(0, place.x), thing.Number(1, place.y)), DeepGame.Current.LightOutside); break;
                    case "cage": Cage.Create(parent, place, (int)thing.Number(0, 0f)); break;
                }
            }
        }

        static Vector2 OnFloor(Vector2 place) => LevelMap.Current.FloorBelow(place) + Vector2.up * 0.9f;
    }
}
