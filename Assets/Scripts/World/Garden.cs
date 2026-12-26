using System.Collections.Generic;
using LightSnack.Levels;
using Unity.Mathematics;
using UnityEngine;
using Random = System.Random;

namespace LightSnack
{
    /// <summary>Plants the level: grass and corals on every ledge, kelp to hide in, and vines from the roofs.</summary>
    public static class Garden
    {
        const float Step = 1.6f;
        const int SeaweedLayer = 7;

        sealed class Plant
        {
            public string Name;
            public float Share;
            public float MinSize = 0.7f;
            public float MaxSize = 1.15f;
            /// <summary>Room it needs above the ground.</summary>
            public float Height = 2f;
            public string Material = "Plant";
            public bool InFront;
            public bool Hides;
            /// <summary>Some only grow in the light and some only in the dark.</summary>
            public float LeastSky;
            public float Lamp;
        }

        static readonly Dictionary<string, Plant[]> Plants = new()
        {
            ["kelp"] = new[] { new Plant { Name = "kelp", Share = 0.8f, MinSize = 0.6f, MaxSize = 1.15f, Height = 8f, Material = "Tall Plant", Hides = true } },
            ["grass"] = new[] { new Plant { Name = "grass", Share = 3.4f, MinSize = 0.5f, MaxSize = 1f, InFront = true } },
            ["fan"] = new[] { new Plant { Name = "fan", Share = 0.7f, MinSize = 0.5f, Height = 3.5f } },
            ["sponge"] = new[] { new Plant { Name = "sponge", Share = 0.45f, MinSize = 0.45f, MaxSize = 0.9f, Height = 3f, Material = "Still Plant" } },
            ["anemone"] = new[] { new Plant { Name = "anemone", Share = 0.6f, MinSize = 0.4f, MaxSize = 0.85f, InFront = true } },
            ["glowcap"] = new[] { new Plant { Name = "glowcap", Share = 0.8f, MinSize = 0.45f, MaxSize = 1.05f, Height = 3f, Material = "Still Plant", Lamp = 0.8f } },
            ["tubes"] = new[] { new Plant { Name = "tubes", Share = 0.8f, MinSize = 0.5f, MaxSize = 1f, Height = 3f } },
            ["bones"] = new[] { new Plant { Name = "bones", Share = 0.22f, MinSize = 0.7f, MaxSize = 1.4f, Height = 4f, Material = "Still Plant" } },
            ["lettuce"] = new[] { new Plant { Name = "lettuce", Share = 0.9f, MinSize = 0.45f, MaxSize = 0.9f, InFront = true } },
            ["vines"] = new[] { new Plant { Name = "vines", Share = 0f } },
        };

