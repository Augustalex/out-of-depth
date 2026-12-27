using System.Collections.Generic;

namespace LightSnack.Items
{
    /// <summary>What can be kept far back in the mouth and spat at somebody.</summary>
    public sealed class ItemKind
    {
        public string Name { get; private set; }
        public string Title { get; private set; }
        /// <summary>Its place among the weapons, from 1. Also the key that picks it.</summary>
        public int Number { get; private set; }
        /// <summary>How many the player can carry.</summary>
        public int Most { get; private set; } = 4;
        public float Size { get; private set; }
        public float Speed { get; private set; }
        public float Damage { get; private set; }
        /// <summary>How many come out at a time.</summary>
        public int Count { get; private set; } = 1;
        /// <summary>Goes on through what it hits.</summary>
        public bool Pierces { get; private set; }
        /// <summary>Seconds until it goes off, or 0 for things that don't.</summary>
        public float Fuse { get; private set; }
        /// <summary>Falls to the ground when it has hit something, and can be used again.</summary>
        public bool IsPebble => Name == "pebble";

        public string Picture => "item_" + Name;

        static readonly Dictionary<string, ItemKind> byName = new();
        static readonly List<ItemKind> all = new();

        /// <summary>In the order in which they are shown.</summary>
        public static IReadOnlyList<ItemKind> All => all;

        public static ItemKind Get(string name) =>
            byName.TryGetValue(name, out ItemKind kind) ? kind : throw new KeyNotFoundException($"There is no item called {name}");

        static void Add(ItemKind kind)
        {
            all.Add(kind);
            kind.Number = all.Count;
            byName.Add(kind.Name, kind);
        }

        static ItemKind()
        {
            Add(new ItemKind { Name = "pebble", Title = "pebbles", Most = 6, Size = 0.58f, Speed = 33f, Damage = 3.5f });
            Add(new ItemKind { Name = "needle", Title = "urchin needles", Size = 0.6f, Speed = 33f, Damage = 2f, Count = 3, Pierces = true });
            Add(new ItemKind { Name = "bomb", Title = "sea mines", Size = 0.55f, Speed = 18f, Damage = 9f, Fuse = 1.25f });
            Add(new ItemKind { Name = "stink", Title = "sour herring", Size = 0.5f, Speed = 18f, Damage = 1.6f, Fuse = 0.75f });
            Add(new ItemKind { Name = "smoke", Title = "ink sacs", Size = 0.5f, Speed = 15f, Fuse = 0.5f });
        }
    }
}
