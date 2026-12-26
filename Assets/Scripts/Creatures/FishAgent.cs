using System;
using System.Collections.Generic;
using LightSnack.Simulation;
using Unity.Entities;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// What a fish wants and fears. Registers the GameObject as an entity; its decisions run in
    /// <see cref="FishSimulationSystem"/>.
    /// </summary>
    [RequireComponent(typeof(FishMovement), typeof(FishController))]
    public sealed class FishAgent : MonoBehaviour
    {
        static readonly List<FishAgent> active = new();
        static uint nextSeed = 1;

        [SerializeField, Tooltip("How often the fish looks around and decides what to do (seconds)")]
        float decisionUpdateInterval = 0.2f;

        [Header("Flee (highest priority)")]
        [SerializeField] List<string> scaredOfTags = new();
        [SerializeField] float eyeSight = 7f;
        [SerializeField] float fleeSpeedMultiplier = 1.5f;
        [SerializeField] bool dashWhenFleeing = true;
        [SerializeField, Tooltip("Dash when a threat is closer than this")] float minDistanceToDash = 3f;

        [Header("Keep distance")]
        [SerializeField] List<string> avoidCollisionWithTags = new();
        [SerializeField] float collisionAvoidanceDistance = 1.5f;

        [Header("Attraction")]
        [SerializeField] List<string> attractedToTags = new();
        [SerializeField] float attractionRange = 5f;
        [SerializeField] float attractionSpeedMultiplier = 1.2f;

        FishMovement movement;
        FishController presenter;
        World world;
        Entity entity;
        TargetDetector? detector;
        HunterTraits? hunting;
        bool sawTarget;
        Orders? orders;
        Errand errand;

        struct Orders
        {
            public CreatureKind Kind;
            public CreatureKind KeepsAwayFrom;
            public float Space;
        }

        public static IReadOnlyList<FishAgent> Active => active;

        public CreatureKind Kind { get; private set; }
        public Vector2 Velocity { get; internal set; }
        internal bool SeesTarget { get; set; }

        /// <summary>For hunters: what it is up to, how far it has turned (radians), and where it wants to go.</summary>
        public HuntPhase Phase { get; internal set; }
        public float Yaw { get; internal set; }
        public Vector2 Wanted { get; internal set; }

        /// <summary>Raised with true when a watched target comes into sight and with false when it is lost.</summary>
        public event Action<bool> TargetSightChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            active.Clear();
            nextSeed = (uint)Environment.TickCount | 1u;
        }

        void Awake()
        {
            movement = GetComponent<FishMovement>();
            presenter = GetComponent<FishController>();
            Kind = CreatureTags.ToKind(tag);
        }

        void OnEnable()
        {
            active.Add(this);
            world = CreatureSimulation.World;
            if (world == null) return;

            EntityManager entities = world.EntityManager;
            entity = entities.CreateEntity(typeof(Creature), typeof(CreatureBody), typeof(FishSenses), typeof(FishMotor),
                typeof(FishBrain), typeof(FishLink), typeof(Errand));
            entities.SetComponentData(entity, new Creature { Kind = Kind });
            entities.SetComponentData(entity, new CreatureBody { Position = (Vector2)transform.position });
            entities.SetComponentData(entity, ToSenses());
            entities.SetComponentData(entity, movement.ToMotor(fleeSpeedMultiplier, attractionSpeedMultiplier));
            entities.SetComponentData(entity, CreateBrain());
            entities.SetComponentData(entity, new FishLink { Rigidbody = movement.Body, Agent = this });
            if (orders is { } taken) ApplyOrders(taken);
            if (detector is { } watched) entities.AddComponentData(entity, watched);
            if (hunting is { } traits) AddHunter(traits);
        }

        void OnDisable()
        {
            active.Remove(this);
            if (world is { IsCreated: true }) world.EntityManager.DestroyEntity(entity);
            entity = Entity.Null;
            SeesTarget = sawTarget = false;
        }

        /// <summary>From now on it only goes where <see cref="Go"/> sends it, and keeps some space around itself.</summary>
        public void TakeOrders(CreatureKind kind, CreatureKind keepsAwayFrom, float space)
        {
            Kind = kind;
            orders = new Orders { Kind = kind, KeepsAwayFrom = keepsAwayFrom, Space = space };
            if (entity != Entity.Null) ApplyOrders(orders.Value);
        }

        /// <summary>False while it is turned off, and when the game is shutting down.</summary>
        bool IsLive => entity != Entity.Null && world is { IsCreated: true };

        public void Go(in Errand errand)
        {
            this.errand = errand;
            if (IsLive) world.EntityManager.SetComponentData(entity, errand);
        }

        /// <summary>A burst of speed in one direction.</summary>
        public void Dash(Vector2 heading, float time)
        {
            if (!IsLive) return;
            var brain = world.EntityManager.GetComponentData<FishBrain>(entity);
            brain.DashHeading = heading.normalized;
            brain.DashEndTime = Time.fixedTimeAsDouble + time;
            world.EntityManager.SetComponentData(entity, brain);
        }

        void ApplyOrders(Orders taken)
        {
            EntityManager entities = world.EntityManager;
            entities.SetComponentData(entity, new Creature { Kind = taken.Kind });
            entities.SetComponentData(entity, new FishSenses
            {
                Avoid = taken.KeepsAwayFrom, AvoidRange = taken.Space, DecisionInterval = decisionUpdateInterval,
            });
            entities.SetComponentData(entity, errand);
        }

        /// <summary>Changes what attracts it. For hunters, this is what they hunt.</summary>
        public void HuntFor(CreatureKind prey, float range)
        {
            if (!IsLive) return;
            var senses = world.EntityManager.GetComponentData<FishSenses>(entity);
            senses.AttractedTo = prey;
            senses.AttractionRange = range;
            world.EntityManager.SetComponentData(entity, senses);
        }

        /// <summary>Starts raising <see cref="TargetSightChanged"/> for creatures of the given kinds.</summary>
        public void WatchFor(CreatureKind targets, float range)
        {
            detector = new TargetDetector { Targets = targets, SightRange = range };
            if (entity != Entity.Null) world.EntityManager.AddComponentData(entity, detector.Value);
        }

        /// <summary>Makes it stalk and lunge at whatever attracts it.</summary>
        public void Hunt(HunterTraits traits)
        {
            hunting = traits;
            if (entity != Entity.Null) AddHunter(traits);
        }

        void AddHunter(HunterTraits traits)
        {
            world.EntityManager.AddComponentData(entity, traits);
            world.EntityManager.AddComponentData(entity, new Hunter());
        }

        /// <summary>Makes a hunter break off its attack and rest.</summary>
        public void BreakOff()
        {
            if (hunting is not { } traits || entity == Entity.Null) return;
            EntityManager entities = world.EntityManager;
            var hunter = entities.GetComponentData<Hunter>(entity);
            var brain = entities.GetComponentData<FishBrain>(entity);
            HuntLogic.Rest(traits, Time.fixedTimeAsDouble, ref hunter, ref brain);
            entities.SetComponentData(entity, hunter);
            entities.SetComponentData(entity, brain);
        }

        /// <summary>Hunters are smooth. It is their mouth that is dangerous.</summary>
        public bool HurtsToTouch => Kind == CreatureKind.Predator && hunting == null && orders == null;

        /// <summary>A hunter that has lost track of its prey can bump into it without biting.</summary>
        public bool IsAttacking => Phase is HuntPhase.Stalk or HuntPhase.WindUp or HuntPhase.Lunge;

        internal void Present()
        {
            presenter.Present(movement.Body.position, Velocity);
            if (SeesTarget == sawTarget) return;

            sawTarget = SeesTarget;
            TargetSightChanged?.Invoke(sawTarget);
        }

        FishSenses ToSenses() => new()
        {
            FleeFrom = CreatureTags.ToKinds(scaredOfTags),
            AttractedTo = CreatureTags.ToKinds(attractedToTags),
            Avoid = CreatureTags.ToKinds(avoidCollisionWithTags),
            FleeRange = eyeSight,
            AttractionRange = attractionRange,
            AvoidRange = collisionAvoidanceDistance,
            DashRange = dashWhenFleeing ? minDistanceToDash : 0f,
            DecisionInterval = decisionUpdateInterval,
        };

        FishBrain CreateBrain()
        {
            var random = Unity.Mathematics.Random.CreateFromIndex(nextSeed++);
            return new FishBrain
            {
                WanderHeading = random.NextFloat2Direction(),
                // Spread decisions out so the fish don't all think in the same step.
                NextDecisionTime = Time.fixedTimeAsDouble + random.NextFloat(decisionUpdateInterval),
                Random = random,
            };
        }
    }
}
