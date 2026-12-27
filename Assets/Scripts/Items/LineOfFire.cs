using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// The way that the next shot will fly, and the one that was just fired. Friends clear out of it, and wild fish that
    /// it comes past swim off.
    /// </summary>
    public static class LineOfFire
    {
        /// <summary>How far friends keep their skin from it, and how far they go when they are too close.</summary>
        const float Clearance = 1f, Aside = 1.9f;
        /// <summary>Whoever is around the target makes room too.</summary>
        const float Beyond = 1.5f;
        const float AimLasts = 0.2f, ShotLasts = 0.7f;
        /// <summary>Wild fish this close to a shot get scared.</summary>
        const float ScareRange = 4f;

        struct Lane
        {
            public Vector2 From, To;
            public float Until;
        }

        static Lane aim, shot;

        /// <summary>Counts the shots, so that everyone can jump aside once for each.</summary>
        public static int Shots { get; private set; }
        public static bool IsShotFlying => Time.time < shot.Until;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            aim = shot = default;
            Shots = 0;
        }

        /// <summary>The player is aiming along here. Has to be called every frame.</summary>
        public static void Aim(Vector2 from, Vector2 to) => aim = Make(from, to, AimLasts);

        public static void Fire(Vector2 from, Vector2 to)
        {
            shot = Make(from, to, ShotLasts);
            Shots++;
            foreach (ColonyFish fish in ColonyFish.All)
            {
                float gap = Vector2.Distance(Closest(shot, fish.Position), fish.Position) - fish.Species.Radius;
                // Those that it is going to hit didn't see it coming.
                if (gap > 0.4f && gap < ScareRange) fish.Startle(Closest(shot, fish.Position));
            }
        }

        static Lane Make(Vector2 from, Vector2 to, float lasts) =>
            new() { From = from, To = to + (to - from).normalized * Beyond, Until = Time.time + lasts };

        /// <summary>Whether someone is in the way, and where it could go instead.</summary>
        /// <param name="favourite">Which side it takes when it is right in the middle: 1 or -1.</param>
        public static bool IsBlockedBy(Vector2 place, float radius, int favourite, out Vector2 goal)
        {
            goal = place;
            return IsShotFlying && IsBlockedBy(shot, place, radius, favourite, ref goal)
                || Time.time < aim.Until && IsBlockedBy(aim, place, radius, favourite, ref goal);
        }

        static bool IsBlockedBy(in Lane lane, Vector2 place, float radius, int favourite, ref Vector2 goal)
        {
            Vector2 closest = Closest(lane, place), offset = place - closest;
            if (offset.magnitude > radius + Clearance) return false;
            Vector2 along = (lane.To - lane.From).normalized, side = new(-along.y, along.x);
            float across = Vector2.Dot(offset, side);
            side *= Mathf.Abs(across) > 0.3f ? Mathf.Sign(across) : favourite;
            goal = closest + side * (radius + Aside);
            Vector2 other = closest - side * (radius + Aside);
            if (LevelMap.Current is { } map && !map.IsOpen(goal, 0.4f) && map.IsOpen(other, 0.4f)) goal = other;
            return true;
        }

        static Vector2 Closest(in Lane lane, Vector2 place)
        {
            Vector2 way = lane.To - lane.From;
            return lane.From + way * Mathf.Clamp01(Vector2.Dot(place - lane.From, way) / Mathf.Max(way.sqrMagnitude, 0.01f));
        }
    }
}
