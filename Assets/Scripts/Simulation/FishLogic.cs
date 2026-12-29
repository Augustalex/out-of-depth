using LightSnack.Levels;
using Unity.Entities;
using Unity.Mathematics;

namespace LightSnack.Simulation
{
    public struct Neighbour
    {
        public Entity Entity;
        public float2 Position;
        public CreatureKind Kind;
    }

    /// <summary>Everything a fish noticed around it during one decision.</summary>
    public struct Perception
    {
        public bool SeesThreat;
        public bool SeesAttraction;
        public bool IsCrowded;
        public float2 Threat;
        public float2 Attraction;
        public float2 Separation;
        public float ThreatDistanceSq;
        public float AttractionDistanceSq;

        /// <summary>Hunters go for somebody else, unless the player is closer by far.</summary>
        const float PlayerLast = 9f;

        public static Perception Empty => new()
        {
            ThreatDistanceSq = float.MaxValue,
            AttractionDistanceSq = float.MaxValue,
        };

        public void Consider(in FishSenses senses, float2 self, in Neighbour other)
        {
            float2 away = self - other.Position;
            float distanceSq = math.lengthsq(away);

            if ((other.Kind & senses.FleeFrom) != 0)
            {
                if (distanceSq < senses.FleeRange * senses.FleeRange && distanceSq < ThreatDistanceSq)
                {
                    SeesThreat = true;
                    Threat = other.Position;
                    ThreatDistanceSq = distanceSq;
                }
            }
            else if ((other.Kind & senses.AttractedTo) != 0)
            {
                // Whoever follows the player is in the way.
                float reluctance = (other.Kind & CreatureKind.Player) != 0 ? distanceSq * PlayerLast : distanceSq;
                if (distanceSq < senses.AttractionRange * senses.AttractionRange && reluctance < AttractionDistanceSq)
                {
                    SeesAttraction = true;
                    Attraction = other.Position;
                    AttractionDistanceSq = reluctance;
                }
            }
            else if ((other.Kind & senses.Avoid) != 0 && distanceSq < senses.AvoidRange * senses.AvoidRange)
            {
                float closeness = 1f - math.sqrt(distanceSq) / senses.AvoidRange;
                Separation += math.normalizesafe(away) * (closeness * closeness);
                IsCrowded = true;
            }
        }
    }

    /// <summary>
    /// The fish's behaviour as plain functions, so the jobs stay thin and the rules can be unit tested.
    /// </summary>
    public static class FishLogic
    {
        const float FleeLookAhead = 4.5f;
        const float AvoidLookAhead = 1f;
        const float RockClearance = 1.6f;
        const float GiveWaySpeed = 9f;
        public const float LeaveRangeFactor = 1.1f;

        /// <summary>Priority: flee, then keep distance, then approach something tasty, then wander.</summary>
        public static void Decide(in FishSenses senses, in FishMotor motor, float2 position, in Perception seen,
            double now, ref FishBrain brain)
        {
            if (seen.SeesThreat)
            {
                float2 escape = math.normalizesafe(position - seen.Threat, brain.WanderHeading);
                escape = math.normalizesafe(escape + seen.Separation, escape);

                brain.Behaviour = FishBehaviour.Fleeing;
                brain.Target = position + escape * FleeLookAhead;

                bool isClose = seen.ThreatDistanceSq < senses.DashRange * senses.DashRange;
                if (isClose && now >= brain.DashReadyTime)
                {
                    brain.DashHeading = escape;
                    brain.DashEndTime = now + motor.DashDuration;
                    brain.DashReadyTime = now + motor.DashCooldown;
                }
            }
            else if (seen.IsCrowded)
            {
                brain.Behaviour = FishBehaviour.AvoidingCollision;
                brain.Target = position + math.normalizesafe(seen.Separation, brain.WanderHeading) * AvoidLookAhead;
            }
            else if (seen.SeesAttraction)
            {
                brain.Behaviour = FishBehaviour.Attracted;
                brain.Target = seen.Attraction;
            }
            else
            {
                brain.Behaviour = FishBehaviour.Wandering;
            }
        }