        public static void Grow(Stage stage, Transform parent)
        {
            LevelMap map = stage.Map;
            var random = new Random((int)stage.Plan.Seed);
            var kinds = new List<Plant>();
            foreach (string name in stage.Plan.Flora)
                if (Plants.TryGetValue(name, out Plant[] found)) kinds.AddRange(found);

            float Between(float low, float high) => low + (high - low) * (float)random.NextDouble();
            for (float x = 5f; x < map.Size.x - 5f; x += Step)
            for (float y = 4f; y < math.min(map.Size.y, map.Surface) - 4f; y += 1f)
            {
                float here = x + Between(-0.6f, 0.6f);
                float below = map.Distance(new Vector2(here, y - 0.5f)), above = map.Distance(new Vector2(here, y + 0.5f));
                if (below < 0f && above >= 0f) PlantAt(new Vector2(here, y - 0.5f + below / (below - above)), 1f);
                else if (below >= 0f && above < 0f) PlantAt(new Vector2(here, y - 0.5f + below / (below - above)), -1f);
            }

            void PlantAt(Vector2 place, float up)
            {
                Vector2 normal = map.AwayFromRock(place);
                if (normal.y * up < 0.55f) return;
                // Grows in patches.
                float lush = noise.snoise(new float2(place.x, place.y) * 0.05f + stage.Plan.Seed) * 0.5f + 0.5f;
                if (up < 0f)
                {
                    if (random.NextDouble() < 0.1f + 0.3f * lush && RoomFor(place, Vector2.down, 5f)) Hang(place);
                    return;
                }

                foreach (Plant plant in kinds)
                {
                    float patch = noise.snoise(new float2(place.x * 0.07f, place.y * 0.07f + plant.Name.Length * 31f)) * 0.5f + 0.5f;
                    if (random.NextDouble() > plant.Share * patch * patch * (0.4f + lush) * 0.5f) continue;
                    if (!RoomFor(place, Vector2.up, plant.Height)) continue;
                    Stand(plant, place, normal);
                    if (plant.Height > 2f) break;
                }
            }

            bool RoomFor(Vector2 place, Vector2 direction, float length) =>
                map.IsOpen(place + direction * length, 0.4f) && map.IsOpen(place + direction * (length * 0.5f), 0.2f);

            void Stand(Plant plant, Vector2 place, Vector2 normal)
            {
                List<Sprite> pictures = GameContent.Numbered<Sprite>(plant.Name);
                int pick = random.Next(pictures.Count);
                float size = Between(plant.MinSize, plant.MaxSize);
                int order = plant.InFront ? 104 + random.Next(8) : 60 + random.Next(20);
                SpriteRenderer drawn = Draw(pictures[pick], plant.Material, place - normal * 0.25f, size, order);
                drawn.transform.rotation = Quaternion.Euler(0f, 0f, -normal.x * (plant.Hides ? 8f : 28f));
                float shade = Between(0.72f, 1f);
                drawn.color = new Color(shade, shade, shade);
                if (plant.Hides)
                {
                    drawn.gameObject.layer = SeaweedLayer;
                    var leaves = drawn.gameObject.AddComponent<BoxCollider2D>();
                    leaves.isTrigger = true;
                    leaves.size = new Vector2(0.9f, 10f);
                    leaves.offset = new Vector2(0f, 5f);
                }
                if (plant.Lamp <= 0f || GameContent.Find<Sprite>($"{plant.Name}_{pick + 1}_light") is not { } glow) return;

                SpriteRenderer caps = Draw(glow, "Glowing Plant", place - normal * 0.25f, size, order + 1);
                caps.transform.rotation = drawn.transform.rotation;
                caps.flipX = drawn.flipX;
                // Only a few can be traced at a time.
                if (size < 0.85f) return;
                var lamp = new GameObject("Light").AddComponent<WaterLamp>();
                lamp.transform.SetParent(caps.transform, false);
                lamp.transform.localPosition = new Vector3(0f, 2.2f);
                lamp.Configure(new Color(0.35f, 0.95f, 0.85f), plant.Lamp, 0.7f, 15f);
            }

            void Hang(Vector2 place)
            {
                List<Sprite> pictures = GameContent.Numbered<Sprite>("vines");
                SpriteRenderer drawn = Draw(pictures[random.Next(pictures.Count)], "Plant", place + Vector2.up * 0.3f,
                    Between(0.6f, 1.3f), 82 + random.Next(6));
                float shade = Between(0.6f, 0.95f);
                drawn.color = new Color(shade, shade, shade);
            }

            SpriteRenderer Draw(Sprite picture, string material, Vector2 place, float size, int order)
            {
                var drawn = new GameObject(picture.name).AddComponent<SpriteRenderer>();
                drawn.transform.SetParent(parent, false);
                drawn.transform.position = place;
                drawn.transform.localScale = Vector3.one * size;
                drawn.sprite = picture;
                drawn.sharedMaterial = GameContent.Get<Material>(material);
                drawn.flipX = random.Next(2) == 0;
                drawn.sortingLayerName = "Characters";
                // Behind the fish unless it stands in front of the rock.
                drawn.sortingOrder = order > 100 ? order : order - 100;
                return drawn;
            }
        }
    }
}
