using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// Bushes with glowing berries. Followers eat there by themselves while the player is near, which fills and heals
    /// them. The berries grow back.
    /// </summary>
    public sealed class BerryPatch : MonoBehaviour
    {
        const float Spacing = 3.5f;
        const float GrowTime = 75f;
        const float BitesPerBerry = 4f;
        const float BerrySize = 0.84f;
        /// <summary>A bush this far above or below the others would grow in another cave.</summary>
        const float MostSlope = 3.5f;
        /// <summary>The player has been there once it was this close.</summary>
        const float KnownRange = 14f;
        static readonly Color Gold = new(1f, 0.74f, 0.32f);
        static readonly Color Unripe = new(0.42f, 0.5f, 0.3f);

        /// <summary>Where the berries hang, from the root of the bush. Also in Tools/art/plants.py.</summary>
        static readonly Vector2[] Stalks =
        {
            new(-1.14f, 2.04f), new(-0.68f, 2.88f), new(0.06f, 3.28f), new(0.78f, 2.8f), new(1.2f, 1.92f), new(0.04f, 2.04f),
        };

        static readonly List<BerryPatch> all = new();

        readonly List<Berry> berries = new();
        WaterLamp glow;

        public sealed class Berry
        {
            public Vector2 Place { get; internal set; }
            /// <summary>What is left of it, or how far it has grown, from 0 to 1.</summary>
            public float Food { get; internal set; } = 1f;
            /// <summary>Only ripe berries are eaten.</summary>
            public bool IsRipe { get; internal set; } = true;
            public int Eaters { get; internal set; }
            internal SpriteRenderer Picture;
            internal float Size;
            internal float Shake;
        }

        public static IReadOnlyList<BerryPatch> All => all;

        /// <summary>In the water above the bushes.</summary>
        public Vector2 Middle { get; private set; }
        /// <summary>The path finder's goal here.</summary>
        public int Goal { get; private set; }
        /// <summary>The player has been here.</summary>
        public bool IsKnown { get; set; }
        public IReadOnlyList<Berry> Berries => berries;
        public bool HasFood => berries.Exists(berry => berry.IsRipe);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        public static BerryPatch Create(Transform parent, Vector2 place, int bushes)
        {
            var patch = new GameObject("Berries").AddComponent<BerryPatch>();
            patch.transform.SetParent(parent, false);
            patch.Plant(place, bushes);
            all.Add(patch);
            return patch;
        }

        void OnDestroy() => all.Remove(this);

        /// <summary>The closest patch with something to eat, or null.</summary>
        public static BerryPatch Nearest(Vector2 place, float range)
        {
            BerryPatch best = null;
            foreach (BerryPatch patch in all)
            {
                float distance = Vector2.Distance(patch.Middle, place);
                if (distance >= range || !patch.HasFood) continue;
                best = patch;
                range = distance;
            }
            return best;
        }

        void Plant(Vector2 place, int bushes)
        {
            LevelMap map = LevelMap.Current;
            Vector2 ground = map.FloorBelow(place);
            transform.position = ground;
            Middle = map.NearestOpen(ground + Vector2.up * 3f, 1.6f);
            Goal = PathFinder.Current.AddGoal(Middle);
            int planted = 0;
            // From the middle and outwards, past shafts and cliffs.
            for (int i = 0; planted < bushes && i < bushes * 3; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float x = ground.x + side * ((i + 1) / 2) * Spacing + (bushes % 2 == 0 ? Spacing * 0.5f : 0f) + Random.Range(-0.3f, 0.3f);
                Vector2 floor = map.FloorBelow(new Vector2(x, ground.y + 3f));
                if (Mathf.Abs(floor.y - ground.y) > MostSlope || !map.IsOpen(floor + Vector2.up * 2f, 0.5f)) continue;
                planted++;
                Vector2 root = floor + Vector2.down * 0.15f;
                float size = Random.Range(0.8f, 1.05f);
                Pictures.Add(transform, "berrybush", root, size, 96 + i, "Plant");
                foreach (Vector2 stalk in Stalks)
                {
                    float berrySize = BerrySize * size * Random.Range(0.85f, 1.1f);
                    Vector2 hangs = root + stalk * size;
                    berries.Add(new Berry
                    {
                        Place = hangs, Size = berrySize, Picture = Pictures.Add(transform, "berry", hangs, berrySize, 101, "Glowing Plant"),
                    });
                }
            }
            glow = new GameObject("Light").AddComponent<WaterLamp>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = ground + Vector2.up * 2.6f;
            glow.Configure(Gold, 0.55f + 0.15f * bushes, 1.2f, 15f + bushes * 2f);
        }

        /// <summary>The best berry for a fish: close by, and without a crowd around it.</summary>
        public Berry Serve(Vector2 from)
        {
            Berry best = null;
            float bestWeight = float.MaxValue;
            foreach (Berry berry in berries)
            {
                float weight = Vector2.Distance(berry.Place, from) + berry.Eaters * 5f;
                if (!berry.IsRipe || weight >= bestWeight) continue;
                best = berry;
                bestWeight = weight;
            }
            return best;
        }

        public void Bite(Berry berry)
        {
            berry.Shake = 1f;
            berry.Food -= 1f / BitesPerBerry;
            if (berry.Food > 0.01f) return;
            berry.Food = 0f;
            berry.IsRipe = false;
            Splash.Ring(berry.Place, 1.3f, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 0.35f, 0.14f);
            Sounds.Play("pop", berry.Place, 0.3f, Random.Range(1.1f, 1.5f));
        }

        void Update()
        {
            IsKnown |= Vector2.Distance(Colony.Current.LeaderPosition, Middle) < KnownRange;
            int ripe = 0;
            for (int i = 0; i < berries.Count; i++)
            {
                Berry berry = berries[i];
                if (berry.IsRipe)
                {
                    ripe++;
                }
                else
                {
                    berry.Food += Time.deltaTime / GrowTime;
                    if (berry.Food >= 1f)
                    {
                        berry.Food = 1f;
                        berry.IsRipe = true;
                        berry.Shake = 1f;
                    }
                }
                berry.Shake = Mathf.MoveTowards(berry.Shake, 0f, Time.deltaTime * 3f);
                float size = berry.Size * (berry.IsRipe ? Mathf.Lerp(0.55f, 1f, berry.Food) : 0.45f * berry.Food);
                float swing = Mathf.Sin(Time.time * 1.4f + i * 1.9f) * 5f + berry.Shake * Mathf.Sin(Time.time * 34f) * 14f;
                berry.Picture.transform.localScale = new Vector3(size, size, 1f);
                berry.Picture.transform.rotation = Quaternion.Euler(0f, 0f, swing);
                berry.Picture.color = berry.IsRipe ? Color.white : Unripe;
            }
            glow.Brightness = Mathf.MoveTowards(glow.Brightness, ripe / (float)berries.Count, Time.deltaTime);
        }
    }
}