        public static float2 Steer(in FishMotor motor, float2 position, float2 velocity, double now, float deltaTime,
            ref FishBrain brain)
        {
            bool isDashing = brain.IsDashing(now);
            float2 desired = isDashing
                ? brain.DashHeading * motor.DashSpeed
                : DesiredSwimVelocity(motor, position, now, ref brain);
            brain.Wanted = desired;
            if (!isDashing) desired *= 1f - brain.Restraint;

            bool isSlowingDown = math.lengthsq(desired) < math.lengthsq(velocity);
            float acceleration = isDashing ? motor.Acceleration * 2f : motor.Acceleration;
            float smoothTime = 1f / math.max(isSlowingDown ? motor.Deceleration : acceleration, 0.01f);
            return SmoothDamp(velocity, desired, ref brain.SmoothVelocity, smoothTime, deltaTime);
        }

        /// <summary>Speeds up towards what it wants, bending off before it swims into rock.</summary>
        public static float2 SteerErrand(in FishMotor motor, in Errand errand, in Waters waters,
            in Leader leader, float2 position, float2 velocity, double now, float deltaTime, ref FishBrain brain)
        {
            bool isDashing = brain.IsDashing(now);
            float2 desired = isDashing ? brain.DashHeading * motor.DashSpeed : ErrandVelocity(motor, errand, waters, position, now, ref brain);
            if (!isDashing) desired += brain.Separation * math.max(errand.Speed, motor.IdleSpeed) * 0.8f;
            desired = GiveWay(leader, errand.Berth, position, desired);
            if (waters.IsLevel) desired = KeepOffRock(waters, position, desired);
            if (errand.Kind == ErrandKind.Wander) brain.WanderHeading = math.normalizesafe(desired, brain.WanderHeading);
            brain.Wanted = desired;

            bool isSlowingDown = math.lengthsq(desired) < math.lengthsq(velocity);
            float smoothTime = 1f / math.max(isDashing ? motor.Acceleration * 3f : isSlowingDown ? motor.Deceleration : motor.Acceleration, 0.01f);
            return SmoothDamp(velocity, desired, ref brain.SmoothVelocity, smoothTime, deltaTime);
        }

        static float2 ErrandVelocity(in FishMotor motor, in Errand errand, in Waters waters, float2 position, double now,
            ref FishBrain brain)
        {
            float2 toTarget = errand.Target - position;
            float distance = math.length(toTarget);
            switch (errand.Kind)
            {
                case ErrandKind.Wander:
                    if (now >= brain.NextWanderTime)
                    {
                        float2 heading = brain.Random.NextFloat2Direction() * new float2(1f, 0.55f);
                        // The further out it is, the more it wants back.
                        heading += math.normalizesafe(toTarget) * math.saturate(distance / math.max(errand.Radius, 1f) - 0.35f) * 2.2f;
                        brain.WanderHeading = math.normalizesafe(heading, new float2(1f, 0f));
                        brain.NextWanderTime = now + motor.WanderInterval * brain.Random.NextFloat(0.4f, 1.2f);
                    }
                    return brain.WanderHeading * errand.Speed;
                case ErrandKind.Go:
                    return math.normalizesafe(toTarget) * errand.Speed * math.saturate((distance - errand.Radius) / 1.5f);
                case ErrandKind.Path:
                    return waters.WayTo(errand.Goal, position) * errand.Speed;
                default:
                    return 0f;
            }
        }

