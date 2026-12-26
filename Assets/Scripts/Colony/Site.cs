using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>A place on the ground that matters to the colony: food or a home.</summary>
    public abstract class Site : MonoBehaviour
    {
        /// <summary>How close the player has to be to use it.</summary>
        public const float Reach = 9f;

        static readonly List<Site> all = new();

        public static IReadOnlyList<Site> All => all;

        public Vector2 Ground { get; private set; }
        /// <summary>In the water above it.</summary>
        public Vector2 Middle { get; private set; }
        /// <summary>The path finder's goal here.</summary>
        public int Goal { get; private set; }
        public abstract string Icon { get; }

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

        public static T Nearest<T>(Vector2 place, float range) where T : Site
        {
            T best = null;
            foreach (Site site in all)
            {
                if (site is not T candidate) continue;
                float distance = Vector2.Distance(site.Middle, place);
                if (distance >= range) continue;
                best = candidate;
                range = distance;
            }
            return best;
        }
    }
}
