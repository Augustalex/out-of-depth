using LightSnack.Water;
using NUnit.Framework;
using Unity.Mathematics;

namespace LightSnack.Tests
{
    public class HydrodynamicsTests
    {
        [Test]
        public void DragMatchesTheExactSolution()
        {
            // dv/dt = -k v^2 gives v(t) = v0 / (1 + k v0 t).
            const float start = 8f, k = 0.7f;
            float speed = start;
            for (int i = 0; i < 200; i++) speed = Hydrodynamics.ApplyDrag(speed, k, 0.01f);
            Assert.AreEqual(start / (1f + k * start * 2f), speed, 0.001f);
        }

        [Test]
        public void DragDoesNotDependOnTheStepLength()
        {
            float coarse = Hydrodynamics.ApplyDrag(12f, 3f, 0.1f);
            float fine = 12f;
            for (int i = 0; i < 100; i++) fine = Hydrodynamics.ApplyDrag(fine, 3f, 0.001f);
            Assert.AreEqual(coarse, fine, 0.001f);
        }

        [Test]
        public void ExtremeDragNeverReversesTheMotion() =>
            Assert.GreaterOrEqual(Hydrodynamics.ApplyDrag(50f, 1e6f, 0.1f), 0f);

        [Test]
        public void DriftsWithTheWater()
        {
            var flow = new float2(1.5f, -0.5f);
            float2 velocity = float2.zero;
            for (int i = 0; i < 5000; i++)
                velocity = Hydrodynamics.ApplyDrag(velocity, flow, new float2(1f, 0f), new float2(2f, 4f), 0.01f);
            Assert.Less(math.distance(flow, velocity), 0.05f);
        }

        [Test]
        public void SlipsAlongItsLengthMoreEasilyThanAcross()
        {
            var drag = new float2(0.2f, 3f);
            float2 after = Hydrodynamics.ApplyDrag(new float2(4f, 4f), float2.zero, new float2(1f, 0f), drag, 0.5f);
            Assert.Greater(after.x, after.y * 2f);
        }

        [Test]
        public void SinksAtTheTerminalSpeed()
        {
            const float gravity = 0.8f, k = 0.4f;
            float speed = 0f;
            for (int i = 0; i < 3000; i++) speed = Hydrodynamics.ApplyDrag(speed + gravity * 0.01f, k, 0.01f);
            Assert.AreEqual(math.sqrt(gravity / k), speed, 0.02f);
        }

        [Test]
        public void WakeIsTheFlowAroundACylinder()
        {
            var velocity = new float2(3f, 0f);
            // Water ahead is pushed forward, and water at the side streams back at the same speed.
            Assert.AreEqual(3f, Hydrodynamics.Wake(new float2(1.0001f, 0f), velocity, 1f).x, 0.01f);
            Assert.AreEqual(-3f, Hydrodynamics.Wake(new float2(0f, 1.0001f), velocity, 1f).x, 0.01f);
            Assert.AreEqual(3f / 4f, Hydrodynamics.Wake(new float2(2f, 0f), velocity, 1f).x, 0.001f);
        }

        [Test]
        public void SwimmingReachesTheWantedSpeedWithoutOvershooting()
        {
            float2 velocity = float2.zero;
            for (int i = 0; i < 200; i++)
            {
                velocity = Hydrodynamics.Swim(velocity, new float2(11f, 0f), 0.12f, 45f, 0.01f);
                Assert.LessOrEqual(velocity.x, 11.0001f);
            }
            Assert.AreEqual(11f, velocity.x, 0.01f);
        }

        [Test]
        public void ThrustIsLimited()
        {
            float2 change = Hydrodynamics.Swim(new float2(-20f, 0f), new float2(20f, 0f), 0.05f, 45f, 0.01f) + new float2(20f, 0f);
            Assert.AreEqual(0.45f, math.length(change), 0.001f);
        }
    }
}