        /// <summary>
        /// Keeps out of the player's way, and most of all away from its mouth: never closer, and aside when it comes.
        /// </summary>
        public static float2 GiveWay(in Leader leader, float berth, float2 position, float2 desired)
        {
            berth = math.min(berth, leader.Room);
            if (berth <= 0f) return desired;
            float2 body = leader.Mouth - leader.Body;
            float along = math.saturate(math.dot(position - leader.Body, body) / math.max(math.lengthsq(body), 0.01f));
            float2 offset = position - (leader.Body + body * along);
            float distance = math.length(offset);
            if (distance >= berth) return desired;

            float2 away = math.normalizesafe(offset, new float2(0f, 1f));
            float closeness = 1f - distance / berth;
            float into = math.min(math.dot(desired - leader.Velocity, away), 0f);
            desired += away * (closeness * GiveWaySpeed - into);
            // Straight ahead of it there is no getting away, so it goes to the side.
            float speed = math.length(leader.Velocity);
            float2 heading = math.normalizesafe(leader.Velocity);
            float ahead = math.dot(heading, away);
            if (speed < 1f || ahead < 0.3f) return desired;
            float2 side = new(-heading.y, heading.x);
            return desired + side * (math.dot(side, offset) < 0f ? -speed : speed) * ahead;
        }

        /// <summary>Slides along rock and the surface in place of swimming into them.</summary>
        public static float2 KeepOffRock(in Waters waters, float2 position, float2 desired)
        {
            float2 ahead = position + math.normalizesafe(desired) * 0.9f;
            float room = waters.RoomAt(ahead);
            if (room < RockClearance)
            {
                float2 away = waters.AwayFromRock(ahead);
                float closeness = math.saturate((RockClearance - room) / RockClearance);
                float into = math.min(math.dot(desired, away), 0f);
                desired += away * (closeness * 1.6f - into * math.saturate(closeness * 1.8f));
            }
            float below = waters.Surface - ahead.y;
            if (below < RockClearance && desired.y > 0f) desired.y *= math.saturate(below / RockClearance);
            return desired;
        }

        static float2 DesiredSwimVelocity(in FishMotor motor, float2 position, double now, ref FishBrain brain)
        {
            if (brain.Behaviour == FishBehaviour.Wandering)
            {
                if (now >= brain.NextWanderTime)
                {
                    float2 heading = brain.Random.NextFloat2Direction() * new float2(1f, motor.WanderRise);
                    brain.WanderHeading = math.normalizesafe(heading, new float2(1f, 0f));
                    brain.NextWanderTime = now + motor.WanderInterval * brain.Random.NextFloat(0.5f, 1.5f);
                }
                return brain.WanderHeading * motor.IdleSpeed;
            }

            float2 toTarget = brain.Target - position;
            if (math.lengthsq(toTarget) <= motor.ArriveDistance * motor.ArriveDistance) return float2.zero;

            float speed = brain.Behaviour switch
            {
                FishBehaviour.Fleeing => motor.FleeSpeed,
                FishBehaviour.Attracted => motor.AttractedSpeed,
                _ => motor.NormalSpeed,
            };
            return math.normalize(toTarget) * speed;
        }

        /// <summary>Angular velocity (degrees per second) that turns the fish back upright.</summary>
        public static float UprightAngularVelocity(in FishMotor motor, float rotationDegrees)
        {
            float tilt = rotationDegrees - 360f * math.round(rotationDegrees / 360f);
            return math.clamp(-tilt * motor.UprightStrength, -motor.MaxUprightSpeed, motor.MaxUprightSpeed);
        }

        /// <summary>The range is slightly larger when leaving than entering, so the state doesn't flicker at the edge.</summary>
        public static bool IsInSight(float distanceSq, float range, bool wasInSight)
        {
            float limit = wasInSight ? range * LeaveRangeFactor : range;
            return distanceSq <= limit * limit;
        }

        /// <summary>Burst-friendly equivalent of Vector2.SmoothDamp.</summary>
        public static float2 SmoothDamp(float2 current, float2 target, ref float2 currentVelocity, float smoothTime,
            float deltaTime)
        {
            float omega = 2f / smoothTime;
            float x = omega * deltaTime;
            float decay = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float2 change = current - target;
            float2 temp = (currentVelocity + omega * change) * deltaTime;
            currentVelocity = (currentVelocity - omega * temp) * decay;
            float2 result = target + (change + temp) * decay;

            if (math.dot(target - current, result - target) > 0f)
            {
                result = target;
                currentVelocity = float2.zero;
            }
            return result;
        }
    }
}
