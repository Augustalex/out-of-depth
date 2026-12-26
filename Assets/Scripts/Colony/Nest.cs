using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>
    /// A shell, a boot or a pot to live in. Followers that are told to stay here move in, and two or more raise young,
    /// who follow the player on the next visit.
    /// </summary>
    public sealed class Nest : Site
    {
        const float BirthTime = 34f;
        const float RansackTime = 9f;

        readonly List<ColonyFish> crew = new();
        readonly List<ColonyFish> young = new();
        Transform house;
        float houseSize;
        Vector2 door;
        float bounce;
        float ransacked;

        public override string Icon => "icon_home";

        /// <summary>Those who live here.</summary>
        public IReadOnlyList<ColonyFish> Crew => crew;
        public int Places { get; private set; }
        public bool IsInUse => crew.Count > 0;
        public bool IsFull => crew.Count >= Places;
        /// <summary>Raiders are at it, or were just now.</summary>
        public bool IsUnderAttack => ransacked > 0f;
        /// <summary>How close the next birth is, from 0 to 1.</summary>
        public float Expecting { get; private set; }
        /// <summary>Taken from the raiders. The player can wake up there even when nobody lives in it.</summary>
        public bool IsConquered { get; set; }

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

        /// <summary>Lets a fish live here, if there is room for it.</summary>
        public bool TakeIn(ColonyFish fish)
        {
            if (IsFull || fish.IsBaby) return false;
            fish.MoveInto(this);
            crew.Add(fish);
            return true;
        }

        internal void Forget(ColonyFish fish) => crew.Remove(fish);

        /// <summary>Raiders tear it apart. When they are done, whoever lived here is hurt and has to start over.</summary>
        public void Ransack(float seconds)
        {
            ransacked += seconds + Time.deltaTime;
            if (ransacked < RansackTime) return;
            ransacked = 0f;
            Expecting = 0f;
            bounce = 1f;
            Sounds.Play("debris", Middle);
            foreach (ColonyFish fish in new List<ColonyFish>(crew)) fish.Vitals.TakeHit(2f, null, Ground);
        }

        void Update()
        {
            ransacked = Mathf.Max(0f, ransacked - Time.deltaTime * 0.5f);
            bounce = Mathf.MoveTowards(bounce, 0f, Time.deltaTime * 2f);
            house.localScale = new Vector3(1f + 0.09f * Mathf.Sin(bounce * 12f) * bounce, 1f - 0.09f * Mathf.Sin(bounce * 12f) * bounce, 1f)
                * houseSize;
            young.RemoveAll(fish => fish == null || fish.State != Life.Nesting);

            Breed();
            if (Vector2.Distance(Colony.Current.LeaderPosition, Middle) < Reach) WelcomeYoung();
        }

        void Breed()
        {
            if (crew.Count < 2 || young.Count >= Places || IsUnderAttack) return;
            Expecting += Time.deltaTime / BirthTime * (1f + 0.35f * (crew.Count - 2));
            if (Expecting < 1f) return;
            Expecting = 0f;

            ColonyFish parent = crew[Random.Range(0, crew.Count)];
            ColonyFish child = ColonyFish.Spawn(parent.Species.Name, door, Life.Nesting, Middle, 3.5f, transform.parent);
            child.BeBorn();
            child.Think("icon_heart");
            young.Add(child);
            bounce = 1f;
            Sounds.Play("pop", door, 0.7f, 1.3f);
        }

        void WelcomeYoung()
        {
            foreach (ColonyFish child in new List<ColonyFish>(young))
                if (Colony.Current.Followers.Count < Colony.MostFollowers) child.Follow();
        }
    }
}
