using LightSnack.Colonies;
using LightSnack.Levels;
using LightSnack.Simulation;
using Unity.Core;
using Unity.Entities;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Drives the ECS fish simulation in step with physics, and fish visuals every frame.
    /// Creates itself, so scenes need no setup.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CreatureSimulation : MonoBehaviour
    {
        CreatureSimulationGroup group;
        Entity level;

        /// <summary>The ECS world, or null while the game is shutting down.</summary>
        public static World World => World.DefaultGameObjectInjectionWorld is { IsCreated: true } world ? world : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create() => DontDestroyOnLoad(new GameObject("Creature Simulation", typeof(CreatureSimulation)));

        void FixedUpdate()
        {
            World world = World;
            if (world == null) return;

            // Unity can replace the default world after this object is created.
            if (group?.World != world)
            {
                group = world.GetOrCreateSystemManaged<CreatureSimulationGroup>();
                level = world.EntityManager.CreateEntity(typeof(Waters), typeof(Leader));
            }
            world.EntityManager.SetComponentData(level, PathFinder.Current?.ToWaters() ?? default);
            world.EntityManager.SetComponentData(level, Colony.Current != null ? Colony.Current.ToLeader() : default);
            world.PushTime(new TimeData(Time.fixedTimeAsDouble, Time.fixedDeltaTime));
            group.Update();
            world.PopTime();
        }

        void Update()
        {
            CameraView.Refresh();
            // Backwards, because reacting to a target may remove a fish from the list.
            for (int i = FishAgent.Active.Count - 1; i >= 0; i--) FishAgent.Active[i].Present();
            FlutterBatch.Schedule(Time.time, Time.deltaTime);
        }

        void LateUpdate() => FlutterBatch.Complete();
    }
}
