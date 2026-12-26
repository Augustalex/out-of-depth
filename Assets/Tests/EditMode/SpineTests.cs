using LightSnack.Simulation;
using NUnit.Framework;
using Unity.Mathematics;

namespace LightSnack.Tests
{
    public class SpineTests
    {
        static Spine Straight()
        {
            var spine = new Spine(17, 16f);
            spine.Reset(float3.zero, new float3(1f, 0f, 0f));
            return spine;
        }

        [Test]
        public void KeepsItsLengthHoweverTheHeadMoves()
        {
            Spine spine = Straight();
            for (int step = 0; step < 400; step++)
            {
                float time = step * 0.01f;
                var head = new float3(math.sin(time * 3f) * 6f, math.cos(time * 5f) * 4f, 0f);
                spine.Follow(head, math.normalize(new float3(math.cos(time * 4f), 0.3f, -math.sin(time * 4f))), 0.5f, 10f, 0.01f);
                for (int i = 1; i < spine.Joints.Length; i++)
                    Assert.AreEqual(spine.SegmentLength, math.distance(spine.Joints[i], spine.Joints[i - 1]), 0.01f);
            }
        }

        [Test]
        public void TurnRunsFromHeadToTail()
        {
            Spine spine = Straight();
            for (int step = 0; step <= 60; step++)
            {
                float yaw = math.min(step / 40f, 1f) * math.PI;
                spine.Follow(float3.zero, new float3(math.cos(yaw), 0f, -math.sin(yaw)), 0.5f, 16f, 0.01f);
            }
            var joints = spine.Joints;
            Assert.Greater(joints[2].x, joints[0].x, "the neck should already be behind the turned head");
            Assert.Less(joints[^1].x, joints[^4].x, "the tail should still lie the old way");

            for (int step = 0; step < 600; step++) spine.Follow(float3.zero, new float3(-1f, 0f, 0f), 0.5f, 16f, 0.01f);
            Assert.AreEqual(spine.Length, spine.Joints[^1].x, 0.5f, "should end up straight behind the head");
        }

        static readonly HunterTraits Traits = new()
        {
            LungeRange = 10f, WindUpTime = 0.7f, LungeTime = 0.5f, RecoverTime = 2f, TurnTime = 1f,
        };

        [Test]
        public void HuntRunsThroughItsPhases()
        {
            var hunter = new Hunter();
            var brain = new FishBrain { Behaviour = FishBehaviour.Attracted, Target = new float2(8f, 0f) };
            HuntLogic.Think(Traits, float2.zero, 0.0, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Stalk, hunter.Phase);
            HuntLogic.Think(Traits, float2.zero, 0.0, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.WindUp, hunter.Phase);
            Assert.Greater(brain.Restraint, 0.8f, "should almost stop to warn the player");
            HuntLogic.Think(Traits, float2.zero, 0.8, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Lunge, hunter.Phase);
            Assert.IsTrue(brain.IsDashing(1.0));
            HuntLogic.Think(Traits, float2.zero, 1.4, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Recover, hunter.Phase);
            HuntLogic.Think(Traits, float2.zero, 3.5, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Prowl, hunter.Phase);
        }

        [Test]
        public void HidingCallsOffTheAttack()
        {
            var hunter = new Hunter { Phase = HuntPhase.WindUp, PhaseEndTime = 1.0 };
            var brain = new FishBrain { Behaviour = FishBehaviour.Wandering };
            HuntLogic.Think(Traits, float2.zero, 2.0, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Prowl, hunter.Phase);
        }

        [Test]
        public void DoesNotLungeBeforeItFacesThePrey()
        {
            var hunter = new Hunter { Phase = HuntPhase.Stalk, FacesLeft = true, Yaw = 0f };
            var brain = new FishBrain { Behaviour = FishBehaviour.Attracted, Target = new float2(-5f, 0f) };
            HuntLogic.Think(Traits, float2.zero, 0.0, ref hunter, ref brain);
            Assert.AreEqual(HuntPhase.Stalk, hunter.Phase);
        }

        [Test]
        public void TurnsSmoothlyToTheOtherSide()
        {
            var hunter = new Hunter();
            float previous = 0f;
            for (int step = 0; step < 200; step++)
            {
                HuntLogic.Turn(Traits, new float2(-1f, 0f), 0.01f, ref hunter);
                Assert.Less(math.abs(hunter.Yaw - previous), 0.09f);
                previous = hunter.Yaw;
            }
            Assert.AreEqual(math.PI, hunter.Yaw, 0.02f);
        }
    }
}
