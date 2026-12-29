using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using NUnit.Framework;
using UnityEngine;

namespace LightSnack.Tests
{
    /// <summary>Checks that each level can be finished.</summary>
    public sealed class LevelTests
    {
        static readonly string[] Levels = { "1_shelf", "2_forest", "3_deep" };

        LevelPlan plan;
        LevelMap map;
        PathFinder paths;

        void Load(string level)
        {
            plan = LevelPlan.Read(File.ReadAllText($"Assets/Levels/{level}.txt"));
            map = new LevelMap(plan);
            paths = new PathFinder(map);
        }

        [TearDown]
        public void Clean()
        {
            paths?.Dispose();
            map?.Dispose();
        }

        List<LevelPlan.Thing> All(string kind) => plan.Things.Where(thing => thing.Kind == kind).ToList();

        void Block(string kind)
        {
            foreach (LevelPlan.Thing thing in All(kind)) paths.AddBlock(thing.Position, thing.Number(0, 6f) + 1.5f);
        }

        bool CanReach(int goal, Vector2 place) =>
            paths.DistanceTo(goal, map.NearestOpen(place, 1.5f)) < PathFinder.Unreachable;

        [Test]
        public void EverythingCanBeReached([ValueSource(nameof(Levels))] string level)
        {
            Load(level);
            // Boulders rolled away, walls blown open and the gate broken.
            foreach (LevelPlan.Thing wall in All("crack"))
            {
                Assert.IsFalse(map.IsOpen(wall.Position, 0f), "should be closed at first");
                map.Carve(wall.Position, CrackedWall.HoleFor(wall.Number(0, 6f)));
            }
            paths.Refresh();
            int start = paths.AddGoal(plan.Find("start").Position);
            IEnumerable<string> lost = plan.Things.Where(thing => !CanReach(start, thing.Position))
                .Select(thing => $"{thing.Kind} {string.Join(' ', thing.Words)} at {thing.Position}");
            Assert.IsEmpty(string.Join("\n", lost));
        }

        [Test]
        public void TheGateIsTheOnlyWayOut([ValueSource(nameof(Levels))] string level)
        {
            Load(level);
            Block("gate");
            int start = paths.AddGoal(plan.Find("start").Position);
            Assert.IsTrue(CanReach(start, plan.Find("boss").Position), "the boss should be in reach without explosives");
            Assert.IsFalse(CanReach(start, plan.Find("exit").Position), "the exit should be behind the gate");
        }

        [Test]
        public void EnoughFollowersLiveInFrontOfTheBoulders([ValueSource(nameof(Levels))] string level)
        {
            Load(level);
            Block("boulder");
            Block("gate");
            int start = paths.AddGoal(plan.Find("start").Position);
            float fish = All("shoal").Concat(All("reef")).Where(shoal => shoal.Word(0) != "bait" && CanReach(start, shoal.Position))
                .Sum(shoal => shoal.Number(1, 0f));
            float needed = All("boulder").Max(boulder => boulder.Number(1, 0f));
            Assert.GreaterOrEqual(fish, needed * 2f, "some are eaten or lost on the way");
        }

        [Test]
        public void TheWayBetweenLevelsIsOpen([Values("between_1", "between_2")] string passage)
        {
            Load(passage);
            Route route = Route.Of(plan.Find("path"));
            Assert.Greater(Vector2.Distance(route.Points[0], route.Points[^1]), 100f);
            for (float along = 0f; along < route.Length; along += 1f)
                Assert.IsTrue(map.IsOpen(route.At(along), 1.8f), $"there is rock at {route.At(along)}");
        }

        [Test]
        public void TheTunnelsInAndOutAreOpen([ValueSource(nameof(Levels))] string level)
        {
            Load(level);
            LevelPlan.Thing exit = plan.Find("exit");
            var end = new Vector2(exit.Number(0, 0f), exit.Number(1, 0f));
            Assert.IsTrue(map.CanSee(exit.Position, end, 1.5f), "the way out goes on");
            Assert.Less(map.Distance(exit.Position), 9f, "it should be a tunnel");
            if (plan.TryFind("entrance", out LevelPlan.Thing entrance)) Assert.IsTrue(map.CanSee(entrance.Position, plan.Find("start").Position, 1.5f));
        }

        [Test]
        public void PeopleAndPlacesAreKnown([ValueSource(nameof(Levels))] string level)
        {
            Load(level);
            foreach (LevelPlan.Thing thing in plan.Things.Where(thing => thing.Kind is "shoal" or "reef" or "raiders" or "camp"))
                Assert.DoesNotThrow(() => Species.Get(thing.Word(0)), thing.Word(0));
        }
    }
}
