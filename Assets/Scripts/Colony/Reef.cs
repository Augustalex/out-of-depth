using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// A home of good fish, as warm as the raiders' is grim. When some have been called away or eaten, others come, so
    /// it is the place to go for more followers.
    /// </summary>
    public sealed class Reef : MonoBehaviour
    {
        const float RespawnTime = 11f;
        const float HomeRadius = 11f;
        const float KnownRange = 22f;
        static readonly Color Glow = new(1f, 0.78f, 0.5f);

        static readonly List<Reef> all = new();

        readonly List<ColonyFish> fish = new();
        string species;
        int size;
        float nextFish;
        WaterLamp lamp;

        public static IReadOnlyList<Reef> All => all;
        public Vector2 Middle { get; private set; }
        /// <summary>The player has been here.</summary>
        public bool IsKnown { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static Reef Create(Transform parent, Vector2 place, string species, int size)
        {
            var reef = new GameObject("Reef of " + species).AddComponent<Reef>();
            reef.transform.SetParent(parent, false);
            reef.species = species;
            reef.size = size;
            reef.Grow(place);
            return reef;
        }

        void Grow(Vector2 place)
        {
            Vector2 ground = LevelMap.Current.FloorBelow(place);
            transform.position = ground;
            Middle = LevelMap.Current.NearestOpen(ground + Vector2.up * 6f, 2f);
            Vector2 root = ground + Vector2.down * 0.5f;
            Pictures.Add(transform, "reef_home", root, 1.15f, 94);
            Pictures.Add(transform, "reef_home_light", root, 1.15f, 95, "Glowing Plant");
            lamp = new GameObject("Light").AddComponent<WaterLamp>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = ground + Vector2.up * 3.5f;
            lamp.Configure(Glow, 1f, 0.8f, 20f);
            for (int i = 0; i < size; i++) Add(Middle + Random.insideUnitCircle * 7f);
            all.Add(this);
        }

        void OnDestroy() => all.Remove(this);

        void Add(Vector2 place) => fish.Add(ColonyFish.Spawn(species, place, Life.Wild, Middle, HomeRadius, transform.parent));

        void Update()
        {
            if (Colony.Current == null) return;
            lamp.Boost = 1f + 0.08f * Mathf.Sin(Time.time * 1.3f);
            if (Vector2.Distance(Colony.Current.LeaderPosition, Middle) < KnownRange) IsKnown = true;
            if (Time.time < nextFish) return;
            fish.RemoveAll(one => one == null || one.IsGone || one.State is not (Life.Wild or Life.Hunting));
            if (fish.Count >= size || !Arrivals.TryFind(Middle, HomeRadius * 0.7f, out Vector2 place)) return;
            nextFish = Time.time + RespawnTime;
            Add(place);
        }
    }
}
