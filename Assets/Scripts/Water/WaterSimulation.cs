using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Water
{
    /// <summary>
    /// Applies the water to every <see cref="WaterBody"/> once per physics step, after everything has decided how
    /// to move. Creates itself, so scenes need no setup.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class WaterSimulation : MonoBehaviour
    {
        const float CurrentStrength = 0.35f;

        internal struct BodyState
        {
            public float2 Position;
            public float2 Velocity;
            public float2 Along;
            public float2 DragFactors;
            public float AngularVelocity;
            public float AngularDragFactor;
        }

        struct WakeSource
        {
            public float2 Position;
            public float2 Velocity;
            public float Radius;
        }

        static readonly List<WaterBody> bodies = new();
        static NativeList<WakeSource> wakes;
        static NativeList<BodyState> states;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            bodies.Clear();
            DontDestroyOnLoad(new GameObject("Water Simulation", typeof(WaterSimulation)));
        }

        internal static void Add(WaterBody body) => bodies.Add(body);
        internal static void Remove(WaterBody body) => bodies.Remove(body);

        /// <summary>Reports something that pushes water aside. Call every physics step while it moves.</summary>
        public static void AddWake(Vector2 position, Vector2 velocity, float radius)
        {
            if (wakes.IsCreated) wakes.Add(new WakeSource { Position = position, Velocity = velocity, Radius = radius });
        }

        void Awake()
        {
            wakes = new NativeList<WakeSource>(32, Allocator.Persistent);
            states = new NativeList<BodyState>(256, Allocator.Persistent);
        }

        void OnDestroy()
        {
            wakes.Dispose();
            states.Dispose();
        }

        void FixedUpdate()
        {
            states.Clear();
            foreach (WaterBody body in bodies) states.Add(body.Read());

            new DragJob
            {
                Bodies = states.AsArray(),
                Wakes = wakes.AsArray(),
                Time = Time.fixedTime,
                DeltaTime = Time.fixedDeltaTime,
            }.Run(states.Length);

            for (int i = 0; i < bodies.Count; i++) bodies[i].Write(states[i]);
            wakes.Clear();
        }

        [BurstCompile]
        struct DragJob : IJobFor
        {
            public NativeArray<BodyState> Bodies;
            [ReadOnly] public NativeArray<WakeSource> Wakes;
            public float Time;
            public float DeltaTime;

            public void Execute(int index)
            {
                BodyState body = Bodies[index];
                float2 flow = Hydrodynamics.Current(body.Position, Time, CurrentStrength);
                foreach (WakeSource wake in Wakes)
                    flow += Hydrodynamics.Wake(body.Position - wake.Position, wake.Velocity, wake.Radius);

                body.Velocity = Hydrodynamics.ApplyDrag(body.Velocity, flow, body.Along, body.DragFactors, DeltaTime);
                body.AngularVelocity = Hydrodynamics.ApplyDrag(body.AngularVelocity, body.AngularDragFactor, DeltaTime);
                Bodies[index] = body;
            }
        }
    }
}
