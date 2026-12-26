using Unity.Entities;
using Unity.Mathematics;

namespace LightSnack.Simulation
{
    public enum HuntPhase : byte
    {
        Prowl,
        Stalk,
        WindUp,
        Lunge,
        Recover,
    }

    /// <summary>How a big predator attacks.</summary>
    public struct HunterTraits : IComponentData
    {
        public float LungeRange;
        public float WindUpTime;
        public float LungeTime;
        public float RecoverTime;
        public float TurnTime;
    }

    public struct Hunter : IComponentData
    {
        public HuntPhase Phase;
        public double PhaseEndTime;
        public bool FacesLeft;
        /// <summary>Turn around the vertical axis in radians: 0 faces right, π faces left, halfway faces the viewer.</summary>
        public float Yaw;
        public float YawSpeed;

        public readonly float YawLeft => math.abs((FacesLeft ? math.PI : 0f) - Yaw);
    }

    /// <summary>Stalks its prey, gathers itself where the prey can see it, lunges in a straight line, then rests.</summary>
    public static class HuntLogic
    {
        const float WindUpRestraint = 0.88f;
        const float RecoverRestraint = 0.55f;
        const float TurningRestraint = 0.6f;
        const float AimTolerance = 0.5f;

        public static void Think(in HunterTraits traits, float2 position, double now, ref Hunter hunter, ref FishBrain brain)
        {
            bool seesPrey = brain.Behaviour == FishBehaviour.Attracted;
            bool isPhaseOver = now >= hunter.PhaseEndTime;
            switch (hunter.Phase)
            {
                case HuntPhase.Prowl when seesPrey:
                    hunter.Phase = HuntPhase.Stalk;
                    break;
                case HuntPhase.Stalk or HuntPhase.WindUp when !seesPrey:
                    hunter.Phase = HuntPhase.Prowl;
                    break;
                case HuntPhase.Stalk when hunter.YawLeft < AimTolerance
                    && math.distancesq(position, brain.Target) < traits.LungeRange * traits.LungeRange:
                    Enter(HuntPhase.WindUp, traits.WindUpTime, now, ref hunter);
                    break;
                case HuntPhase.WindUp when isPhaseOver && hunter.YawLeft < AimTolerance:
                    Enter(HuntPhase.Lunge, traits.LungeTime, now, ref hunter);
                    brain.DashHeading = math.normalizesafe(brain.Target - position, new float2(hunter.FacesLeft ? -1f : 1f, 0f));
                    brain.DashEndTime = hunter.PhaseEndTime;
                    break;
                case HuntPhase.Lunge when isPhaseOver:
                    Rest(traits, now, ref hunter, ref brain);
                    break;
                case HuntPhase.Recover when isPhaseOver:
                    hunter.Phase = HuntPhase.Prowl;
                    break;
            }

            float restraint = hunter.Phase switch
            {
                HuntPhase.WindUp => WindUpRestraint,
                HuntPhase.Recover => RecoverRestraint,
                _ => 0f,
            };
            brain.Restraint = math.max(restraint, TurningRestraint * math.saturate(hunter.YawLeft));
        }

        /// <summary>Ends the attack, for example because it hit.</summary>
        public static void Rest(in HunterTraits traits, double now, ref Hunter hunter, ref FishBrain brain)
        {
            Enter(HuntPhase.Recover, traits.RecoverTime, now, ref hunter);
            brain.DashEndTime = now;
        }

        /// <summary>Swings around to face where it wants to go. A lunge keeps its direction.</summary>
        public static void Turn(in HunterTraits traits, float2 wanted, float deltaTime, ref Hunter hunter)
        {
            if (hunter.Phase != HuntPhase.Lunge && math.abs(wanted.x) > 0.3f * math.length(wanted) && wanted.x != 0f)
                hunter.FacesLeft = wanted.x < 0f;

            float2 speed = new(hunter.YawSpeed, 0f);
            float2 target = new(hunter.FacesLeft ? math.PI : 0f, 0f);
            hunter.Yaw = FishLogic.SmoothDamp(new float2(hunter.Yaw, 0f), target, ref speed, traits.TurnTime * 0.35f, deltaTime).x;
            hunter.YawSpeed = speed.x;
        }

        static void Enter(HuntPhase phase, float duration, double now, ref Hunter hunter)
        {
            hunter.Phase = phase;
            hunter.PhaseEndTime = now + duration;
        }
    }
}
