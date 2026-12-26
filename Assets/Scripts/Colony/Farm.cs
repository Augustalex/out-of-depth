using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>A bed of plants. It only grows while somebody works there. Bite open what is ripe to feed the others.</summary>
    public sealed class Farm : Site
    {
        const float Spacing = 2.3f;

        static readonly Dictionary<string, (float time, int crumbs)> Crops = new()
        {
            ["kelp"] = (38f, 4), ["lettuce"] = (34f, 4), ["glowcap"] = (48f, 6), ["tubes"] = (52f, 7),
        };

        string crop;
        float growTime;
        int crumbs;
        Bed[] beds;

        sealed class Bed
        {
            public Vector2 Place;
            public float Growth;
            public SpriteRenderer Pod;
            public bool IsRipe;
        }

        public override string Icon => "icon_leaf";
        public override string Offer => "put to work";
        protected override Life CrewLife => Life.Working;

        public int Ripe
        {
            get
            {
                int ripe = 0;
                foreach (Bed bed in beds)
                    if (bed.IsRipe) ripe++;
                return ripe;
            }
        }

        public static Farm Create(Transform parent, Vector2 place, string crop, int places)
        {
            var farm = new GameObject("Farm").AddComponent<Farm>();
            farm.transform.SetParent(parent, false);
            farm.crop = crop;
            (farm.growTime, farm.crumbs) = Crops[crop];
            farm.Places = places;
            farm.Place(place, 3f);
            farm.Plant();
            return farm;
        }

        void Plant()
        {
            LevelMap map = LevelMap.Current;
            beds = new Bed[Places];
            for (int i = 0; i < Places; i++)
            {
                float x = Ground.x + (i - (Places - 1) * 0.5f) * Spacing;
                Vector2 floor = map.FloorBelow(new Vector2(x, Ground.y + 2.5f));
                SpriteRenderer soil = Pictures.Add(transform, "bed", floor + Vector2.up * 0.25f, 0.42f, 102);
                Vector2 normal = map.AwayFromRock(floor);
                soil.transform.rotation = Quaternion.Euler(0f, 0f, -Mathf.Asin(Mathf.Clamp(normal.x, -0.6f, 0.6f)) * Mathf.Rad2Deg);
                beds[i] = new Bed { Place = floor };
                Sprout(beds[i]);
                // The first ones have grown by themselves, to show what this place is.
                if (i == 0) beds[i].Growth = 0.99f;
            }
        }

        void Sprout(Bed bed)
        {
            bed.Growth = 0f;
            bed.IsRipe = false;
            bed.Pod = Pictures.Add(transform, "pod_" + crop, bed.Place + Vector2.up * 0.9f, 0.01f, 101);
        }

        void Ripen(Bed bed)
        {
            bed.IsRipe = true;
            GameObject pod = bed.Pod.gameObject;
            var body = pod.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            pod.AddComponent<CircleCollider2D>().isTrigger = true;
            var food = pod.AddComponent<Edible>();
            food.BreaksWhenBitten = true;
            food.onEaten = new UnityEngine.Events.UnityEvent();
            food.onEaten.AddListener(() =>
            {
                Crumb.Scatter(bed.Place + Vector2.up, crumbs, transform.parent);
                Sounds.Play("harvest", bed.Place);
                Splash.Ring(bed.Place + Vector2.up, 2.5f, new Color(0.8f, 1f, 0.6f, 0.5f));
                Sprout(bed);
            });
            if (crop == "glowcap") return;
            Sounds.Play("pop", bed.Place, 0.4f);
        }

        protected override bool Suits(ColonyFish fish) => fish.Species.Role is Role.Worker or Role.Bait;

        protected override void Ruin()
        {
            foreach (Bed bed in beds)
            {
                Destroy(bed.Pod.gameObject);
                Sprout(bed);
            }
        }

        protected override void Update()
        {
            base.Update();
            float work = Crew.Count == 0 ? 0f : Time.deltaTime / growTime * Crew.Count / Places * 1.5f;
            for (int i = 0; i < beds.Length; i++)
            {
                Bed bed = beds[i];
                if (bed.Pod == null) continue;
                if (!bed.IsRipe)
                {
                    bool isShown = i == 0 && bed.Growth > 0.98f;
                    bed.Growth = Mathf.Min(1f, bed.Growth + (isShown ? 1f : work * (1f + 0.25f * Mathf.Sin(i * 2.1f))));
                    if (bed.Growth >= 1f) Ripen(bed);
                }
                float size = Mathf.Lerp(0.18f, 1f, bed.Growth);
                float breathe = bed.IsRipe ? 1f + 0.05f * Mathf.Sin(Time.time * 2.5f + i) : 1f;
                bed.Pod.transform.localScale = new Vector3(size / breathe, size * breathe, 1f);
                bed.Pod.transform.position = bed.Place + Vector2.up * (0.35f + 0.62f * size);
                bed.Pod.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f + i * 1.7f) * 7f);
                bed.Pod.color = Color.Lerp(new Color(0.55f, 0.6f, 0.5f), Color.white, bed.Growth);
            }
        }
    }
}
