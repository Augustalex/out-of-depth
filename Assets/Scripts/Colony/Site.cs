using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>A place where followers can stay: a farm or a home.</summary>
    public abstract class Site : MonoBehaviour
    {
        /// <summary>How close the player has to be to give orders.</summary>
        public const float Reach = 8f;
        const int MostGuards = 6;
        const float RansackTime = 9f;

        static readonly List<Site> all = new();

        readonly List<ColonyFish> crew = new();
        readonly List<ColonyFish> guards = new();
        float ransacked;

        public static IReadOnlyList<Site> All => all;

        public IReadOnlyList<ColonyFish> Crew => crew;
        public IReadOnlyList<ColonyFish> Guards => guards;
        public int Places { get; protected set; } = 3;
        public Vector2 Ground { get; private set; }
        /// <summary>In the water above it.</summary>
        public Vector2 Middle { get; private set; }
        /// <summary>The path finder's goal here.</summary>
        public int Goal { get; private set; }
        public bool IsInUse => crew.Count > 0 || guards.Count > 0;
        public bool IsFull => crew.Count >= Places;
        /// <summary>Raiders are at it, or were just now.</summary>
        public bool IsUnderAttack => ransacked > 0f;

        public abstract string Icon { get; }
        /// <summary>What the player is asked to do here, such as "put to work".</summary>
        public abstract string Offer { get; }
        protected abstract Life CrewLife { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        protected void Place(Vector2 position, float height)
        {
            Ground = LevelMap.Current.FloorBelow(position);
            transform.position = Ground;
            Middle = LevelMap.Current.NearestOpen(Ground + Vector2.up * height, 1.6f);
            Goal = PathFinder.Current.AddGoal(Middle);
            all.Add(this);
        }

        protected virtual void OnDestroy() => all.Remove(this);

        public static Site Nearest(Vector2 place, float range)
        {
            Site best = null;
            foreach (Site site in all)
            {
                float distance = Vector2.Distance(site.Middle, place);
                if (distance >= range) continue;
                best = site;
                range = distance;
            }
            return best;
        }

        protected abstract bool Suits(ColonyFish fish);

        /// <summary>The follower that would take the next free place, or null.</summary>
        public ColonyFish NextWorker() => IsFull ? null : Closest(Suits);

        public ColonyFish NextGuard() =>
            guards.Count >= MostGuards ? null : Closest(fish => fish.Species.Role is Role.Fighter or Role.Tank);

        ColonyFish Closest(System.Predicate<ColonyFish> suits)
        {
            ColonyFish best = null;
            float bestDistance = float.MaxValue;
            foreach (ColonyFish fish in Colony.Current.Followers)
            {
                // Workers before bait, which is better off as food.
                float distance = Vector2.Distance(fish.Position, Middle) + (fish.Species.Role == Role.Bait ? 100f : 0f);
                if (distance >= bestDistance || !suits(fish)) continue;
                best = fish;
                bestDistance = distance;
            }
            return best;
        }

        public bool SettleNext()
        {
            if (NextWorker() is not { } fish) return false;
            fish.Settle(this, CrewLife);
            crew.Add(fish);
            return true;
        }

        public bool PostGuard()
        {
            if (NextGuard() is not { } fish) return false;
            fish.Settle(this, Life.Guarding);
            guards.Add(fish);
            return true;
        }

        /// <summary>Everyone here follows the player again.</summary>
        public int Recall()
        {
            var called = new List<ColonyFish>(crew);
            called.AddRange(guards);
            foreach (ColonyFish fish in called) fish.Follow();
            return called.Count;
        }

        internal void Forget(ColonyFish fish)
        {
            crew.Remove(fish);
            guards.Remove(fish);
        }

        /// <summary>Raiders tear it apart. When they are done, whoever lived here is on its own.</summary>
        public void Ransack(float seconds)
        {
            ransacked += seconds + Time.deltaTime;
            if (ransacked < RansackTime) return;
            ransacked = 0f;
            Ruin();
            Sounds.Play("debris", Middle);
            foreach (ColonyFish fish in new List<ColonyFish>(crew)) fish.Vitals.TakeHit(2f, null, Ground);
        }

        protected abstract void Ruin();

        protected virtual void Update() => ransacked = Mathf.Max(0f, ransacked - Time.deltaTime * 0.5f);
    }
}
