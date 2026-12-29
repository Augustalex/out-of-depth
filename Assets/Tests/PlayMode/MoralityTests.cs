#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LightSnack.Colonies;
using LightSnack.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace LightSnack.Tests
{
    /// <summary>What good and bad fish think of the player, whom they attack, and where they come from.</summary>
    public sealed class MoralityTests : DeepTest
    {
        static Colony Colony => Colony.Current;
        static Morality Morality => Colony.Morality;

        /// <summary>An empty place with room to all sides.</summary>
        IEnumerator BeginAlone()
        {
            yield return Begin();
            foreach (Shoal shoal in All<Shoal>()) shoal.enabled = false;
            foreach (Reef reef in Reef.All) reef.enabled = false;
            foreach (Camp camp in Camp.All) camp.enabled = false;
            foreach (ColonyFish fish in ColonyFish.All.ToArray()) Object.DestroyImmediate(fish.gameObject);
            Game.Teleport(LevelMap.Current.NearestOpen(Colony.LeaderPosition + new Vector2(30f, 4f), 9f));
            yield return Frames(2);
        }

        static ColonyFish Add(string species, Vector2 offset, Life life = Life.Wild)
        {
            Vector2 place = Colony.LeaderPosition + offset;
            ColonyFish fish = ColonyFish.Spawn(species, place, life == Life.Following ? Life.Wild : life, place, 5f, GameObject.Find("Content").transform);
            if (life == Life.Following) fish.Follow();
            return fish;
        }

        [UnityTest]
        public IEnumerator OnlyWhatIsSeenCounts()
        {
            yield return BeginAlone();
            ColonyFish victim = Add("worker", Vector2.right * 4f);
            Morality.OnEaten(victim);
            Assert.AreEqual(0f, Morality.Value, "nobody saw");
            ColonyFish friend = Add("worker", Vector2.up * 4f, Life.Following);
            Morality.OnEaten(victim);
            Assert.Less(Morality.Value, -0.1f, "a follower counts as well");
            float before = Morality.Value;
            ColonyFish raider = Add("raider", Vector2.left * 5f, Life.Raiding);
            Morality.OnEaten(raider);
            Assert.Greater(Morality.Value, before + 0.15f, "should make up for it in front of good fish");
            Morality.Change(-0.6f, "");
            Assert.IsTrue(Morality.IsBad);
            before = Morality.Value;
            Object.DestroyImmediate(friend.gameObject);
            Object.DestroyImmediate(victim.gameObject);
            Morality.OnEaten(raider);
            Assert.Less(Morality.Value, before, "bad fish respect someone who eats them");
            Colony.Arrive();
            Assert.AreEqual(0f, Morality.Value, "a new level is a new beginning");
            Assert.IsFalse(Morality.IsBad);
        }

        [UnityTest]
        public IEnumerator BadFishRespectTheBad()
        {
            yield return BeginAlone();
            Morality.Change(-0.7f, "");
            ColonyFish raider = Add("raider", Vector2.right * 6f, Life.Raiding);
            Assert.IsNull(Vitals.FindFoe(Colony.LeaderVitals, Colony.LeaderPosition, 20f), "should be no enemy");
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(1f, Colony.LeaderVitals.Part);
            Assert.AreEqual(Life.Raiding, raider.State);
            Hold(Key.F);
            yield return WaitUntil(() => raider.State == Life.Following, 6f, "should follow the light");
            Hold();
        }

        [UnityTest]
        public IEnumerator GoodFishDefendThemselvesAgainstTheBad()
        {
            yield return BeginAlone();
            ColonyFish worker = Add("worker", new Vector2(-7f, 2f)), puffer = Add("puffer", new Vector2(8f, 3f)), striker = Add("striker", new Vector2(9f, -1f));
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(Life.Wild, striker.State, "nobody minds the neutral");
            Vector2 stood = puffer.Position;
            Morality.Change(-0.7f, "");
            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(Life.Hunting, striker.State);
            Assert.IsTrue(puffer.GetComponent<BlowFishController>().IsPuffed, "should puff up");
            yield return new WaitForSeconds(1f);
            Assert.Less(Vector2.Distance(stood, puffer.Position), 4f, "should stay where it is");
            Assert.Greater(Vector2.Distance(worker.Position, Colony.LeaderPosition), 9f, "should flee");
            Morality.Change(0.7f, "");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(Life.Wild, striker.State, "should forgive");
        }

        [UnityTest]
        public IEnumerator TheBadTurnOnTheirOwnAndFeast()
        {
            yield return BeginAlone();
            Morality.Change(-0.7f, "");
            ColonyFish victim = Add("raider", Vector2.right * 6f, Life.Following), other = Add("lancer", Vector2.right * 9f, Life.Following);
            yield return Frames(3);
            victim.Vitals.TakeHit(2f, Colony.LeaderVitals, Colony.LeaderPosition);
            Assert.AreEqual(Life.Raiding, victim.State, "should not take that");
            float before = Morality.Value;
            yield return WaitUntil(() => victim == null || victim.IsDead, 12f, "the other one should finish it");
            yield return WaitUntil(() => other.IsWellFed, 12f, "and eat it");
            Assert.Less(Morality.Value, before);
        }

        [UnityTest]
        public IEnumerator FedFollowersGetStronger()
        {
            yield return BeginAlone();
            ColonyFish striker = Add("striker", Vector2.right * 5f, Life.Following);
            striker.Vitals.TakeHit(3f, null, striker.Position);
            striker.Feed(0.5f);
            Assert.AreEqual(1f, striker.Vitals.Part, 0.01f);
            Assert.IsTrue(striker.IsWellFed);
            Assert.Greater(Morality.Value, 0f);
        }

        [UnityTest]
        public IEnumerator EnemiesTakeThePlayerLast()
        {
            yield return BeginAlone();
            ColonyFish worker = Add("worker", Vector2.left * 4f, Life.Following);
            ColonyFish raider = Add("raider", Vector2.right * 6f, Life.Raiding);
            worker.enabled = false;
            raider.Vitals.TakeHit(0.5f, Colony.LeaderVitals, Colony.LeaderPosition);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector2.Distance(raider.Interest, worker.Position), 1f, "should go for the follower, though the player is closer and hurt it");
            worker.enabled = true;
            Object.DestroyImmediate(worker.gameObject);
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector2.Distance(raider.Interest, Colony.LeaderPosition), 1f, "nobody else is left");
        }

        [UnityTest]
        public IEnumerator NobodyTurnsUpInView()
        {
            yield return Begin();
            Camp camp = Camp.All[0];
            Game.Teleport(LevelMap.Current.NearestOpen(camp.Middle + Vector2.up * 5f, 3f));
            yield return new WaitForSeconds(1f);
            foreach (ColonyFish fish in ColonyFish.All.ToArray())
                if (Vector2.Distance(fish.Position, camp.Middle) < 40f) Object.DestroyImmediate(fish.gameObject);
            var known = new HashSet<ColonyFish>(ColonyFish.All);
            int arrived = 0;
            Time.timeScale = 4f;
            for (float end = Time.time + 50f; Time.time < end && arrived < 2;)
            {
                yield return null;
                foreach (ColonyFish fish in ColonyFish.All)
                {
                    if (!known.Add(fish)) continue;
                    arrived++;
                    Assert.IsFalse(CameraView.Contains(fish.Position, 1f), $"{fish.Species.Name} at {fish.Position} turned up in {CameraView.Area}");
                }
            }
            Time.timeScale = 1f;
            Assert.AreEqual(2, arrived, "others should have come");
        }

        [TearDown]
        public void NormalSpeed() => Time.timeScale = 1f;
    }
}
#endif
