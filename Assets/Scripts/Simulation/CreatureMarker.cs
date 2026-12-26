using System;
using LightSnack.Simulation;
using Unity.Entities;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Makes something that isn't a simulated fish, such as the player, noticeable to fish.</summary>
    public sealed class CreatureMarker : IDisposable
    {
        readonly CreatureKind kind;
        readonly World world;
        readonly Entity entity;

        public CreatureMarker(CreatureKind kind)
        {
            this.kind = kind;
            world = CreatureSimulation.World;
            if (world != null) entity = world.EntityManager.CreateEntity(typeof(Creature), typeof(CreatureBody));
        }

        public void Update(Vector2 position, bool isNoticeable)
        {
            if (world is not { IsCreated: true }) return;
            world.EntityManager.SetComponentData(entity, new Creature { Kind = isNoticeable ? kind : CreatureKind.None });
            world.EntityManager.SetComponentData(entity, new CreatureBody { Position = position });
        }

        public void Dispose()
        {
            if (world is { IsCreated: true }) world.EntityManager.DestroyEntity(entity);
        }
    }

    public static class CreatureTags
    {
        public static CreatureKind ToKind(string tag) => tag switch
        {
            "Fish" => CreatureKind.Fish,
            "BlowFish" => CreatureKind.Predator,
            "PlayerFish" => CreatureKind.Player,
            "PlayerFishMouth" => CreatureKind.PlayerMouth,
            _ => CreatureKind.None,
        };

        public static CreatureKind ToKinds(System.Collections.Generic.List<string> tags)
        {
            var kinds = CreatureKind.None;
            foreach (string tag in tags) kinds |= ToKind(tag);
            return kinds;
        }
    }
}
