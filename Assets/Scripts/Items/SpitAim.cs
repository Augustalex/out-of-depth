using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>Where the player spits: the way it swims or looks, helped along towards a target.</summary>
    public static class SpitAim
    {
        const float Range = 22f;
        /// <summary>Most degrees from the way it aims to a target. Less for wild fish, which are not always meant.</summary>
        const float HelpWithEnemies = 45f, HelpWithWild = 26f;
        /// <summary>It can spit steeply up and down, but not backwards.</summary>
        const float Steepest = 75f;
        const float Step = 0.02f;
        const float DotSpacing = 1.15f;
        static readonly Color Chalk = new(0.95f, 0.9f, 0.84f);
        static readonly Color Gold = new(1f, 0.84f, 0.5f);

        /// <param name="speed">Used to aim in front of what is moving.</param>
        /// <param name="huntsToo">Also helps with wild fish.</param>
        public static Vector2 Direction(PlayerController player, Vector2 from, float speed, bool huntsToo)
        {
            Vector2 aim = player.Facing;
            Vector2 input = player.MoveInput;
            if (input.sqrMagnitude > 0.1f)
            {
                float off = Vector2.SignedAngle(aim, input);
                // It is about to turn around when that is behind it.
                if (Mathf.Abs(off) < 120f) aim = Quaternion.Euler(0f, 0f, Mathf.Clamp(off, -Steepest, Steepest)) * aim;
            }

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
                if (off > (isWild ? HelpWithWild : HelpWithEnemies)) continue;
                float weight = (distance + 2f) * (1f + off / 25f) * (isWild ? 3f : 1f);
                if (weight >= bestWeight || LevelMap.Current is { } map && !map.CanSee(from, other.Position)) continue;
                bestWeight = weight;
                best = (place - from).normalized;
            }
            return best;
        }

        static Vector2 Lead(Vitals target, float time) =>
            target.TryGetComponent(out Rigidbody2D body) ? target.Position + body.linearVelocity * Mathf.Min(time, 0.6f) : target.Position;

        /// <summary>Dots along the way it will fly, for one frame.</summary>
        public static void Draw(Vector2 from, Vector2 velocity, Shot shot, float power)
        {
            if (Hud.Current == null || Hud.Current.IsQuiet || LevelMap.Current is not { } map) return;
            Color colour = Color.Lerp(Chalk, Gold, power);
            float flown = 0f, nextDot = 0.8f;
            Vector2 place = from;
            while (velocity.magnitude > Thrown.LeastSpeed)
            {
                velocity = (velocity + Physics2D.gravity * (shot.Gravity * Step)) / (1f + shot.Damping * Step);
                place += velocity * Step;
                flown += velocity.magnitude * Step;
                if (map.Distance(place) < 0.2f) return;
                if (Thrown.FindHit(place) is { } target)
                {
                    Hud.Current.Mark("slot", target.Position, Mathf.Clamp(34f + target.Radius * 22f, 44f, 110f), Gold);
                    return;
                }
                if (flown < nextDot) continue;
                nextDot += DotSpacing;
                colour.a = Mathf.Lerp(0.95f, 0.25f, flown / Range);
                Hud.Current.Mark("dot", place, Mathf.Lerp(14f, 7f, flown / Range), colour);
            }
        }
    }
}
