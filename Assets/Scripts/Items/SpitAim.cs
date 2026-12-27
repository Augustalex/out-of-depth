using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>
    /// Where the player spits: exactly where the mouse is, or along the right stick. Without either it is the way it swims
    /// or looks, helped along towards a target.
    /// </summary>
    public static class SpitAim
    {
        const float Range = 22f;
        /// <summary>Most degrees from the way it aims to a target. Less for wild fish, which are not always meant.</summary>
        const float HelpWithEnemies = 45f, HelpWithWild = 26f;
        /// <summary>With the stick it aims by itself, and needs less of that.</summary>
        const float HelpWithStick = 15f;
        /// <summary>It can spit steeply up and down, but not backwards.</summary>
        const float Steepest = 75f;
        const float Step = 0.02f;
        /// <summary>Degrees that it aims past the mouse at most, to make up for falling and drifting.</summary>
        const float MostCorrection = 40f;
        const float DotSpacing = 1.15f;
        static readonly Color Chalk = new(0.95f, 0.9f, 0.84f);
        static readonly Color Gold = new(1f, 0.84f, 0.5f);

        /// <param name="carried">The speed that it gets from the player, on top of that of the shot.</param>
        /// <param name="huntsToo">Also helps with wild fish.</param>
        public static Vector2 Direction(PlayerController player, Vector2 from, Shot shot, Vector2 carried, bool huntsToo)
        {
            player.TryGetComponent(out PlayerAim pointing);
            if (pointing != null && pointing.Target is { } target) return Towards(target, from, shot, carried);
            Vector2? stick = pointing != null ? pointing.Stick : null;
            return Help(stick ?? Ahead(player), from, shot.Speed, huntsToo, stick.HasValue);
        }

        /// <summary>So that it flies through a place, in spite of gravity and of how the player is moving.</summary>
        static Vector2 Towards(Vector2 target, Vector2 from, Shot shot, Vector2 carried)
        {
            // In front of whoever is there and moving.
            if (Thrown.FindHit(target) is { } hit) target = Lead(hit, Vector2.Distance(from, hit.Position) / shot.Speed) + (target - hit.Position) * 0.5f;
            Vector2 path = target - from;
            float distance = path.magnitude;
            if (distance < 0.3f) return distance > 0.01f ? path / distance : Vector2.right;
            Vector2 straight = path / distance, across = new(-straight.y, straight.x);
            float turn = 0f;
            for (int tries = 0; tries < 5; tries++)
            {
                Vector2 aim = Quaternion.Euler(0f, 0f, turn) * straight;
                Vector2 velocity = aim * shot.Speed + carried, flown = Vector2.zero;
                while (Vector2.Dot(flown, straight) < distance && velocity.magnitude > Thrown.LeastSpeed && Vector2.Dot(velocity, straight) > 0f)
                    flown += Fly(ref velocity, shot);
                float covered = Mathf.Max(Vector2.Dot(flown, straight), 1f);
                turn = Mathf.Clamp(turn - Mathf.Atan2(Vector2.Dot(flown, across), covered) * Mathf.Rad2Deg, -MostCorrection, MostCorrection);
            }
            return Quaternion.Euler(0f, 0f, turn) * straight;
        }

        /// <summary>One step through the water, slowing down and falling.</summary>
        static Vector2 Fly(ref Vector2 velocity, Shot shot)
        {
            velocity = (velocity + Physics2D.gravity * (shot.Gravity * Step)) / (1f + shot.Damping * Step);
            return velocity * Step;
        }

        static Vector2 Ahead(PlayerController player)
        {
            Vector2 aim = player.Facing;
            Vector2 input = player.MoveInput;
            if (input.sqrMagnitude > 0.1f)
            {
                float off = Vector2.SignedAngle(aim, input);
                // It is about to turn around when that is behind it.
                if (Mathf.Abs(off) < 120f) aim = Quaternion.Euler(0f, 0f, Mathf.Clamp(off, -Steepest, Steepest)) * aim;
            }
            return aim;
        }

        /// <summary>Towards the best target near a direction, or else just there.</summary>
        static Vector2 Help(Vector2 aim, Vector2 from, float speed, bool huntsToo, bool isStick)
        {
            Vector2 best = aim;
            float bestWeight = float.MaxValue;
            foreach (Vitals other in Vitals.Active)
            {
                bool isWild = other.Side == Side.Wild;
                if (isWild && !huntsToo || !Thrown.CanHit(other)) continue;
                float distance = Mathf.Max(0f, other.Gap(from));
                if (distance > Range) continue;
                Vector2 place = Lead(other, distance / speed);
                float off = Vector2.Angle(aim, place - from);
                if (off > (isStick ? HelpWithStick : isWild ? HelpWithWild : HelpWithEnemies)) continue;
                float weight = (distance + 2f) * (1f + off / 25f) * (isWild ? 3f : 1f);
                if (weight >= bestWeight || LevelMap.Current is { } map && !map.CanSee(from, other.Position)) continue;
                bestWeight = weight;
                best = (place - from).normalized;
            }
            return best;
        }

        static Vector2 Lead(Vitals target, float time) =>
            target.TryGetComponent(out Rigidbody2D body) ? target.Position + body.linearVelocity * Mathf.Min(time, 0.6f) : target.Position;

        /// <summary>Dots along the way it will fly, for one frame. Friends get out of the way.</summary>
        public static void Draw(Vector2 from, Vector2 velocity, Shot shot, float power)
        {
            if (Hud.Current == null || Hud.Current.IsQuiet) return;
            LineOfFire.Aim(from, Trace(from, velocity, shot, Color.Lerp(Chalk, Gold, power)));
        }

        /// <summary>Where it will hit something, or be too slow to.</summary>
        public static Vector2 EndOf(Vector2 from, Vector2 velocity, Shot shot) => Trace(from, velocity, shot, null);

        /// <param name="colour">Of the dots, or null not to draw any.</param>
        static Vector2 Trace(Vector2 from, Vector2 velocity, Shot shot, Color? colour)
        {
            if (LevelMap.Current is not { } map) return from;
            float flown = 0f, nextDot = 0.8f;
            Vector2 place = from;
            while (velocity.magnitude > Thrown.LeastSpeed)
            {
                place += Fly(ref velocity, shot);
                flown += velocity.magnitude * Step;
                if (map.Distance(place) < 0.2f) break;
                if (Thrown.FindHit(place) is { } target)
                {
                    if (colour != null) Hud.Current.Mark("slot", target.Position, Mathf.Clamp(34f + target.Radius * 22f, 44f, 110f), Gold);
                    break;
                }
                if (colour is not { } dot || flown < nextDot) continue;
                nextDot += DotSpacing;
                dot.a = Mathf.Lerp(0.95f, 0.25f, flown / Range);
                Hud.Current.Mark("dot", place, Mathf.Lerp(14f, 7f, flown / Range), dot);
            }
            return place;
        }
    }
}
