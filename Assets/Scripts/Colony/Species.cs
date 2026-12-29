using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Colonies
{
    public enum Role
    {
        /// <summary>Tiny, and mostly food.</summary>
        Bait,
        /// <summary>Ordinary fish. They follow in numbers.</summary>
        Worker,
        /// <summary>Bites whatever bites you. When it starves, that is you.</summary>
        Fighter,
        /// <summary>Goes in front and takes the hits.</summary>
        Tank,
        /// <summary>One of the player's own. Fights for the player, comes along everywhere, and is never hungry.</summary>
        Family,
    }

    /// <summary>What each kind of fish is like.</summary>
    public sealed class Species
    {
        public string Name { get; private set; }
        public string Prefab { get; private set; }
        public Role Role { get; private set; }
        public Side Side { get; private set; } = Side.Wild;
        public float Health { get; private set; }
        public float Damage { get; private set; }
        /// <summary>Seconds between bites.</summary>
        public float BiteTime { get; private set; } = 1f;
        public float Speed { get; private set; } = 5f;
        /// <summary>Half its length.</summary>
        public float Radius { get; private set; } = 1f;
        public float Length => 2f * Radius;
        /// <summary>Seconds under the light's spell before it follows.</summary>
        public float CharmTime { get; private set; } = 1f;
        /// <summary>How much of the player's hunger it stills.</summary>
        public float Nutrition { get; private set; }
        /// <summary>Seconds from full to starving.</summary>
        public float Stamina { get; private set; } = 200f;
        /// <summary>How much it matters to others when it is eaten, and how much its own word counts.</summary>
        public float Standing { get; private set; } = 1f;
        /// <summary>The player can swallow it once its health is below this part.</summary>
        public float SwallowBelow { get; private set; } = 1f;

        /// <summary>One of the raiders. They respect only those who are bad as well, see <see cref="Morality"/>.</summary>
        public bool IsBad => Side == Side.Raiders;
        /// <summary>Fighters and bad fish don't touch berries, or anything else that doesn't bleed.</summary>
        public bool EatsOnlyMeat => Role == Role.Fighter || IsBad;
        /// <summary>Whether big mouths can swallow it whole.</summary>
        public bool IsMouthful => Role is not (Role.Tank or Role.Family);
        /// <summary>How many bites others can take of it once it is dead.</summary>
        public int BitesOfMeat => Mathf.Max(1, Mathf.RoundToInt(Radius * 2.6f));

        static readonly Dictionary<string, Species> all = new();

        public static Species Get(string name) =>
            all.TryGetValue(name, out Species species) ? species : throw new KeyNotFoundException($"There is no fish called {name}");

        static void Add(Species species) => all.Add(species.Name, species);

        static Species()
        {
            Add(new Species { Name = "bait", Prefab = "TinyFish", Role = Role.Bait, Health = 1f, Speed = 5.5f, Radius = 0.5f, CharmTime = 0.3f, Nutrition = 0.1f, Stamina = 400f, Standing = 0.25f });
            Add(new Species { Name = "worker", Prefab = "Fish", Role = Role.Worker, Health = 3f, Speed = 5f, Radius = 1f, CharmTime = 0.5f, Nutrition = 0.24f, Stamina = 330f });
            Add(new Species { Name = "striker", Prefab = "Striker", Role = Role.Fighter, Health = 6f, Damage = 1.5f, BiteTime = 0.9f, Speed = 6.5f, Radius = 1.6f, CharmTime = 1.0f, Nutrition = 0.34f, Stamina = 420f });
            Add(new Species { Name = "puffer", Prefab = "BlowFish", Role = Role.Tank, Health = 11f, Damage = 0.7f, BiteTime = 1.4f, Speed = 4.6f, Radius = 1.5f, CharmTime = 0.8f, Nutrition = 0.3f, Stamina = 350f, SwallowBelow = 0.4f });
            Add(new Species { Name = "stonehead", Prefab = "Stonehead", Role = Role.Tank, Health = 20f, Damage = 0.6f, BiteTime = 1.6f, Speed = 4.2f, Radius = 1.8f, CharmTime = 1.2f, Nutrition = 0.4f, Stamina = 360f, SwallowBelow = 0.3f });

            Add(new Species { Name = "raider", Prefab = "Raider", Role = Role.Fighter, Side = Side.Raiders, Health = 5f, Damage = 1f, BiteTime = 1.1f, Speed = 5.6f, Radius = 1.4f, CharmTime = 0.9f, Stamina = 380f, Nutrition = 0.3f, SwallowBelow = 0.45f });
            Add(new Species { Name = "lancer", Prefab = "Lancer", Role = Role.Fighter, Side = Side.Raiders, Health = 8f, Damage = 2f, BiteTime = 1.7f, Speed = 7f, Radius = 1.8f, CharmTime = 1.2f, Stamina = 380f, Nutrition = 0.36f, SwallowBelow = 0.35f });
            Add(new Species { Name = "brute", Prefab = "Brute", Role = Role.Tank, Side = Side.Raiders, Health = 22f, Damage = 2f, BiteTime = 1.8f, Speed = 4f, Radius = 2.4f, CharmTime = 1.6f, Stamina = 340f, Nutrition = 0.55f, SwallowBelow = 0.2f });

            // See Family.
            Add(new Species { Name = "elder", Prefab = "Striker", Role = Role.Family, Health = 26f, Damage = 2.2f, BiteTime = 1f, Speed = 7f, Radius = 1.4f, CharmTime = 1.5f, Nutrition = 0.6f, Stamina = float.PositiveInfinity, SwallowBelow = 0.35f });
            Add(new Species { Name = "sibling", Prefab = "Striker", Role = Role.Family, Health = 19f, Damage = 1.7f, BiteTime = 0.95f, Speed = 7.2f, Radius = 1.05f, CharmTime = 1.4f, Nutrition = 0.5f, Stamina = float.PositiveInfinity, SwallowBelow = 0.45f });
            Add(new Species { Name = "little", Prefab = "Striker", Role = Role.Family, Health = 15f, Damage = 1.4f, BiteTime = 0.85f, Speed = 7.4f, Radius = 0.85f, CharmTime = 1.3f, Nutrition = 0.4f, Stamina = float.PositiveInfinity, SwallowBelow = 0.6f });
        }
    }
}
