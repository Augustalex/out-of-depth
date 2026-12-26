using Unity.Mathematics;

namespace LightSnack.Water
{
    /// <summary>How water pushes on things, as plain functions that run in Burst and can be unit tested.</summary>
    public static class Hydrodynamics
    {
        /// <summary>Mass per square unit. Fish are neutrally buoyant, so this is their density too.</summary>
        public const float WaterDensity = 500f;

        /// <summary>
        /// Drag per unit of mass for a shape of the given width facing the flow: ½ · density · coefficient · width / mass.
        /// </summary>
        public static float DragFactor(float dragCoefficient, float width, float mass) =>
            0.5f * WaterDensity * dragCoefficient * width / mass;

        /// <summary>
        /// Slows one velocity component with quadratic drag, dv/dt = -k·|v|·v. Solved exactly over the step, so it
        /// never overshoots however thin the object or long the step.
        /// </summary>
        public static float ApplyDrag(float speed, float dragFactor, float deltaTime) =>
            speed / (1f + dragFactor * math.abs(speed) * deltaTime);

        /// <summary>Drag relative to moving water, with different resistance along and across the body.</summary>
        /// <param name="along">Unit vector along the body.</param>
        /// <param name="dragFactors">Drag factor for flow along (x) and across (y) the body.</param>
        public static float2 ApplyDrag(float2 velocity, float2 flow, float2 along, float2 dragFactors, float deltaTime)
        {
            float2 across = new(-along.y, along.x);
            float2 relative = velocity - flow;
            return flow
                + along * ApplyDrag(math.dot(relative, along), dragFactors.x, deltaTime)
                + across * ApplyDrag(math.dot(relative, across), dragFactors.y, deltaTime);
        }

        /// <summary>
        /// Water pushed aside by a moving round body: the potential flow around a cylinder, a dipole that fades with
        /// the square of the distance. Inside the body the water moves with it.
        /// </summary>
        public static float2 Wake(float2 offset, float2 bodyVelocity, float radius)
        {
            float distanceSq = math.lengthsq(offset);
            float radiusSq = radius * radius;
            if (distanceSq <= radiusSq) return bodyVelocity;
            float2 direction = offset / math.sqrt(distanceSq);
            return radiusSq / distanceSq * (2f * math.dot(bodyVelocity, direction) * direction - bodyVelocity);
        }

        /// <summary>A slow swell that travels through the water, stronger higher up.</summary>
        public static float2 Current(float2 position, float time, float strength)
        {
            float swell = math.sin(position.x * 0.05f - time * 0.55f) + 0.5f * math.sin(position.x * 0.13f + time * 0.83f + 1.7f);
            float lift = 0.25f * math.sin(position.x * 0.09f - time * 0.7f + position.y * 0.11f);
            return new float2(swell, lift) * strength;
        }

        /// <summary>
        /// Swimming towards a wanted velocity with limited thrust. Reaches it smoothly without overshooting, and
        /// outside pushes count because the thrust can't cancel them at once.
        /// </summary>
        public static float2 Swim(float2 velocity, float2 wanted, float responseTime, float maxAcceleration, float deltaTime)
        {
            float2 change = (wanted - velocity) * (1f - math.exp(-deltaTime / responseTime));
            float limit = maxAcceleration * deltaTime;
            float size = math.length(change);
            return velocity + (size > limit ? change * (limit / size) : change);
        }
    }
}
