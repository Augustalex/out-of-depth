using LightSnack.Levels;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Simulation
{
    /// <summary>
    /// Runs in step with 2D physics. <see cref="CreatureSimulation"/> updates it from FixedUpdate, so it is
    /// deliberately not part of the default system groups.
    /// </summary>
    [DisableAutoCreation]
    public partial class CreatureSimulationGroup : ComponentSystemGroup
    {
        protected override void OnCreate()
        {
            base.OnCreate();
            AddSystemToUpdateList(World.CreateSystem<ReadBodiesSystem>());
            AddSystemToUpdateList(World.CreateSystem<FishSimulationSystem>());
            AddSystemToUpdateList(World.CreateSystem<WriteBodiesSystem>());
        }
    }

    [DisableAutoCreation]
    public partial struct ReadBodiesSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (body, link) in SystemAPI.Query<RefRW<CreatureBody>, RefRO<FishLink>>())
            {
                Rigidbody2D rigidbody = link.ValueRO.Rigidbody.Value;
                body.ValueRW.Position = rigidbody.position;
                body.ValueRW.Velocity = rigidbody.linearVelocity;
                body.ValueRW.RotationDegrees = rigidbody.rotation;
            }
        }
    }

    [DisableAutoCreation]
    [UpdateAfter(typeof(ReadBodiesSystem))]
    [BurstCompile]
    public partial struct FishSimulationSystem : ISystem
    {
        const float CellSize = 12f;

        NativeParallelMultiHashMap<int2, Neighbour> grid;
        EntityQuery creatures;
        /// <summary>Stands in for the level where there is only open sea.</summary>
        NativeArray<float> nothing;

        public void OnCreate(ref SystemState state)
        {
            grid = new NativeParallelMultiHashMap<int2, Neighbour>(256, Allocator.Persistent);
            nothing = new NativeArray<float>(4, Allocator.Persistent);
            creatures = SystemAPI.QueryBuilder().WithAll<Creature, CreatureBody>().Build();
            state.RequireForUpdate<FishBrain>();
        }

        [BurstCompile]
        public void OnDestroy(ref SystemState state)
        {
            grid.Dispose();
            nothing.Dispose();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            state.CompleteDependency();
            grid.Clear();
            int count = creatures.CalculateEntityCount();
            if (grid.Capacity < count) grid.Capacity = count * 2;

            if (!SystemAPI.TryGetSingleton(out Waters waters) || !waters.IsLevel)
                waters = new Waters { Distance = nothing, Paths = nothing };
            SystemAPI.TryGetSingleton(out Leader leader);

            double now = SystemAPI.Time.ElapsedTime;
            state.Dependency = new BuildGridJob { Grid = grid.AsParallelWriter() }
                .ScheduleParallel(state.Dependency);
            state.Dependency = new DetectTargetsJob { Grid = grid, Now = now }
                .ScheduleParallel(state.Dependency);
            state.Dependency = new HuntJob { Now = now, DeltaTime = SystemAPI.Time.DeltaTime }
                .ScheduleParallel(state.Dependency);
            state.Dependency = new SwimJob { Grid = grid, Waters = waters, Leader = leader, Now = now, DeltaTime = SystemAPI.Time.DeltaTime }
                .ScheduleParallel(state.Dependency);
        }

        static int2 CellOf(float2 position) => (int2)math.floor(position / CellSize);

        [BurstCompile]
        partial struct BuildGridJob : IJobEntity
        {
            public NativeParallelMultiHashMap<int2, Neighbour>.ParallelWriter Grid;

            void Execute(Entity entity, in Creature creature, in CreatureBody body)
            {
                if (creature.Kind == CreatureKind.None) return;
                Grid.Add(CellOf(body.Position),
                    new Neighbour { Entity = entity, Position = body.Position, Kind = creature.Kind });
            }
        }

        [BurstCompile]
        partial struct DetectTargetsJob : IJobEntity
        {
            [ReadOnly] public NativeParallelMultiHashMap<int2, Neighbour> Grid;
            public double Now;

            void Execute(Entity self, in CreatureBody body, in FishBrain brain, ref TargetDetector detector)
            {
                if (!brain.IsDecisionDue(Now)) return;

                float closestSq = float.MaxValue;
                float range = detector.SightRange * FishLogic.LeaveRangeFactor;
                int2 min = CellOf(body.Position - range);
                int2 max = CellOf(body.Position + range);
                for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                    foreach (Neighbour other in Grid.GetValuesForKey(new int2(x, y)))
                    {
                        if (other.Entity == self || (other.Kind & detector.Targets) == 0) continue;
                        closestSq = math.min(closestSq, math.distancesq(body.Position, other.Position));
                    }
                detector.InSight = FishLogic.IsInSight(closestSq, detector.SightRange, detector.InSight);
            }
        }

        [BurstCompile]
        partial struct HuntJob : IJobEntity
        {
            public double Now;
            public float DeltaTime;

            void Execute(in HunterTraits traits, ref Hunter hunter, ref FishBrain brain, in CreatureBody body)
            {
                HuntLogic.Think(traits, body.Position, Now, ref hunter, ref brain);
                HuntLogic.Turn(traits, brain.Wanted, DeltaTime, ref hunter);
            }
        }

        [BurstCompile]
        partial struct SwimJob : IJobEntity
        {
            [ReadOnly] public NativeParallelMultiHashMap<int2, Neighbour> Grid;
            [ReadOnly] public Waters Waters;
            public Leader Leader;
            public double Now;
            public float DeltaTime;

            void Execute(Entity self, ref CreatureBody body, ref FishBrain brain, in FishSenses senses,
                in FishMotor motor, in Errand errand)
            {
                if (brain.IsDecisionDue(Now))
                {
                    Perception seen = LookAround(self, body.Position, senses);
                    brain.Separation = seen.Separation;
                    FishLogic.Decide(senses, motor, body.Position, seen, Now, ref brain);
                    brain.NextDecisionTime = Now + senses.DecisionInterval;
                }

                if (errand.Kind == ErrandKind.None)
                {
                    body.Velocity = FishLogic.Steer(motor, body.Position, body.Velocity, Now, DeltaTime, ref brain);
                    if (Waters.IsLevel) body.Velocity = FishLogic.KeepOffRock(Waters, body.Position, body.Velocity);
                }
                else
                {
                    body.Velocity = FishLogic.SteerErrand(motor, errand, Waters, Leader, body.Position, body.Velocity, Now, DeltaTime, ref brain);
                }
                body.AngularVelocity = FishLogic.UprightAngularVelocity(motor, body.RotationDegrees);
            }

            Perception LookAround(Entity self, float2 position, in FishSenses senses)
            {
                Perception seen = Perception.Empty;
                float range = math.max(senses.AvoidRange, math.max(senses.FleeRange, senses.AttractionRange));
                int2 min = CellOf(position - range);
                int2 max = CellOf(position + range);
                for (int y = min.y; y <= max.y; y++)
                for (int x = min.x; x <= max.x; x++)
                    foreach (Neighbour other in Grid.GetValuesForKey(new int2(x, y)))
                        if (other.Entity != self)
                            seen.Consider(senses, position, other);
                return seen;
            }
        }
    }

    [DisableAutoCreation]
    [UpdateAfter(typeof(FishSimulationSystem))]
    public partial struct WriteBodiesSystem : ISystem
    {
        public void OnUpdate(ref SystemState state)
        {
            foreach (var (body, link) in SystemAPI.Query<RefRO<CreatureBody>, RefRO<FishLink>>())
            {
                Rigidbody2D rigidbody = link.ValueRO.Rigidbody.Value;
                rigidbody.linearVelocity = body.ValueRO.Velocity;
                rigidbody.angularVelocity = body.ValueRO.AngularVelocity;
                link.ValueRO.Agent.Value.Velocity = body.ValueRO.Velocity;
            }

            foreach (var (detector, link) in SystemAPI.Query<RefRO<TargetDetector>, RefRO<FishLink>>())
                link.ValueRO.Agent.Value.SeesTarget = detector.ValueRO.InSight;

            foreach (var (hunter, brain, link) in SystemAPI.Query<RefRO<Hunter>, RefRO<FishBrain>, RefRO<FishLink>>())
            {
                FishAgent agent = link.ValueRO.Agent.Value;
                agent.Phase = hunter.ValueRO.Phase;
                agent.Yaw = hunter.ValueRO.Yaw;
                agent.Wanted = brain.ValueRO.Wanted;
            }
        }
    }
}
