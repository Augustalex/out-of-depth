using System;
using System.Collections.Generic;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>The player as a leader: who follows, where each one swims, and what the others think.</summary>
    public sealed class Colony : MonoBehaviour
    {
        public const int MostFollowers = 40;
        const float PathInterval = 0.5f;

        readonly List<ColonyFish> followers = new();
        Rigidbody2D leader;
        Vector2 pathPlace;
        float nextPathTime;

        public static Colony Current { get; private set; }

        public IReadOnlyList<ColonyFish> Followers => followers;
        public PlayerController Player { get; private set; }
        public Vitals LeaderVitals { get; private set; }
        public Reputation Reputation { get; private set; }
        public LeaderLight Light { get; private set; }
        public Vector2 LeaderPosition => leader.position;
        public Vector2 LeaderVelocity => leader.linearVelocity;
        /// <summary>Where the leader is heading, turning slowly so that the followers don't swing around.</summary>
        public Vector2 Heading { get; private set; } = Vector2.right;
        /// <summary>The path finder's goal at the leader.</summary>
        public int LeaderGoal { get; private set; }
        /// <summary>A boulder or other thing that the followers have been told to attack.</summary>
        public Vitals Target { get; set; }

        public event Action<ColonyFish> Joined;
        /// <summary>A follower is gone, and whether it left by its own will.</summary>
        public event Action<ColonyFish, bool> Lost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public void Begin(PlayerController player)
        {
            Current = this;
            Player = player;
            leader = player.GetComponent<Rigidbody2D>();
            Reputation = new Reputation(this);
            LeaderVitals = player.GetComponent<Vitals>();
            Light = player.GetComponent<LeaderLight>();
            player.GetComponent<PlayerMouth>().Ate += OnAte;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (Player != null) Player.GetComponent<PlayerMouth>().Ate -= OnAte;
        }

        /// <summary>A new level: nobody came along.</summary>
        public void Arrive()
        {
            followers.Clear();
            Target = null;
            Reputation.Forget();
            pathPlace = LeaderPosition;
            LeaderGoal = PathFinder.Current.AddGoal(LeaderPosition);
        }

        public int Count(Role role)
        {
            int count = 0;
            foreach (ColonyFish fish in followers)
                if (fish.Species.Role == role) count++;
            return count;
        }

        internal void Join(ColonyFish fish)
        {
            if (followers.Contains(fish)) return;
            followers.Add(fish);
            Renumber();
            Joined?.Invoke(fish);
        }

        internal void Leave(ColonyFish fish, bool byItself)
        {
            if (!followers.Remove(fish)) return;
            Renumber();
            Lost?.Invoke(fish, byItself);
        }

        /// <summary>Everyone keeps its place among those with the same role.</summary>
        void Renumber()
        {
            int tanks = 0, fighters = 0, others = 0;
            foreach (ColonyFish fish in followers)
                fish.Slot = fish.Species.Role switch { Role.Tank => tanks++, Role.Fighter => fighters++, _ => others++ };
        }

        /// <summary>Where a follower belongs: tanks in front, fighters on the flanks and the rest behind.</summary>
        public Vector2 PlaceFor(ColonyFish fish)
        {
            Vector2 side = new(-Heading.y, Heading.x);
            int slot = fish.Slot;
            float flank = slot % 2 == 0 ? 1f : -1f;
            int row = slot / 2;
            Vector2 offset;
            switch (fish.Species.Role)
            {
                case Role.Tank:
                    float angle = (row + 0.5f) * 0.6f * flank;
                    offset = (Heading * Mathf.Cos(angle) + side * Mathf.Sin(angle)) * (5.6f + row * 0.6f);
                    break;
                case Role.Fighter:
                    offset = side * (flank * (3.8f + row * 0.7f)) - Heading * (row * 2.6f - 1f);
                    break;
                default:
                    float radius = 1.25f * Mathf.Sqrt(slot + 0.5f);
                    Vector2 around = new(Mathf.Cos(slot * 2.4f) * 1.35f, Mathf.Sin(slot * 2.4f));
                    offset = around * radius - Heading * (4f + radius * 0.7f);
                    break;
            }

            Vector2 place = LeaderPosition + offset;
            LevelMap map = LevelMap.Current;
            // In a tunnel they pull together.
            for (int i = 0; i < 4 && !(map.IsOpen(place, 0.8f) && map.CanSee(LeaderPosition, place)); i++)
            {
                offset = Vector2.Lerp(offset * 0.6f, -Heading * offset.magnitude * 0.6f, 0.35f);
                place = LeaderPosition + offset;
            }
            return place;
        }

        void OnAte(Edible food)
        {
            if (food.TryGetComponent(out ColonyFish fish)) Reputation.OnEaten(fish);
        }

        void Update()
        {
            if (LevelMap.Current == null || leader == null) return;
            Reputation.Update(Time.deltaTime);
            if (Target != null && Target.IsDead) Target = null;

            if (LeaderVelocity.sqrMagnitude > 1f)
            {
                Vector2 wanted = LeaderVelocity.normalized;
                // Never straight through zero when turning back.
                if (Vector2.Dot(wanted, Heading) < -0.9f) wanted += new Vector2(-Heading.y, Heading.x);
                Heading = Vector2.Lerp(Heading, wanted, 1f - Mathf.Exp(-2.2f * Time.deltaTime)).normalized;
            }

            if (Time.time < nextPathTime || Vector2.Distance(pathPlace, LeaderPosition) < 2f) return;
            nextPathTime = Time.time + PathInterval;
            pathPlace = LeaderPosition;
            PathFinder.Current.MoveGoal(LeaderGoal, pathPlace);
        }
    }
}
