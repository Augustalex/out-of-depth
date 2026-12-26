using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// A patch of plants that grow by themselves. When the player allows it, the followers feast there until they are
    /// full and well, or until nothing is left.
    /// </summary>
    public sealed class Pasture : Site
    {
        const float Spacing = 1.75f;
        const float GrowTime = 100f;
        const float BitesPerPlant = 18f;
        const float LeaveRange = 28f;
        /// <summary>Seconds without anyone eating before it is over.</summary>
        const float Patience = 2.5f;

        Plant[] plants;
        float lastBite;

        /// <summary>Something to eat, from 0 to 1.</summary>
        public sealed class Plant
        {
            public Vector2 Root { get; internal set; }
            public float Size { get; internal set; }
            public float Food { get; internal set; }
            public int Eaters { get; internal set; }
            internal Transform Drawing;
            internal SpriteRenderer Picture;
            internal float Shake;

            public Vector2 Top => Root + Vector2.up * (0.5f + 0.8f * Size * Food);
            public bool HasFood => Food >= 1f / BitesPerPlant;
        }

        /// <summary>Where the followers are feasting now, or null.</summary>
        public static Pasture Open { get; private set; }

        public override string Icon => "icon_leaf";

        /// <summary>How much there is to eat, from 0 to 1.</summary>
        public float Food
        {
            get
            {
                float sum = 0f;
                foreach (Plant plant in plants) sum += plant.Food;
                return sum / plants.Length;
            }
        }

        public bool HasFood => System.Array.Exists(plants, plant => plant.HasFood);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetFeast() => Open = null;

        public static Pasture Create(Transform parent, Vector2 place, string crop, int size)
        {
            var pasture = new GameObject("Pasture").AddComponent<Pasture>();
            pasture.transform.SetParent(parent, false);
            pasture.Place(place, 3f);
            pasture.Grow(crop, size * 2);
            return pasture;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Open == this) Open = null;
        }

        void Grow(string crop, int count)
        {
            LevelMap map = LevelMap.Current;
            plants = new Plant[count];
            for (int i = 0; i < count; i++)
            {
                float x = Ground.x + (i - (count - 1) * 0.5f) * Spacing + Random.Range(-0.3f, 0.3f);
                Vector2 root = map.FloorBelow(new Vector2(x, Ground.y + 3f));
                if (i % 2 == 0)
                {
                    SpriteRenderer soil = Pictures.Add(transform, "bed", root + Vector2.up * 0.2f, 0.5f, 102);
                    Vector2 normal = map.AwayFromRock(root);
                    soil.transform.rotation = Quaternion.Euler(0f, 0f, -Mathf.Asin(Mathf.Clamp(normal.x, -0.6f, 0.6f)) * Mathf.Rad2Deg);
                }
                SpriteRenderer picture = Pictures.Add(transform, "pod_" + crop, root, 1f, 100 + i % 2);
                plants[i] = new Plant { Root = root, Food = 1f, Size = Random.Range(1.05f, 1.5f), Picture = picture, Drawing = picture.transform };
            }
        }

        /// <summary>Lets everyone eat here, or tells them to stop.</summary>
        public bool ToggleFeast()
        {
            if (Open == this)
            {
                Open = null;
                return true;
            }
            if (!HasFood) return false;
            Open = this;
            lastBite = Time.time + Patience;
            Splash.Ring(Middle, 9f, new Color(0.8f, 1f, 0.6f, 0.6f), 0.8f);
            return true;
        }

        /// <summary>The best plant for a fish: close by, and not crowded.</summary>
        public Plant Serve(Vector2 from)
        {
            Plant best = null;
            float bestWeight = float.MaxValue;
            foreach (Plant plant in plants)
            {
                float weight = Vector2.Distance(plant.Root, from) + plant.Eaters * 4f;
                if (!plant.HasFood || weight >= bestWeight) continue;
                best = plant;
                bestWeight = weight;
            }
            return best;
        }

        public void Bite(Plant plant)
        {
            plant.Food = Mathf.Max(0f, plant.Food - 1f / BitesPerPlant);
            plant.Shake = 1f;
            lastBite = Time.time;
        }

        void Update()
        {
            bool isOpen = Open == this;
            if (isOpen && (!HasFood || Time.time > lastBite + Patience
                           || Vector2.Distance(Colony.Current.LeaderPosition, Middle) > LeaveRange)) Open = null;
            for (int i = 0; i < plants.Length; i++)
            {
                Plant plant = plants[i];
                if (!isOpen) plant.Food = Mathf.Min(1f, plant.Food + Time.deltaTime / GrowTime);
                plant.Shake = Mathf.MoveTowards(plant.Shake, 0f, Time.deltaTime * 3f);
                float size = plant.Size * Mathf.Lerp(0.22f, 1f, plant.Food);
                float breathe = 1f + 0.04f * Mathf.Sin(Time.time * 2.2f + i) + 0.14f * plant.Shake * Mathf.Sin(Time.time * 38f);
                plant.Drawing.localScale = new Vector3(size / breathe, size * breathe, 1f);
                plant.Drawing.position = plant.Root + Vector2.up * (0.3f + 0.62f * size);
                plant.Drawing.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f + i * 1.7f) * 7f);
                plant.Picture.color = Color.Lerp(new Color(0.55f, 0.6f, 0.5f), Color.white, plant.Food * 1.5f);
            }
        }
    }
}
