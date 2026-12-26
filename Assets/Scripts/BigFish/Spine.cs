using System;
using Unity.Mathematics;

namespace LightSnack
{
    /// <summary>
    /// A backbone that trails behind the head in three dimensions. Each joint follows the one in front of it, can
    /// only bend so far, and straightens out over time, so a turn travels from head to tail like in a real fish.
    /// </summary>
    public sealed class Spine
    {
        const float SteepestSlope = 0.85f;

        readonly float3[] joints;
        readonly float3[] previous;

        public Spine(int jointCount, float length)
        {
            joints = new float3[jointCount];
            previous = new float3[jointCount];
            Length = length;
        }

        public float Length { get; }
        public float SegmentLength => Length / (joints.Length - 1);
        public ReadOnlySpan<float3> Joints => joints;

        /// <summary>Lays the whole spine out straight behind the head.</summary>
        public void Reset(float3 head, float3 forward)
        {
            for (int i = 0; i < joints.Length; i++) previous[i] = joints[i] = head - forward * (SegmentLength * i);
        }

        /// <param name="forward">Unit vector out of the snout.</param>
        /// <param name="maxBend">Sharpest angle between two segments, in radians.</param>
        /// <param name="stiffness">How fast bends straighten out, per second.</param>
        public void Follow(float3 head, float3 forward, float maxBend, float stiffness, float deltaTime)
        {
            joints.CopyTo(previous, 0);
            joints[0] = head;
            float3 ahead = -forward;
            float relax = 1f - math.exp(-stiffness * deltaTime);
            for (int i = 1; i < joints.Length; i++)
            {
                float3 direction = math.normalizesafe(joints[i] - joints[i - 1], ahead);
                float bend = AngleBetween(direction, ahead);
                direction = RotateTowards(direction, ahead, bend, math.max(bend * relax, bend - maxBend));
                direction = LimitSlope(direction);
                joints[i] = joints[i - 1] + direction * SegmentLength;
                ahead = direction;
            }
        }

        /// <summary>Position at a distance behind the head, between the last two physics steps.</summary>
        public float3 Sample(float distance, float stepFraction)
        {
            float t = math.clamp(distance / SegmentLength, 0f, joints.Length - 1.001f);
            int i = (int)t;
            float3 p1 = At(i, stepFraction), p2 = At(i + 1, stepFraction);
            float3 p0 = i > 0 ? At(i - 1, stepFraction) : 2f * p1 - p2;
            float3 p3 = i + 2 < joints.Length ? At(i + 2, stepFraction) : 2f * p2 - p1;
            return CatmullRom(p0, p1, p2, p3, t - i);
        }

        float3 At(int joint, float stepFraction) => math.lerp(previous[joint], joints[joint], stepFraction);

        static float3 LimitSlope(float3 direction)
        {
            if (math.abs(direction.y) <= SteepestSlope) return direction;
            float2 level = math.normalizesafe(direction.xz, new float2(1f, 0f)) * math.sqrt(1f - SteepestSlope * SteepestSlope);
            return new float3(level.x, math.sign(direction.y) * SteepestSlope, level.y);
        }

        static float AngleBetween(float3 a, float3 b) => math.acos(math.clamp(math.dot(a, b), -1f, 1f));

        static float3 RotateTowards(float3 from, float3 to, float angle, float amount)
        {
            if (angle < 1e-4f || amount <= 0f) return from;
            float sin = math.sin(angle);
            if (sin < 1e-3f) return math.normalize(math.lerp(from, to, math.saturate(amount / angle)) + new float3(0f, 0f, 1e-3f));
            float t = math.saturate(amount / angle);
            return (from * math.sin((1f - t) * angle) + to * math.sin(t * angle)) / sin;
        }

        static float3 CatmullRom(float3 a, float3 b, float3 c, float3 d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * (b - c) + d - a) * (t * t * t));
    }
}
