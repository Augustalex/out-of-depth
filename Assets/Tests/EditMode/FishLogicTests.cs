using LightSnack.Simulation;
using NUnit.Framework;
using Unity.Mathematics;

namespace LightSnack.Tests
{
    public class FishLogicTests
    {
        static readonly FishSenses Senses = new()
        {
            FleeFrom = CreatureKind.Predator,
            AttractedTo = CreatureKind.PlayerMouth,
            Avoid = CreatureKind.Fish,
            FleeRange = 11f,
            AttractionRange = 11f,
            AvoidRange = 1.5f,
            DashRange = 3f,
        };

        static readonly FishMotor Motor = new()
        {
            NormalSpeed = 2f, IdleSpeed = 0.75f, FleeSpeed = 3f, AttractedSpeed = 2.4f, DashSpeed = 6f,
            DashDuration = 0.35f, DashCooldown = 2.5f, Acceleration = 3f, Deceleration = 5f, ArriveDistance = 0.2f,
            WanderInterval = 2f, UprightStrength = 3f, MaxUprightSpeed = 180f,
        };

        static FishBrain Decide(double now, FishBrain brain, params Neighbour[] neighbours)
        {
            Perception seen = Perception.Empty;
            foreach (Neighbour other in neighbours) seen.Consider(Senses, float2.zero, other);
            FishLogic.Decide(Senses, Motor, float2.zero, seen, now, ref brain);
            return brain;
        }

        static FishBrain NewBrain() => new() { WanderHeading = new float2(1f, 0f), Random = new Unity.Mathematics.Random(1) };

        static Neighbour At(float x, float y, CreatureKind kind) => new() { Position = new float2(x, y), Kind = kind };

        [Test]
        public void WandersWhenAlone() =>
            Assert.AreEqual(FishBehaviour.Wandering, Decide(10, NewBrain()).Behaviour);

        [Test]
        public void SwimsTowardsAnOpenMouth()
        {
            FishBrain brain = Decide(10, NewBrain(), At(5f, 0f, CreatureKind.PlayerMouth));
            Assert.AreEqual(FishBehaviour.Attracted, brain.Behaviour);
            Assert.Greater(FishLogic.Steer(Motor, float2.zero, float2.zero, 10, 0.02f, ref brain).x, 0f);
        }

        [Test]
        public void FleesFromPredatorsEvenWhenTempted()
        {
            FishBrain brain = Decide(10, NewBrain(), At(1f, 0f, CreatureKind.PlayerMouth), At(5f, 0f, CreatureKind.Predator));
            Assert.AreEqual(FishBehaviour.Fleeing, brain.Behaviour);
            Assert.Less(brain.Target.x, 0f);
        }

        [Test]
        public void IgnoresPredatorsOutOfSight() =>
            Assert.AreEqual(FishBehaviour.Wandering, Decide(10, NewBrain(), At(12f, 0f, CreatureKind.Predator)).Behaviour);

        [Test]
        public void DashesAwayFromCloseThreatsAndThenRests()
        {
            FishBrain brain = Decide(10, NewBrain(), At(2f, 0f, CreatureKind.Predator));
            Assert.IsTrue(brain.IsDashing(10.1));
            brain = Decide(10.2, brain, At(2f, 0f, CreatureKind.Predator));
            Assert.IsTrue(brain.IsDashing(10.3), "a new decision must not cancel the dash");
            brain = Decide(11, brain, At(2f, 0f, CreatureKind.Predator));
            Assert.IsFalse(brain.IsDashing(11), "still resting");
        }

        [Test]
        public void KeepsDistanceFromOtherFish()
        {
            FishBrain brain = Decide(10, NewBrain(), At(0.5f, 0f, CreatureKind.Fish));
            Assert.AreEqual(FishBehaviour.AvoidingCollision, brain.Behaviour);
            Assert.Less(brain.Target.x, 0f);
        }

        [Test]
        public void SurvivesOverlappingAnotherFishExactly()
        {
            FishBrain brain = Decide(10, NewBrain(), At(0f, 0f, CreatureKind.Fish), At(0f, 0f, CreatureKind.Predator));
            float2 velocity = FishLogic.Steer(Motor, float2.zero, float2.zero, 10, 0.02f, ref brain);
            Assert.IsTrue(math.all(math.isfinite(velocity)));
        }

        [Test]
        public void TargetAtTheWorldOriginIsAValidTarget()
        {
            FishBrain brain = NewBrain();
            brain.Behaviour = FishBehaviour.Attracted;
            brain.Target = float2.zero;
            Assert.Less(FishLogic.Steer(Motor, new float2(5f, 0f), float2.zero, 10, 0.02f, ref brain).x, 0f);
        }

        [TestCase(60f)]
        [TestCase(-60f)]
        [TestCase(300f)]
        [TestCase(730f)]
        public void TurnsBackUpright(float rotation)
        {
            for (int i = 0; i < 250; i++) rotation += FishLogic.UprightAngularVelocity(Motor, rotation) * 0.02f;
            Assert.AreEqual(1f, math.cos(math.radians(rotation)), 0.001f);
        }

        [Test]
        public void SightDoesNotFlickerAtTheEdge()
        {
            const float justOutside = 10.5f * 10.5f;
            Assert.IsFalse(FishLogic.IsInSight(justOutside, 10f, wasInSight: false));
            Assert.IsTrue(FishLogic.IsInSight(justOutside, 10f, wasInSight: true));
        }

        [Test]
        public void SmoothDampMatchesUnity()
        {
            float2 value = float2.zero, velocity = float2.zero;
            UnityEngine.Vector2 expected = default, expectedVelocity = default;
            for (int i = 0; i < 50; i++)
            {
                value = FishLogic.SmoothDamp(value, new float2(3f, -2f), ref velocity, 0.33f, 0.02f);
                expected = UnityEngine.Vector2.SmoothDamp(expected, new UnityEngine.Vector2(3f, -2f), ref expectedVelocity,
                    0.33f, float.PositiveInfinity, 0.02f);
            }
            Assert.AreEqual(expected.x, value.x, 0.001f);
            Assert.AreEqual(expected.y, value.y, 0.001f);
        }

        static readonly Leader Swimmer = new() { Body = 0f, Mouth = new float2(2f, 0f), Room = 100f };

        [Test]
        public void FollowersNeverSwimIntoTheMouth()
        {
            float2 wanted = FishLogic.GiveWay(Swimmer, 3f, new float2(4f, 0f), new float2(-6f, 0f));
            Assert.Greater(wanted.x, 0f);
        }

        [Test]
        public void FollowersMoveAsideWhenThePlayerComes()
        {
            Leader charging = Swimmer;
            charging.Velocity = new float2(10f, 0f);
            float2 wanted = FishLogic.GiveWay(charging, 3f, new float2(4f, 0.2f), 0f);
            Assert.Greater(wanted.y, 5f);
        }

        [Test]
        public void ThePlayerIsNoConcernFromFurtherAwayOrWithoutABerth()
        {
            var wanted = new float2(-6f, 0f);
            Assert.AreEqual(wanted, FishLogic.GiveWay(Swimmer, 3f, new float2(6f, 0f), wanted));
            Assert.AreEqual(wanted, FishLogic.GiveWay(Swimmer, 0f, new float2(3f, 0f), wanted));
        }
    }
}
