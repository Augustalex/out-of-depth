using System;
using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack.Colonies
{
    /// <summary>
    /// Bushes with glowing berries. Followers eat there by themselves while the player is near, which fills and heals
    /// them. Every bite shows. An eaten bush stands there bare and dark, and grows one new berry at a time.
    /// </summary>
    public sealed class BerryPatch : MonoBehaviour
    {
        const float Spacing = 3.5f;
        /// <summary>For one berry. A bush has six of them.</summary>
        const float GrowTime = 95f;
        const int BitesPerBerry = 4;
        const float BerrySize = 0.84f;
        /// <summary>A bush this far above or below the others would grow in another cave.</summary>
        const float MostSlope = 3.5f;
        /// <summary>The player has been there once it was this close.</summary>
        const float KnownRange = 14f;
        static readonly Color Gold = new(1f, 0.74f, 0.32f);
        static readonly Color Unripe = new(0.42f, 0.5f, 0.3f);
        static readonly Color BareBush = new(0.55f, 0.5f, 0.46f);
        /// <summary>Whole, and after each bite.</summary>
        static readonly string[] Bitten = { "berry", "berry_bitten_1", "berry_bitten_2", "berry_bitten_3" };

        /// <summary>Where the berries hang, from the root of the bush. Also in Tools/art/plants.py.</summary>
        static readonly Vector2[] Stalks =
        {
            new(-1.14f, 2.04f), new(-0.68f, 2.88f), new(0.06f, 3.28f), new(0.78f, 2.8f), new(1.2f, 1.92f), new(0.04f, 2.04f),
        };

        static readonly List<BerryPatch> all = new();

        readonly List<Berry> berries = new();
        readonly List<Bush> bushes = new();
        WaterLamp glow;

        sealed class Bush
        {
            public SpriteRenderer Picture;
            public readonly List<Berry> Berries = new();
        }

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
            internal string Drawn = "berry";
        }

        public static IReadOnlyList<BerryPatch> All => all;

        /// <summary>In the water above the bushes.</summary>
        public Vector2 Middle { get; private set; }
        /// <summary>Where the bushes stand.</summary>
        public Vector2 Ground => transform.position;
        /// <summary>The path finder's goal here.</summary>
        public int Goal { get; private set; }
        /// <summary>The player has been here.</summary>
        public bool IsKnown { get; set; }
        public IReadOnlyList<Berry> Berries => berries;
        public bool HasFood => berries.Exists(berry => berry.IsRipe);
        /// <summary>How much there is to eat, from 0 to 1.</summary>
        public float FoodLeft
        {
            get
            {
                float left = 0f;
                foreach (Berry berry in berries)
                    if (berry.IsRipe) left += berry.Food;
                return berries.Count == 0 ? 0f : left / berries.Count;
            }
        }

        /// <summary>Somebody ate the last of it.</summary>
        public static event Action<BerryPatch> Emptied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            all.Clear();
            Emptied = null;
        }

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
        public static BerryPatch Nearest(Vector2 place, float range, bool isEmptyToo = false)
        {
            BerryPatch best = null;
            foreach (BerryPatch patch in all)
            {
                float distance = Vector2.Distance(patch.Middle, place);
                if (distance >= range || !isEmptyToo && !patch.HasFood) continue;
                best = patch;
                range = distance;
            }
            return best;
        }

        void Plant(Vector2 place, int count)
        {
            LevelMap map = LevelMap.Current;
            Vector2 ground = map.FloorBelow(place);
            transform.position = ground;
            Middle = map.NearestOpen(ground + Vector2.up * 3f, 1.6f);
            Goal = PathFinder.Current.AddGoal(Middle);
            int planted = 0;
            // From the middle and outwards, past shafts and cliffs.
            for (int i = 0; planted < count && i < count * 3; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float x = ground.x + side * ((i + 1) / 2) * Spacing + (count % 2 == 0 ? Spacing * 0.5f : 0f) + Random.Range(-0.3f, 0.3f);
                Vector2 floor = map.FloorBelow(new Vector2(x, ground.y + 3f));
                if (Mathf.Abs(floor.y - ground.y) > MostSlope || !map.IsOpen(floor + Vector2.up * 2f, 0.5f)) continue;
                planted++;
                Vector2 root = floor + Vector2.down * 0.15f;
                float size = Random.Range(0.8f, 1.05f);
                var bush = new Bush { Picture = Pictures.Add(transform, "berrybush", root, size, 96 + i, "Plant") };
                bushes.Add(bush);
                foreach (Vector2 stalk in Stalks)
                {
                    float berrySize = BerrySize * size * Random.Range(0.85f, 1.1f);
                    Vector2 hangs = root + stalk * size;
                    var berry = new Berry
                    {
                        Place = hangs, Size = berrySize, Picture = Pictures.Add(transform, "berry", hangs, berrySize, 101, "Glowing Plant"),
                    };
                    berries.Add(berry);
                    bush.Berries.Add(berry);
                }
            }
            glow = new GameObject("Light").AddComponent<WaterLamp>();
            glow.transform.SetParent(transform, false);
            glow.transform.position = ground + Vector2.up * 2.6f;
            glow.Configure(Gold, 0.55f + 0.15f * count, 1.2f, 15f + count * 2f);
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

        public void Bite(Berry berry, ColonyFish by)
        {
            berry.Shake = 1f;
            berry.Food -= 1f / BitesPerBerry;
            Splash.Morsels(berry.Place, by, Gold, 4, "Glowing Plant");
            if (berry.Food > 0.01f) return;
            berry.Food = 0f;
            berry.IsRipe = false;
            Splash.Ring(berry.Place, 1.3f, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 0.35f, 0.14f);
            Sounds.Play("pop", berry.Place, 0.3f, Random.Range(1.1f, 1.5f));
            if (!HasFood) Emptied?.Invoke(this);
        }

        void Update()
        {
            IsKnown |= Vector2.Distance(Colony.Current.LeaderPosition, Middle) < KnownRange;
            foreach (Bush bush in bushes)
            {
                Grow(bush);
                float full = 0f;
                foreach (Berry berry in bush.Berries)
                    if (berry.IsRipe) full += berry.Food / bush.Berries.Count;
                bush.Picture.color = Color.Lerp(bush.Picture.color, Color.Lerp(BareBush, Color.white, full * 2.5f), Time.deltaTime);
            }
            for (int i = 0; i < berries.Count; i++) Show(berries[i], i);
            glow.Brightness = Mathf.MoveTowards(glow.Brightness, FoodLeft, Time.deltaTime);
        }

        /// <summary>One berry at a time, so that a bare bush takes long to recover.</summary>
        static void Grow(Bush bush)
        {
            foreach (Berry berry in bush.Berries)
            {
                if (berry.IsRipe) continue;
                berry.Food += Time.deltaTime / GrowTime;
                if (berry.Food < 1f) return;
                berry.Food = 1f;
                berry.IsRipe = true;
                berry.Shake = 1f;
                return;
            }
        }

        static void Show(Berry berry, int number)
        {
            berry.Shake = Mathf.MoveTowards(berry.Shake, 0f, Time.deltaTime * 3f);
            float swing = Mathf.Sin(Time.time * 1.4f + number * 1.9f) * 5f + berry.Shake * Mathf.Sin(Time.time * 34f) * 14f;
            berry.Picture.transform.rotation = Quaternion.Euler(0f, 0f, swing);
            float size = berry.Size;
            if (berry.IsRipe)
            {
                Draw(berry, Bitten[Mathf.Clamp(Mathf.RoundToInt((1f - berry.Food) * BitesPerBerry), 0, Bitten.Length - 1)]);
                berry.Picture.color = Color.white;
            }
            else if (berry.Food < 0.04f)
            {
                Draw(berry, "berry_gone");
                berry.Picture.color = new Color(0.5f, 0.48f, 0.42f);
            }
            else
            {
                Draw(berry, "berry");
                // Small and green until it is ripe.
                size *= Mathf.Lerp(0.18f, 0.72f, berry.Food);
                berry.Picture.color = Unripe;
            }
            berry.Picture.transform.localScale = new Vector3(size, size, 1f);
        }

        static void Draw(Berry berry, string picture)
        {
            if (berry.Drawn == picture) return;
            berry.Drawn = picture;
            berry.Picture.sprite = GameContent.Get<Sprite>(picture);
        }
    }
}
