using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>A shell, a boot or a pot to live in. Two or more fish raise young there, and the player can rest.</summary>
    public sealed class Nest : Site
    {
        const float BirthTime = 34f;
        const float RestTime = 7f;
        const float VisitRange = 9f;

        readonly List<ColonyFish> young = new();
        Transform house;
        float houseSize;
        Vector2 door;
        float expecting;
        float rested;
        float bounce;

        public override string Icon => "icon_home";
        public override string Offer => "settle here";
        protected override Life CrewLife => Life.Nesting;

        /// <summary>How close the next birth is, from 0 to 1.</summary>
        public float Expecting => expecting;
        /// <summary>How close the player is to getting a life back, from 0 to 1.</summary>
        public float Rested => rested / RestTime;

        /// <summary>Taken from the raiders. The player can wake up there even when nobody lives in it.</summary>
        public bool IsConquered { get; set; }

        public static event System.Action<Nest> Born;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetListeners() => Born = null;

        public static Nest Create(Transform parent, Vector2 place, string kind, int places)
        {
            var nest = new GameObject("Home").AddComponent<Nest>();
            nest.transform.SetParent(parent, false);
            nest.Places = places;
            nest.Place(place, 4f);
            nest.Build(kind);
            return nest;
        }

        void Build(string kind)
        {
            // Picture, size, height of its middle above the ground, tilt, and where the opening is.
            (string picture, float size, float height, float tilt, Vector2 opening) = kind switch
            {
                "boot" => ("item_shoe", 1.25f, 1.55f, -8f, new Vector2(-1.4f, 1.6f)),
                "pot" => ("item_pot", 1.15f, 1.5f, 24f, new Vector2(1.2f, 1.7f)),
                _ => ("home_shell", 0.86f, 2.05f, 0f, new Vector2(-1.6f, -0.9f)),
            };
            Vector2 normal = LevelMap.Current.AwayFromRock(Ground);
            SpriteRenderer drawn = Pictures.Add(transform, picture, Ground + Vector2.up * height, size, 99);
            house = drawn.transform;
            houseSize = size;
            house.rotation = Quaternion.Euler(0f, 0f, tilt - normal.x * 25f);
            door = Ground + Vector2.up * height + opening;
        }

        protected override bool Suits(ColonyFish fish) => !fish.IsBaby;

        protected override void Ruin()
        {
            expecting = 0f;
            bounce = 1f;
        }

        protected override void Update()
        {
            base.Update();
            bounce = Mathf.MoveTowards(bounce, 0f, Time.deltaTime * 2f);
            house.localScale = new Vector3(1f + 0.09f * Mathf.Sin(bounce * 12f) * bounce, 1f - 0.09f * Mathf.Sin(bounce * 12f) * bounce, 1f)
                * houseSize;
            young.RemoveAll(fish => fish == null || fish.State != Life.Nesting);

            Breed();
            Colony colony = Colony.Current;
            bool isVisited = Vector2.Distance(colony.LeaderPosition, Middle) < VisitRange;
            if (isVisited) WelcomeYoung();
            Rest(isVisited && IsInUse && !IsUnderAttack);
        }

        void Breed()
        {
            if (Crew.Count < 2 || young.Count >= Places || IsUnderAttack) return;
            expecting += Time.deltaTime / BirthTime * (1f + 0.35f * (Crew.Count - 2));
            if (expecting < 1f) return;
            expecting = 0f;

            ColonyFish parent = Crew[Random.Range(0, Crew.Count)];
            ColonyFish child = ColonyFish.Spawn(parent.Species.Name, door, Life.Nesting, Middle, 3.5f, transform.parent);
            child.BeBorn();
            child.Think("icon_heart");
            young.Add(child);
            bounce = 1f;
            Sounds.Play("pop", door, 0.7f, 1.3f);
            Born?.Invoke(this);
        }

        void WelcomeYoung()
        {
            foreach (ColonyFish child in new List<ColonyFish>(young))
                if (Colony.Current.Followers.Count < Colony.MostFollowers) child.Follow();
        }

        void Rest(bool isResting)
        {
            var health = Colony.Current.Player.GetComponent<PlayerHealth>();
            if (!isResting || !health.CanHeal)
            {
                rested = 0f;
                return;
            }
            rested += Time.deltaTime;
            if (rested < RestTime) return;
            rested = 0f;
            health.Heal();
            Splash.Ring(Colony.Current.LeaderPosition, 4f, new Color(1f, 0.8f, 0.5f, 0.6f));
            Sounds.Play("charm", 0.5f);
        }
    }
}
