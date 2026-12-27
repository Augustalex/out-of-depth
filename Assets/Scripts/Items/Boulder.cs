using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A stone that blocks the way. It takes a number of followers ramming it together to break it.</summary>
    public sealed class Boulder : MonoBehaviour
    {
        public const float Reach = 13f;
        const float HealthPerFin = 3f;
        const float PebbleSpeed = 9f;

        static readonly List<Boulder> all = new();

        Vitals vitals;
        PathFinder.Block block;
        SpriteRenderer cracks;
        float radius;
        float shake;

        public static IReadOnlyList<Boulder> All => all;
        public Vector2 Place => transform.position;
        /// <summary>How many followers it takes.</summary>
        public int Strength { get; private set; }
        public float Radius => radius;
        public bool IsRammed => Colony.Current.Target == vitals;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static Boulder Create(Transform parent, Vector2 place, float radius, int strength)
        {
            var boulder = new GameObject("Boulder").AddComponent<Boulder>();
            boulder.transform.SetParent(parent, false);
            boulder.transform.position = place;
            boulder.radius = radius;
            boulder.Strength = strength;
            boulder.Build();
            return boulder;
        }

        void Build()
        {
            SpriteRenderer stone = Pictures.Add(transform, "boulder", Place, radius / 2.6f, 97, "Rock", "Near");
            Color colour = Color.Lerp(Stage.Current.Plan.Rock, Color.white, 0.35f);
            colour.a = 1f;
            stone.color = colour;
            cracks = Pictures.Add(transform, "cracks", Place, radius * 0.3f, 98, "Still Plant", "Near");
            cracks.color = new Color(1f, 1f, 1f, 0f);
            gameObject.AddComponent<CircleCollider2D>().radius = radius;
            block = PathFinder.Current.AddBlock(Place, radius + 1.5f);
            // Belongs to nobody, so that only those who are told to will ram it.
            vitals = gameObject.AddComponent<Vitals>().SetUp(Side.Wild, Strength * HealthPerFin, radius);
            vitals.CanBeSeen = false;
            vitals.Hurt += (_, _, _) =>
            {
                shake = 1f;
                Splash.Debris(Place + Random.insideUnitCircle * radius, colour * new Color(0.7f, 0.7f, 0.7f, 1f), 1, 4f, 0.7f);
            };
            vitals.Died += _ => Burst(colour);
            all.Add(this);
        }

        void OnDestroy() => all.Remove(this);

        /// <summary>Tells the followers to ram it. Returns false when they are too few.</summary>
        public bool TryRam()
        {
            if (Colony.Current.Followers.Count < Strength) return false;
            Colony.Current.Target = vitals;
            return true;
        }

        public static Boulder Nearest(Vector2 place)
        {
            foreach (Boulder boulder in all)
                if (Vector2.Distance(boulder.Place, place) < Reach + boulder.radius) return boulder;
            return null;
        }

        void Update()
        {
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 60f) * 2f * shake);
            cracks.color = new Color(1f, 1f, 1f, 1f - vitals.Part);
        }

        /// <summary>What is left of it, thrown all around.</summary>
        void DropPebbles()
        {
            int count = Mathf.RoundToInt(radius);
            for (int i = 0; i < count; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, 360f * (i + Random.value * 0.6f) / count) * Vector2.right;
                Vector2 from = LevelMap.Current.NearestOpen(Place + way * (radius * Random.Range(0.25f, 0.6f)), 0.5f);
                Rigidbody2D pebble = Pickup.CreatePebble(transform.parent, from).Body;
                pebble.linearVelocity = way * (PebbleSpeed * Random.Range(0.5f, 1f)) + Vector2.up * 2f;
                pebble.angularVelocity = Random.Range(-300f, 300f);
            }
        }

        void Burst(Color colour)
        {
            PathFinder.Current.Remove(block);
            Splash.Debris(Place, colour, 26, 11f, radius * 0.35f);
            Splash.Ring(Place, radius * 2.2f, new Color(1f, 1f, 0.9f, 0.5f));
            Shake.Add(0.7f);
            Sounds.Play("crumble", Place);
            DropPebbles();
            Destroy(gameObject);
        }
    }
}
