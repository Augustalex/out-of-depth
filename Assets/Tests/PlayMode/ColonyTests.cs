#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Items;
using LightSnack.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace LightSnack.Tests
{
    /// <summary>Plays the deep: followers, hunger, feasts, homes, raiders, bosses and the way through the levels.</summary>
    public sealed class ColonyTests : GameTest
    {
        const string SavedLevel = "deep.level";

        int savedLevel;
        DeepGame game;
        Colony colony;

        Transform Content => GameObject.Find("Content").transform;

        // The game saves how far the player has come, and that must survive the tests.
        [SetUp]
        public void KeepProgress() => savedLevel = PlayerPrefs.GetInt(SavedLevel, -1);

        [TearDown]
        public void RestoreProgress()
        {
            Time.timeScale = 1f;
            if (savedLevel < 0) PlayerPrefs.DeleteKey(SavedLevel);
            else PlayerPrefs.SetInt(SavedLevel, savedLevel);
        }

        IEnumerator Begin(int level = 0)
        {
            DeepGame.StartAt = level;
            SceneManager.LoadScene("Deep");
            yield return null;
            yield return null;
            game = DeepGame.Current;
            yield return WaitUntil(() => game.IsPlaying, 10f, "the level never started");
            FindPlayer();
            colony = Colony.Current;
        }

        /// <summary>Takes all other fish away, for a quiet place to test in.</summary>
        static void ClearFish()
        {
            foreach (ColonyFish fish in ColonyFish.All.ToArray()) Object.DestroyImmediate(fish.gameObject);
            foreach (Shoal shoal in Object.FindObjectsByType<Shoal>()) shoal.enabled = false;
        }

        ColonyFish Spawn(string species, Vector2 offset, bool follows)
        {
            Vector2 place = LevelMap.Current.NearestOpen(colony.LeaderPosition + offset, 1.5f);
            ColonyFish fish = ColonyFish.Spawn(species, place, Life.Wild, place, 4f, Content);
            if (follows) fish.Follow();
            return fish;
        }

        static string Touching(ColonyFish fish)
        {
            var touched = new List<Collider2D>();
            fish.GetComponent<Rigidbody2D>().GetContacts(touched);
            return touched.Count == 0 ? "nothing" : string.Join(" and ", touched.Select(other => other.name));
        }

        T Visit<T>() where T : Site
        {
            T site = Site.All.OfType<T>().First();
            game.Teleport(LevelMap.Current.NearestOpen(site.Middle + Vector2.up * 2f, 2f));
            return site;
        }

        [UnityTest]
        public IEnumerator TheLightWinsFollowers()
        {
            yield return Begin();
            ClearFish();
            ColonyFish fish = Spawn("worker", Vector2.right * 6f, false);
            Hold(Key.F);
            yield return WaitUntil(() => fish.State == Life.Following, 4f, "should follow the light");
            Assert.AreEqual(1, colony.Followers.Count);
            Hold(Key.A);
            yield return new WaitForSeconds(3f);
            Hold();
            yield return new WaitForSeconds(1.5f);
            Assert.Less(Vector2.Distance(fish.Position, PlayerBody.position), 14f, "should keep up");
        }

        [UnityTest]
        public IEnumerator EatingInFrontOfOthersIsRemembered()
        {
            yield return Begin();
            ClearFish();
            ColonyFish alone = Spawn("worker", Vector2.right * 3f, false);
            colony.Reputation.OnEaten(alone);
            Assert.AreEqual(0f, colony.Reputation.Fear, "nobody saw");
            Spawn("worker", Vector2.up * 4f, false);
            yield return null;
            colony.Reputation.OnEaten(alone);
            Assert.Greater(colony.Reputation.Fear, 0.02f, "somebody saw");
        }

        [UnityTest]
        public IEnumerator StarvingFollowersActLikeTheirKind()
        {
            yield return Begin();
            ClearFish();
            ColonyFish worker = Spawn("worker", Vector2.left * 3f, true);
            ColonyFish striker = Spawn("striker", Vector2.right * 4f, true);
            ColonyFish stonehead = Spawn("stonehead", Vector2.up * 4f, true);
            foreach (ColonyFish fish in new[] { worker, striker, stonehead }) fish.Feed(-2f);
            Health.Protect(20f);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(Life.Leaving, worker.State, "workers leave");
            Assert.AreEqual(Life.Turned, striker.State, "fighters turn on you");
            Assert.AreEqual(Life.Following, stonehead.State, "tanks stay");
            Assert.Less(stonehead.Vitals.Part, 0.99f, "but die slowly");
        }

        [UnityTest]
        public IEnumerator FollowersEatWhatIsOpened()
        {
            yield return Begin();
            ClearFish();
            Pasture pasture = Visit<Pasture>();
            yield return new WaitForSeconds(0.5f);
            var fish = new[] { Spawn("worker", Vector2.left * 3f, true), Spawn("striker", Vector2.right * 3f, true) };
            foreach (ColonyFish one in fish) one.Feed(0.3f - one.Food);
            Crumb.Scatter(pasture.Ground + Vector2.up, 6, Content);
            float end = Time.time + 12f;
            while (Time.time < end && !fish.All(one => one.Food > 0.65f)) yield return null;
            foreach (ColonyFish one in fish)
                Assert.Greater(one.Food, 0.65f, $"{one.Species.Name} at {one.Position} is {one.State}, touches {Touching(one)}, leader at {colony.LeaderPosition}, crumbs at "
                    + string.Join(' ', Object.FindObjectsByType<Crumb>().Select(crumb => crumb.Position)));
        }

        [UnityTest]
        public IEnumerator ATapOfTheLightCallsOnlyTheClosest()
        {
            yield return Begin();
            ClearFish();
            game.Teleport(LevelMap.Current.NearestOpen(colony.LeaderPosition, 9f));
            ColonyFish near = Spawn("worker", Vector2.right * 5f, false), far = Spawn("worker", Vector2.left * 8.5f, false);
            yield return Tap(Key.F);
            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(Life.Following, near.State, "a tap should be enough for the closest");
            Assert.AreEqual(Life.Wild, far.State, "should not notice a tap");
            Hold(Key.F);
            yield return WaitUntil(() => far.State == Life.Following, 3f, "should be reached when it is held");
        }

        [UnityTest]
        public IEnumerator TheLightRunsOnABatteryThatChargesByItself()
        {
            yield return Begin();
            ClearFish();
            float fed = Hunger.Hunger;
            Hold(Key.F);
            yield return WaitUntil(() => !colony.Light.IsShining && colony.Light.Battery <= 0f, 14f, "should run out");
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(colony.Light.IsShining, "should not flicker while the key is still held");
            Assert.Greater(colony.Light.Battery, 0.05f, "should charge");
            Assert.AreEqual(fed, Hunger.Hunger, 0.04f, "should not make it hungry");
            Hold();
            yield return null;
            yield return null;
            Hold(Key.F);
            yield return WaitUntil(() => colony.Light.IsShining, 0.5f, "should work again");
        }

        [UnityTest]
        public IEnumerator FollowersStayUntilTheyAreCalled()
        {
            yield return Begin();
            ClearFish();
            game.Teleport(LevelMap.Current.NearestOpen(colony.LeaderPosition, 9f));
            for (int i = 0; i < 4; i++) Spawn("worker", Random.insideUnitCircle * 4f, true);
            yield return new WaitForSeconds(1.5f);
            yield return Tap(Key.R);
            Assert.AreEqual(3, colony.Followers.Count, "a tap leaves one behind");
            Hold(Key.R);
            yield return WaitUntil(() => colony.Followers.Count == 0, 3f, "everyone should stay when it is held");
            Hold();
            ColonyFish[] left = ColonyFish.All.ToArray();
            Vector2[] places = left.Select(fish => fish.Position).ToArray();
            Hold(Key.A);
            yield return new WaitForSeconds(3f);
            for (int i = 0; i < left.Length; i++) Assert.Less(Vector2.Distance(places[i], left[i].Position), 5f, "should stay put");
            Hold(Key.D);
            yield return new WaitForSeconds(2.6f);
            Hold(Key.F);
            yield return WaitUntil(() => colony.Followers.Count == 4, 5f, "should come back to the light");
        }

        [UnityTest]
        public IEnumerator TriggersReachFurtherTheDeeperTheyArePressed()
        {
            yield return Begin();
            ClearFish();
            game.Teleport(LevelMap.Current.NearestOpen(colony.LeaderPosition, 9f));
            ColonyFish far = Spawn("worker", Vector2.left * 11f, false);
            far.enabled = false;
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 0.3f });
                yield return new WaitForSeconds(1.5f);
                Assert.IsTrue(colony.Light.IsShining);
                Assert.IsFalse(colony.Light.Covers(far.Position), "half pressed should not reach, however long it is held");
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftTrigger = 1f });
                yield return new WaitForSeconds(0.6f);
                Assert.IsTrue(colony.Light.Covers(far.Position), "all the way should reach");
                InputSystem.QueueStateEvent(gamepad, new GamepadState());
                Spawn("worker", Vector2.right * 3f, true);
                yield return null;
                InputSystem.QueueStateEvent(gamepad, new GamepadState { rightTrigger = 1f });
                yield return WaitUntil(() => colony.Followers.Count == 0, 2f, "the other trigger should make them stay");
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
            }
        }

        [UnityTest]
        public IEnumerator FeastsFillAndHeal()
        {
            yield return Begin();
            ClearFish();
            Pasture pasture = Visit<Pasture>();
            var fish = new[] { Spawn("worker", Vector2.left * 3f, true), Spawn("striker", Vector2.right * 3f, true), Spawn("stonehead", Vector2.up * 2f, true) };
            foreach (ColonyFish one in fish)
            {
                one.Feed(0.3f - one.Food);
                one.Vitals.TakeHit(one.Vitals.MaxHealth * 0.6f, null, one.Position);
            }
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(fish.All(one => one.Food < 0.35f), "should not eat before it may");
            yield return Tap(Key.E);
            Assert.AreEqual(pasture, Pasture.Open);
            yield return WaitUntil(() => fish.All(one => one.Food > 0.9f && one.Vitals.Part > 0.9f), 15f, "everyone should get full and well");
            yield return WaitUntil(() => Pasture.Open == null, 6f, "should be over when everyone is full");
            Assert.Less(pasture.Food, 0.95f, "should be eaten from");
        }

        [UnityTest]
        public IEnumerator HomesRaiseYoung()
        {
            yield return Begin();
            ClearFish();
            Nest nest = Visit<Nest>();
            Spawn("worker", Vector2.left * 3f, true);
            Spawn("worker", Vector2.right * 3f, true);
            yield return new WaitForSeconds(0.5f);
            Hold(Key.R);
            yield return WaitUntil(() => nest.Crew.Count == 2, 3f, "should move in when told to stay");
            Hold();
            Health.Protect(200f);
            Time.timeScale = 6f;
            yield return WaitUntil(() => colony.Followers.Count > 0, 60f, "young fish should follow whoever visits");
        }

        [UnityTest]
        public IEnumerator WoundsTakeFromWhatItHasEaten()
        {
            yield return Begin();
            ClearFish();
            Hunger.Hunger = 0.7f;
            yield return new WaitForSeconds(2.2f);
            ColonyFish raider = Spawn("raider", Vector2.right * 6f, false);
            colony.LeaderVitals.TakeHit(1f, raider.Vitals, raider.Position);
            Assert.AreEqual(0.5f, Hunger.Hunger, 0.02f);
            Assert.IsFalse(Health.IsDead);
            Health.Protect(0f);
            Hunger.Hunger = 0f;
            yield return WaitUntil(() => Health.IsDead, 1f, "an empty stomach is the end");
        }

        [UnityTest]
        public IEnumerator EnoughFollowersMoveABoulderAndBombsOpenWalls()
        {
            yield return Begin();
            Health.Protect(100f);
            Boulder boulder = Boulder.All[0];
            game.Teleport(LevelMap.Current.NearestOpen(boulder.Place + Vector2.left * 13f, 2f));
            Assert.IsFalse(boulder.TryRam(), "too heavy alone");
            for (int i = 0; i < boulder.Strength; i++) Spawn("worker", Random.insideUnitCircle * 3f, true);
            Assert.IsTrue(boulder.TryRam());
            yield return WaitUntil(() => boulder == null, 40f, "should break");

            CrackedWall wall = CrackedWall.All[0];
            Vector2 place = wall.Place;
            Assert.IsFalse(LevelMap.Current.IsOpen(place, 0f));
            game.Teleport(LevelMap.Current.NearestOpen(place + Vector2.left * 14f, 2f));
            Projectile.Explode(place + Vector2.left * wall.Radius, 9f);
            yield return null;
            Assert.IsTrue(LevelMap.Current.IsOpen(place, 1f), "should be blown open");
        }

        [UnityTest]
        public IEnumerator AConqueredCampBecomesAHome()
        {
            yield return Begin();
            Camp camp = Camp.All[0];
            Vector2 place = camp.Middle;
            Health.Protect(100f);
            game.Teleport(LevelMap.Current.NearestOpen(place + Vector2.up * 5f, 2f));
            yield return null;
            camp.Pole.TakeHit(1000f, colony.LeaderVitals, place);
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(0, Camp.All.Count);
            Assert.IsTrue(Site.All.OfType<Nest>().Any(nest => nest.IsConquered && Vector2.Distance(nest.Middle, place) < 6f));
        }

        [UnityTest]
        public IEnumerator FollowersAreNotEatenInAFight()
        {
            yield return Begin();
            ClearFish();
            game.Teleport(LevelMap.Current.NearestOpen(colony.LeaderPosition, 5f));
            Health.Protect(60f);
            ColonyFish friend = Spawn("worker", Vector2.right * 2f, true);
            ColonyFish enemy = Spawn("brute", Vector2.right * 8f, false);
            enemy.Vitals.Side = Side.Raiders;
            enemy.enabled = friend.enabled = false;
            var mouth = Player.GetComponent<PlayerMouth>();
            for (int bite = 0; bite < 2; bite++)
            {
                Hold(Key.Space);
                yield return new WaitForSeconds(0.4f);
                friend.BringTo(mouth.MouthPosition);
                yield return new WaitForFixedUpdate();
                Hold();
                yield return new WaitForSeconds(0.3f);
                if (bite == 0)
                {
                    Assert.IsFalse(friend.IsGone, "should be left alone next to an enemy");
                    Object.Destroy(enemy.gameObject);
                    yield return new WaitForSeconds(0.5f);
                }
            }
            Assert.IsTrue(friend.IsGone, "can be eaten in peace");
        }

        [UnityTest]
        public IEnumerator DodgingAvoidsHarm()
        {
            yield return Begin();
            ClearFish();
            Hold(Key.D, Key.C);
            yield return WaitUntil(() => Player.IsDodging, 1f, "should dodge");
            Assert.AreEqual(0f, colony.LeaderVitals.TakeHit(1f, null, PlayerBody.position));
            Assert.IsTrue(IsUnhurt);
        }

        [UnityTest]
        public IEnumerator BossesHoldTheWayToTheNextLevel([Values(0, 1)] int level)
        {
            yield return Begin(level);
            Boss boss = Boss.Current;
            Health.Protect(200f);
            game.Teleport(LevelMap.Current.NearestOpen((Vector2)boss.transform.position + new Vector2(-14f, 4f), 3f));
            for (int i = 0; i < 3; i++) Spawn("striker", Random.insideUnitCircle * 3f, true);
            yield return WaitUntil(() => boss.IsAwake, 4f, "should wake up");
            Time.timeScale = 3f;
            yield return WaitUntil(() => boss.IsExposed, 40f, "should be open to attacks at times");
            boss.Vitals.TakeHit(1000f, colony.LeaderVitals, PlayerBody.position);
            yield return WaitUntil(() => game.IsBossDefeated, 15f, "should fall");
            Time.timeScale = 3f;
            game.Teleport(game.Exit);
            yield return WaitUntil(() => game.Level == level + 1 && game.IsPlaying, 40f, "should reach the next level");
            Assert.AreEqual(0, colony.Followers.Count, "followers stay behind");
        }

        [UnityTest]
        public IEnumerator TheFamilyIsBehindTheLastGuard()
        {
            yield return Begin(2);
            Health.Protect(300f);
            Boss.Current.Vitals.TakeHit(1000f, colony.LeaderVitals, PlayerBody.position);
            Assert.IsFalse(Boss.Current.Vitals.IsDead, "nothing hurts it in its sleep");
            game.Teleport(LevelMap.Current.NearestOpen((Vector2)Boss.Current.transform.position + Vector2.left * 14f, 3f));
            yield return WaitUntil(() => Boss.Current.IsAwake, 4f, "should wake up");
            Boss.Current.Vitals.TakeHit(1000f, colony.LeaderVitals, PlayerBody.position);
            Time.timeScale = 3f;
            yield return WaitUntil(() => game.IsBossDefeated, 20f, "should fall");
            Assert.AreEqual(3, Cage.All.Count);
            game.Teleport(LevelMap.Current.NearestOpen(Cage.All[0].transform.position + Vector3.left * 6f, 2f));
            yield return WaitUntil(() => Cage.All.Any(cage => cage.HasSeenPlayer), 5f, "they should notice you");
        }
    }
}
#endif
