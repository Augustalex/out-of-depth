using System;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace LightSnack.Simulation
{
    /// <summary>What a creature is, as seen by other creatures.</summary>
    [Flags]
    public enum CreatureKind : byte
    {
        None = 0,
        Fish = 1 << 0,
        Predator = 1 << 1,
        Player = 1 << 2,
        PlayerMouth = 1 << 3,
        Follower = 1 << 4,
        Raider = 1 << 5,
        Monster = 1 << 6,
    }

    public enum FishBehaviour : byte
    {
        Wandering,
        Attracted,
        AvoidingCollision,
        Fleeing,
    }

    public struct Creature : IComponentData
    {
        public CreatureKind Kind;
    }

    /// <summary>Copy of the creature's Rigidbody2D state that jobs can read and write.</summary>
    public struct CreatureBody : IComponentData
    {
        public float2 Position;
        public float2 Velocity;
        public float RotationDegrees;
        public float AngularVelocity;
    }

    public struct FishSenses : IComponentData
    {
        public CreatureKind FleeFrom;
        public CreatureKind AttractedTo;
        public CreatureKind Avoid;
        public float FleeRange;
        public float AttractionRange;
        public float AvoidRange;
        public float DashRange;
        public float DecisionInterval;
    }

    public struct FishMotor : IComponentData
    {
        public float NormalSpeed;
        public float IdleSpeed;
        public float FleeSpeed;
        public float AttractedSpeed;
        public float DashSpeed;
        public float DashDuration;
        public float DashCooldown;
        public float Acceleration;
        public float Deceleration;
        public float ArriveDistance;
        public float WanderInterval;
        /// <summary>How steeply it wanders: 1 goes anywhere, 0 only sideways.</summary>
        public float WanderRise;
        public float UprightStrength;
        public float MaxUprightSpeed;
    }

    public struct FishBrain : IComponentData
    {
        public FishBehaviour Behaviour;
        public float2 WanderHeading;
        public float2 Target;
        public float2 DashHeading;
        public float2 SmoothVelocity;
        public double NextDecisionTime;
        public double NextWanderTime;
        public double DashEndTime;
        public double DashReadyTime;
        /// <summary>What the fish is trying to do right now, before its body has caught up.</summary>
        public float2 Wanted;
        /// <summary>How much it holds back: 0 swims at full speed, 1 stands still.</summary>
        public float Restraint;
        /// <summary>Away from others that are too close, stronger the closer they are.</summary>
        public float2 Separation;
        public Random Random;

        public readonly bool IsDecisionDue(double now) => now >= NextDecisionTime;
        public readonly bool IsDashing(double now) => now < DashEndTime;
    }

    public enum ErrandKind : byte
    {
        /// <summary>Does what its own senses tell it.</summary>
        None,
        /// <summary>Swims about near a place.</summary>
        Wander,
        /// <summary>Straight to a place.</summary>
        Go,
        /// <summary>Along the shortest way through the level.</summary>
        Path,
        Halt,
    }

    /// <summary>Where a fish has decided to go. Takes the place of what its senses would have it do.</summary>
    public struct Errand : IComponentData
    {
        public ErrandKind Kind;
        /// <summary>Where to go, or the middle of the area to wander in.</summary>
        public float2 Target;
        /// <summary>Which of the path finder's goals to swim to.</summary>
        public int Goal;
        public float Speed;
        /// <summary>How far to wander, or how close counts as there.</summary>
        public float Radius;
        /// <summary>How far to keep from the player's body and mouth on the way. 0 doesn't mind.</summary>
        public float Berth;
    }

    /// <summary>Where the player is, for those who keep out of its way.</summary>
    public struct Leader : IComponentData
    {
        public float2 Body;
        public float2 Mouth;
        public float2 Velocity;
        /// <summary>Distance from the player to the nearest rock. In a narrow place nobody can keep further away than this.</summary>
        public float Room;
    }

    /// <summary>Lets a creature react when a target comes into sight.</summary>
    public struct TargetDetector : IComponentData
    {
        public CreatureKind Targets;
        public float SightRange;
        public bool InSight;
    }

    /// <summary>Links an entity to the GameObject that draws it and owns its physics body.</summary>
    public struct FishLink : IComponentData
    {
        public UnityObjectRef<Rigidbody2D> Rigidbody;
        public UnityObjectRef<FishAgent> Agent;
    }
}
