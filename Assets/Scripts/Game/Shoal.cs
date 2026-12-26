using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Wild fish that live around a place. When some are gone, others come while nobody is looking.</summary>
    public sealed class Shoal : MonoBehaviour
    {
        const float RefillTime = 28f;
        const float OutOfSight = 48f;

        readonly List<ColonyFish> fish = new();
        string species;
        int size;
        float radius;
        float nextRefill;

        public static void Create(Transform parent, Vector2 place, string species, int size, float radius)
        {
            var shoal = new GameObject("Shoal of " + species).AddComponent<Shoal>();
            shoal.transform.SetParent(parent, false);
            shoal.transform.position = place;
            shoal.species = species;
            shoal.size = size;
            shoal.radius = radius;
            for (int i = 0; i < size; i++) shoal.Add();
        }

        void Add()
        {
            Vector2 middle = transform.position;
            Vector2 offset = Random.insideUnitCircle * radius;
            offset.y *= 0.6f;
            fish.Add(ColonyFish.Spawn(species, middle + offset, Life.Wild, middle, radius, transform.parent));
        }

        void Update()
        {
            if (Time.time < nextRefill || Colony.Current == null) return;
            nextRefill = Time.time + RefillTime * Random.Range(0.8f, 1.2f);
            fish.RemoveAll(one => one == null || one.State != Life.Wild);
            if (fish.Count < size && Vector2.Distance(Colony.Current.LeaderPosition, transform.position) > OutOfSight + radius) Add();
        }
    }
}
