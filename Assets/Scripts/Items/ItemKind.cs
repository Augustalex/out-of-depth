using System.Collections.Generic;

namespace LightSnack.Items
{
    /// <summary>What can be kept in the stomach and spat out.</summary>
    public sealed class ItemKind
    {
        public string Name { get; private set; }
        public string Title { get; private set; }
        public float Size { get; private set; }
        public float Speed { get; private set; }
        public float Damage { get; private set; }
        /// <summary>How many come out at a time.</summary>
        public int Count { get; private set; } = 1;
        /// <summary>Goes on through what it hits.</summary>
        public bool Pierces { get; private set; }
        /// <summary>Seconds until it goes off, or 0 for things that don't.</summary>
        public float Fuse { get; private set; }

        public string Picture => "item_" + Name;

        static readonly Dictionary<string, ItemKind> all = new();

        public static ItemKind Get(string name) =>
            all.TryGetValue(name, out ItemKind kind) ? kind : throw new KeyNotFoundException($"There is no item called {name}");

        static void Add(ItemKind kind) => all.Add(kind.Name, kind);

        static ItemKind()
        {
            Add(new ItemKind { Name = "pebble", Title = "pebble", Size = 0.45f, Speed = 27f, Damage = 3f });
            Add(new ItemKind { Name = "needle", Title = "urchin needles", Size = 0.6f, Speed = 33f, Damage = 2f, Count = 3, Pierces = true });
            Add(new ItemKind { Name = "bomb", Title = "sea mine", Size = 0.55f, Speed = 17f, Damage = 9f, Fuse = 1.25f });
            Add(new ItemKind { Name = "stink", Title = "sour herring", Size = 0.5f, Speed = 17f, Damage = 1.6f, Fuse = 0.75f });
            Add(new ItemKind { Name = "smoke", Title = "ink sac", Size = 0.5f, Speed = 14f, Fuse = 0.5f });
        }
    }
}
