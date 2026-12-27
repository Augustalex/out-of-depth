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
    /// <summary>Plays the deep: followers, hunger, berries, raiders, bosses and the way through the levels.</summary>
    public sealed class ColonyTests : GameTest
    {
        const string SavedLevel = "deep.level";

        int savedLevel, savedFamily;
        DeepGame game;
        Colony colony;

        Transform Content => GameObject.Find("Content").transform;

        // The game saves how far the player has come, and that must survive the tests.
        [SetUp]
        public void KeepProgress()
        {
            savedLevel = PlayerPrefs.GetInt(SavedLevel, -1);
            savedFamily = PlayerPrefs.GetInt(Family.SavedAs, -1);
            PlayerPrefs.DeleteKey(Family.SavedAs);
        }

        [TearDown]
        public void RestoreProgress()
        {
            Time.timeScale = 1f;
            Restore(SavedLevel, savedLevel);
            Restore(Family.SavedAs, savedFamily);

            static void Restore(string name, int value)
            {
                if (value < 0) PlayerPrefs.DeleteKey(name);
                else PlayerPrefs.SetInt(name, value);
            }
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

        // ---- The mouse ----

        Mouse mouse;
        Vector2 pointer;
        bool isPressed;

        [SetUp]
        public void AddMouse()
        {
            pointer = Vector2.zero;
            isPressed = false;
            mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
        }

        [TearDown]
        public void RemoveMouse() => InputSystem.RemoveDevice(mouse);

        /// <summary>Points at a place in the water.</summary>
        void PointAt(Vector2 place)
        {
            Vector2 before = pointer;
            pointer = Camera.main.WorldToScreenPoint(place);
            Send(pointer - before + Vector2.one * 3f);
        }

        void Press(bool isHeld)
        {
            isPressed = isHeld;
            Send(Vector2.zero);
        }

        void Send(Vector2 moved) => InputSystem.QueueStateEvent(mouse,
            new MouseState { position = pointer, delta = moved }.WithButton(MouseButton.Left, isPressed));

        IEnumerator Click()
        {
            // Without having been told otherwise, straight ahead.
            if (pointer == Vector2.zero) PointAt(colony.LeaderPosition + Player.Facing * 9f);
            yield return null;
            Press(true);
            yield return null;
            yield return null;
            Press(false);
            yield return null;
            yield return null;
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

        BerryPatch VisitBerries()
        {
            BerryPatch patch = BerryPatch.All[0];
            game.Teleport(LevelMap.Current.NearestOpen(patch.Middle + Vector2.up * 2f, 2f));
            return patch;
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
            Vector2 ground = LevelMap.Current.FloorBelow(VisitBerries().Middle);
            foreach (BerryPatch patch in BerryPatch.All.ToArray()) Object.DestroyImmediate(patch.gameObject);
            yield return new WaitForSeconds(0.5f);
            var fish = new[] { Spawn("worker", Vector2.left * 3f, true), Spawn("stonehead", Vector2.right * 3f, true) };
            foreach (ColonyFish one in fish) one.Feed(0.3f - one.Food);
            Crumb.Scatter(ground + Vector2.up, 6, Content);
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
            yield return new WaitForSeconds(4.3f);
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
                InputSystem.QueueStateEvent(gamepad, new GamepadState(GamepadButton.West));
                yield return WaitUntil(() => colony.Followers.Count == 0, 2f, "X should make them stay");
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
            }
        }

        [UnityTest]
        public IEnumerator BerriesAreEatenWithoutBeingTold()
        {
            yield return Begin();
            ClearFish();
            BerryPatch patch = VisitBerries();
            var fish = new[] { Spawn("worker", Vector2.left * 3f, true), Spawn("worker", Vector2.right * 3f, true), Spawn("stonehead", Vector2.up * 2f, true) };
            foreach (ColonyFish one in fish)
            {
                one.Feed(0.3f - one.Food);
                one.Vitals.TakeHit(one.Vitals.MaxHealth * 0.6f, null, one.Position);
            }
            yield return WaitUntil(() => fish.All(one => one.Food > 0.9f && one.Vitals.Part > 0.9f), 15f, "everyone should get full and well");
            Assert.IsTrue(patch.Berries.Any(berry => berry.Food < 1f), "should be eaten from");
            Assert.IsTrue(fish.All(one => one.State == Life.Following), "should still follow");
        }

        [UnityTest]
        public IEnumerator WakesUpByTheBerriesItHasSeen()
        {
            yield return Begin();
            ClearFish();
            BerryPatch patch = VisitBerries();
            yield return null;
            yield return null;
            Assert.IsTrue(patch.IsKnown);
            Hunger.Hunger = 0f;
            Health.Protect(0f);
            yield return WaitUntil(() => Health.IsDead, 2f, "should die");
            yield return WaitUntil(() => !Health.IsDead && game.IsPlaying, 15f, "should wake up");
            Assert.Less(Vector2.Distance(patch.Middle, colony.LeaderPosition), 6f);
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
            Vector2 rubble = boulder.Place;
            int pebbles = Pickup.All.Count(thing => thing.Kind.IsPebble && Vector2.Distance(thing.Position, rubble) < 14f);
            yield return WaitUntil(() => boulder == null, 40f, "should break");
            Assert.GreaterOrEqual(Pickup.All.Count(thing => thing.Kind.IsPebble && Vector2.Distance(thing.Position, rubble) < 14f), pebbles + 4, "should break into pebbles");

            CrackedWall wall = CrackedWall.All[0];
            Vector2 place = wall.Place;
            Assert.IsFalse(LevelMap.Current.IsOpen(place, 0f));
            game.Teleport(LevelMap.Current.NearestOpen(place + Vector2.left * 14f, 2f));
            Projectile.Explode(place + Vector2.left * wall.Radius, 9f);
            yield return null;
            Assert.IsTrue(LevelMap.Current.IsOpen(place, 1f), "should be blown open");
        }

        [UnityTest]
        public IEnumerator BerriesGrowWhereACampWas()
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
            Assert.IsTrue(BerryPatch.All.Any(patch => Vector2.Distance(patch.Middle, place) < 6f));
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

        /// <summary>A quiet place with nothing lying about.</summary>
        void ClearAround()
        {
            ClearFish();
            foreach (Pickup old in Pickup.All.ToArray()) Object.DestroyImmediate(old.gameObject);
            foreach (Spittable old in Spittable.Loose.ToArray()) Object.DestroyImmediate(old.gameObject);
            game.Teleport(LevelMap.Current.NearestOpen(colony.LeaderPosition, 5f));
            Health.Protect(100f);
        }

        IEnumerator Collect(string kind, int count)
        {
            int before = Stomach.Current.Count(ItemKind.Get(kind));
            for (int i = 0; i < count; i++) Pickup.Create(Content, PlayerBody.position + new Vector2(1.5f - i * 0.4f, -1.8f), kind);
            yield return WaitUntil(() => Stomach.Current.Count(ItemKind.Get(kind)) == before + count, 3f, $"should pick up {kind} by itself");
        }

        [UnityTest]
        public IEnumerator PebblesArePickedUpByThemselvesAndHidden()
        {
            yield return Begin();
            ClearAround();
            ItemKind pebble = ItemKind.Get("pebble");
            var mouth = Player.GetComponent<PlayerMouth>();
            for (int i = 0; i < pebble.Most + 2; i++) Pickup.CreatePebble(Content, PlayerBody.position + new Vector2(i * 0.5f - 2f, -2.2f));
            yield return WaitUntil(() => Stomach.Current.Count(pebble) == pebble.Most, 4f, "should fill up");
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(pebble.Most, Stomach.Current.Count(pebble));
            Assert.AreEqual(2, Pickup.All.Count, "the rest stays where it is");
            Assert.AreEqual(MouthState.Closed, mouth.State, "should be free to eat");

            // With weapons all around, a bite is still a bite.
            ColonyFish friend = Spawn("worker", Vector2.right * 2f, true);
            friend.enabled = false;
            Hold(Key.Space);
            yield return new WaitForSeconds(0.4f);
            friend.BringTo(mouth.MouthPosition);
            yield return new WaitForFixedUpdate();
            Hold();
            yield return WaitUntil(() => friend.IsGone, 1f, "should eat the fish");
        }

        [UnityTest]
        public IEnumerator TheSelectorPicksWhatIsSpat()
        {
            yield return Begin();
            ClearAround();
            Stomach stomach = Stomach.Current;
            yield return Collect("pebble", 2);
            yield return Collect("needle", 1);
            yield return Collect("smoke", 1);
            Assert.AreEqual("pebble", stomach.Selected.Name);
            yield return Tap(Key.Q);
            Assert.AreEqual("needle", stomach.Selected.Name);
            yield return Tap(Key.Q);
            Assert.AreEqual("smoke", stomach.Selected.Name, "should pass over kinds that it doesn't have");
            yield return Tap(Key.Q);
            Assert.AreEqual("pebble", stomach.Selected.Name);
            yield return Tap(Key.Digit2);
            Assert.AreEqual("needle", stomach.Selected.Name);
            yield return Tap(Key.Digit3);
            Assert.AreEqual("needle", stomach.Selected.Name, "has no such thing");
            yield return Click();
            yield return new WaitForSeconds(0.1f);
            Assert.AreEqual(3, All<Projectile>().Length, "should spit needles and not pebbles");
            Assert.AreEqual(0, stomach.Count(ItemKind.Get("needle")));
            Assert.AreEqual(2, stomach.Count(ItemKind.Get("pebble")));
            Assert.AreEqual("smoke", stomach.Selected.Name, "should go on with the next kind");
        }

        [UnityTest]
        public IEnumerator PebblesHurtEnemiesAndMissFriends()
        {
            yield return Begin();
            ClearAround();
            yield return Collect("pebble", 2);
            var mouth = Player.GetComponent<PlayerMouth>();
            ItemKind pebble = ItemKind.Get("pebble");
            ColonyFish friend = Spawn("worker", Vector2.right * 2f, true);
            ColonyFish enemy = Spawn("raider", (Vector2)Player.Facing * 9f, false);
            enemy.Vitals.Side = Side.Raiders;
            enemy.enabled = false;
            // It has to have noticed that it is a friend first.
            yield return new WaitForSeconds(0.4f);
            friend.enabled = false;
            friend.BringTo((enemy.Position + mouth.MouthPosition) * 0.5f);
            PointAt(enemy.Position);
            yield return null;
            Press(true);
            yield return new WaitForSeconds(0.9f);
            // It has drifted a bit.
            PointAt(enemy.Position);
            yield return null;
            Assert.AreEqual(2, Stomach.Current.Count(pebble), "should wait for the button to be let go of");
            Press(false);
            yield return WaitUntil(() => enemy.Vitals.Part < 1f, 1.5f, "should hit the enemy, past the friend");
            Assert.AreEqual(1, Stomach.Current.Count(pebble));
            Assert.AreEqual(pebble.Damage, enemy.Vitals.MaxHealth - enemy.Vitals.Health, 0.01f);
            Assert.AreEqual(1f, friend.Vitals.Part, "should not hurt the friend");
        }

        [UnityTest]
        public IEnumerator PebblesFlyToTheMouse([Values(0, 1, 2, 3)] int number)
        {
            yield return Begin();
            ClearAround();
            yield return Collect("pebble", 1);
            // Up ahead, down ahead, behind, and straight up.
            Vector2 offset = new[] { new Vector2(9f, 6f), new Vector2(8f, -5f), new Vector2(-10f, 2f), new Vector2(0.2f, 9f) }[number];
            offset.x *= Player.Facing.x;
            Vector2 target = PlayerBody.position + offset;
            PointAt(target);
            yield return Click();
            yield return WaitUntil(() => Pickup.All.Count == 1, 1f, "should be spat");
            Pickup pebble = Pickup.All.Single();
            float closest = float.MaxValue;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                closest = Mathf.Min(closest, Vector2.Distance(pebble.Position, target));
                yield return null;
            }
            Assert.Less(closest, 1f, "should pass where the mouse is");
        }

        [UnityTest]
        public IEnumerator TheRightStickAimsAndTheTriggerSpits()
        {
            yield return Begin();
            ClearAround();
            yield return Collect("pebble", 1);
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                Vector2 aim = new Vector2(-Player.Facing.x, 0.5f).normalized;
                InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = aim, rightTrigger = 1f });
                yield return new WaitForSeconds(0.5f);
                InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = aim });
                yield return WaitUntil(() => Pickup.All.Count == 1, 1f, "should be spat");
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.Less(Vector2.Angle(aim, Pickup.All.Single().Body.linearVelocity), 12f);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator FollowersKeepAwayFromTheMouth()
        {
            yield return Begin();
            ClearAround();
            Health.Protect(100f);
            Hunger.Hunger = 1f;
            game.Teleport(LevelMap.Current.NearestOpen(new Vector2(75f, 145f), 6f));
            var fish = new List<ColonyFish>();
            for (int i = 0; i < 10; i++) fish.Add(Spawn(i % 3 == 0 ? "striker" : "worker", Random.insideUnitCircle.normalized * 5f, true));
            Hold(Key.Space);
            yield return new WaitForSeconds(1.2f);
            float inMouth = 0f, all = 0f;
            for (float t = 0f; t < 8f; t += Time.deltaTime)
            {
                // Back and forth, right through where they are.
                Hold(Key.Space, (int)(t / 1.6f) % 2 == 0 ? Key.A : Key.D);
                foreach (ColonyFish one in fish)
                {
                    all += Time.deltaTime;
                    if (Vector2.Distance(one.Position, Player.MouthPosition) < 1.3f) inMouth += Time.deltaTime;
                }
                yield return null;
            }
            Hold(Key.Space);
            yield return new WaitForSeconds(0.6f);
            Hold();
            yield return new WaitForSeconds(0.5f);
            Assert.Less(inMouth / all, 0.02f, "should hardly ever be where it bites");
            Assert.IsTrue(fish.All(one => !one.IsGone), "should not be eaten by mistake");
            Assert.IsTrue(fish.All(one => Vector2.Distance(one.Position, PlayerBody.position) < 16f), "should still stay close");
        }

        [UnityTest]
        public IEnumerator APebbleStunsAWildFish()
        {
            yield return Begin();
            ClearAround();
            yield return Collect("pebble", 1);
            ColonyFish fish = Spawn("stonehead", (Vector2)Player.Facing * 8f, false);
            fish.enabled = false;
            PointAt(fish.Position);
            yield return Click();
            yield return WaitUntil(() => fish.IsStunned, 1.5f, "should be hit");
            Assert.Less(fish.Vitals.Part, 1f, "should hurt a little");
            yield return new WaitForSeconds(0.8f);
            Pickup pebble = Pickup.All.Single();
            ItemKind kind = pebble.Kind;
            Assert.IsFalse(pebble.IsFlying);
            Vector2 place = pebble.Position;
            yield return new WaitForSeconds(1f);
            game.Teleport(LevelMap.Current.NearestOpen(place + Vector2.up, 1.5f));
            yield return WaitUntil(() => Stomach.Current.Count(kind) == 1, 2f, "can be picked up again");
        }

        [UnityTest]
        public IEnumerator APebbleIsDustAfterThreeHits()
        {
            yield return Begin();
            ClearAround();
            yield return Collect("pebble", 1);
            ItemKind kind = ItemKind.Get("pebble");
            ColonyFish enemy = Spawn("brute", (Vector2)Player.Facing * 8f, false);
            enemy.enabled = false;
            for (int hit = 1; hit <= Pickup.PebbleLives; hit++)
            {
                Assert.AreEqual(Pickup.PebbleLives - hit + 1, Stomach.Current.PebbleLives);
                float before = enemy.Vitals.Health;
                PointAt(enemy.Position);
                yield return Click();
                yield return WaitUntil(() => enemy.Vitals.Health < before, 1.5f, "should be hit");
                yield return null;
                if (hit == Pickup.PebbleLives) break;
                Pickup pebble = Pickup.All.Single();
                Assert.AreEqual(Pickup.PebbleLives - hit, pebble.Lives);
                yield return WaitUntil(() => pebble.IsFree, 3f, "should come to rest");
                pebble.Body.position = PlayerBody.position;
                yield return WaitUntil(() => Stomach.Current.Count(kind) == 1, 2f, "should be picked up again");
            }
            Assert.AreEqual(0, Pickup.All.Count, "should be gone");
        }

        [UnityTest]
        public IEnumerator FriendsClearTheLineOfFire()
        {
            yield return Begin();
            ClearAround();
            Hunger.Hunger = 1f;
            game.Teleport(LevelMap.Current.NearestOpen(new Vector2(75f, 145f), 6f));
            yield return Collect("pebble", 1);
            Vector2 way = Player.Facing;
            var fish = new List<ColonyFish>();
            for (int i = 0; i < 6; i++) fish.Add(Spawn("worker", way * (4f + i * 1.3f), true));
            yield return new WaitForSeconds(0.2f);
            // Holding on to the button to aim, for as long as one does.
            Vector2 lips = Player.MouthPosition;
            Press(true);
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                PointAt(Player.MouthPosition + way * 12f);
                yield return null;
            }
            lips = Player.MouthPosition;
            foreach (ColonyFish one in fish)
            {
                Vector2 offset = one.Position - lips;
                bool isAhead = Vector2.Dot(offset, way) is > 0f and < 14f;
                Assert.IsTrue(!isAhead || Mathf.Abs(offset.y) > one.Species.Radius * 0.8f, $"{offset} is in the way");
            }
            Press(false);
        }

        [UnityTest]
        public IEnumerator TheDeathOfAFollowerIsNoticed()
        {
            yield return Begin();
            ClearAround();
            ColonyFish friend = Spawn("worker", Vector2.right * 4f, true), stranger = Spawn("worker", Vector2.left * 6f, false);
            yield return new WaitForSeconds(0.4f);
            var died = new List<ColonyFish>();
            colony.Died += died.Add;
            stranger.Vitals.TakeHit(1000f, null, PlayerBody.position);
            friend.Vitals.TakeHit(1000f, null, PlayerBody.position);
            yield return null;
            CollectionAssert.AreEqual(new[] { friend }, died);
        }

        [UnityTest]
        public IEnumerator PebblesLieWithinReachInEveryLevel([Values(0, 1, 2)] int level)
        {
            yield return Begin(level);
            yield return new WaitForSeconds(2f);
            Pickup[] pebbles = Pickup.All.Where(thing => thing.Kind.IsPebble).ToArray();
            Debug.Log($"PEBBLES {level}: {pebbles.Length}, {pebbles.Count(pebble => pebble.Body.IsAwake())} awake");
            Assert.That(pebbles.Length, Is.InRange(15, 80), "some, but not everywhere");
            foreach (Pickup pebble in pebbles)
                Assert.Greater(LevelMap.Current.Distance(pebble.Position), 0.05f, $"{pebble.Position} is inside the rock");
        }

        [UnityTest]
        public IEnumerator BerriesRunOutAndGrowBackSlowly()
        {
            yield return Begin();
            ClearFish();
            BerryPatch patch = VisitBerries();
            Health.Protect(500f);
            ColonyFish eater = Spawn("worker", Vector2.left * 3f, true);
            foreach (BerryPatch.Berry berry in patch.Berries)
                for (int bite = 0; bite < 4; bite++) patch.Bite(berry, eater);
            Assert.IsFalse(patch.HasFood);
            Assert.AreEqual(0f, patch.FoodLeft);
            eater.Feed(0.3f - eater.Food);
            Time.timeScale = 12f;
            yield return new WaitForSeconds(50f);
            Assert.IsFalse(patch.HasFood, "should stay bare for long");
            Assert.Less(eater.Food, 0.35f, "there was nothing to eat");
            yield return WaitUntil(() => patch.HasFood, 70f, "should grow back in the end");
            Assert.Less(patch.FoodLeft, 0.4f, "but not all at once");
        }

        [UnityTest]
        public IEnumerator TheKilledSinkAndFeedMeatEaters()
        {
            yield return Begin();
            ClearAround();
            foreach (BerryPatch patch in BerryPatch.All.ToArray()) Object.DestroyImmediate(patch.gameObject);
            ColonyFish raider = Spawn("raider", Vector2.right * 5f, false);
            Vector2 before = raider.Position;
            raider.Vitals.TakeHit(1000f, null, before + Vector2.up);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(raider != null && raider.TryGetComponent(out Carcass _), "the body should stay");
            Assert.IsFalse(ColonyFish.All.Contains(raider), "but it is not one of the living");
            Assert.Less(raider.Position.y, before.y - 0.4f, "should sink");
            Assert.AreEqual(0, All<Crumb>().Length, "should not fall apart by itself");

            Meat meat = raider.GetComponent<Meat>();
            ColonyFish worker = Spawn("worker", Vector2.left * 3f, true);
            worker.Feed(0.3f - worker.Food);
            yield return new WaitForSeconds(3f);
            Assert.AreEqual(1f, meat.Part, "workers don't eat meat");
            ColonyFish striker = Spawn("striker", Vector2.up * 3f, true);
            striker.Feed(0.3f - striker.Food);
            yield return WaitUntil(() => striker.Food > 0.45f, 10f, "strikers do");
            Assert.Less(meat.Part, 1f);
            striker.Feed(-striker.Food + 0.1f);
            yield return WaitUntil(() => raider == null, 15f, "should be eaten up");
            Assert.Greater(Spittable.Loose.Count, 0, "should leave bones");
        }

        [UnityTest]
        public IEnumerator ThePlayerEatsTheDead()
        {
            yield return Begin();
            ClearAround();
            ColonyFish raider = Spawn("raider", Vector2.right * 5f, false);
            raider.Vitals.TakeHit(1000f, null, raider.Position);
            Spawn("worker", Vector2.up * 5f, false);
            yield return new WaitForSeconds(0.5f);
            Hunger.Hunger = 0.3f;
            var mouth = Player.GetComponent<PlayerMouth>();
            Hold(Key.Space);
            yield return new WaitForSeconds(0.3f);
            raider.transform.position = mouth.MouthPosition;
            Physics2D.SyncTransforms();
            yield return new WaitForFixedUpdate();
            Hold();
            yield return WaitUntil(() => mouth.IsLoaded, 6f, "should swallow it in one bite and keep the bones");
            Assert.Greater(Hunger.Hunger, 0.45f, "should be fed");
            Assert.AreEqual(0f, colony.Reputation.Fear, "nobody minds");
        }

        [UnityTest]
        public IEnumerator BittenFamilyAttacksUntilTheLightMakesPeace()
        {
            yield return Begin(2);
            Assert.AreEqual(2, colony.Followers.Count(fish => fish.IsFamily), "those from the levels before are along");
            foreach (ColonyFish fish in ColonyFish.All.ToArray())
                if (!fish.IsFamily) Object.DestroyImmediate(fish.gameObject);
            foreach (Shoal shoal in Object.FindObjectsByType<Shoal>()) shoal.enabled = false;
            Hunger.Hunger = 1f;
            ColonyFish[] family = colony.Followers.ToArray();
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(family[0].GetComponent<Edible>().Resists(), "too strong to swallow at once");
            Assert.IsTrue(family.All(fish => fish.IsAngry), "all of them mind");
            Assert.AreEqual(0, colony.Followers.Count);
            yield return WaitUntil(() => Hunger.Hunger < 0.9f, 12f, "should bite back");
            Health.Protect(100f);
            Hold(Key.F);
            yield return WaitUntil(() => family.All(fish => fish.State == Life.Following), 12f, "should forgive");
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
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(game.IsPlaying, "should not leave anyone locked in");
            yield return SwimOutThroughTheTunnel();
            yield return WaitUntil(() => game.Level == level + 1 && game.IsPlaying, 40f, "should reach the next level");
            Assert.AreEqual(level + 1, colony.Followers.Count, "the family comes along");
            Assert.IsTrue(colony.Followers.All(fish => fish.IsFamily), "the others stay behind");
            Assert.AreEqual(level + 1, Family.NumberAlong);
        }

        /// <summary>From the cage to the exit, with the real keys' speed and nothing but the way in the level.</summary>
        IEnumerator SwimOutThroughTheTunnel()
        {
            var grate = Object.FindAnyObjectByType<Grate>();
            PathFinder paths = PathFinder.Current;
            int exit = paths.AddGoal(game.Exit);
            game.Teleport(LevelMap.Current.NearestOpen(Cage.All[0].transform.position + Vector3.left * 5f, 2f));
            Assert.AreEqual(PathFinder.Unreachable, paths.DistanceTo(exit, PlayerBody.position), "the grate should be in the way");
            yield return OpenCage();
            yield return WaitUntil(() => grate == null, 8f, "the grate should go up");
            Player.GetComponent<PlayerInputManager>().enabled = false;
            yield return WaitUntil(() =>
            {
                if (game.IsPlaying) Player.SetMoveInput(paths.WayTo(exit, PlayerBody.position));
                return !game.IsPlaying;
            }, 25f, "should be able to swim out");
        }

        static IEnumerator OpenCage()
        {
            Cage cage = Cage.All.Single();
            for (int bite = 0; bite < 3; bite++) cage.GetComponentInChildren<Edible>().Resists();
            Assert.IsTrue(cage.IsOpen);
            yield return null;
            Assert.AreEqual(Life.Following, cage.Freed.State);
        }

        /// <summary>To the Warden, who is awake and about to do something.</summary>
        IEnumerator MeetTheWarden()
        {
            yield return Begin(2);
            Boss boss = Boss.Current;
            Health.Protect(300f);
            game.Teleport(LevelMap.Current.NearestOpen((Vector2)boss.transform.position + Vector2.left * 14f, 3f));
            yield return WaitUntil(() => boss.IsAwake, 4f, "should wake up");
        }

        [UnityTest]
        public IEnumerator TheWardenIsDizzyAfterACharge()
        {
            yield return MeetTheWarden();
            Boss boss = Boss.Current;
            var fish = new[] { Spawn("striker", Vector2.up * 3f, true), Spawn("worker", Vector2.down * 3f, true) };
            var biters = new HashSet<Vitals>();
            boss.Vitals.Hurt += (_, by, _) => biters.Add(by);
            // The player can't be hurt, so the charge can't end in a bite.
            yield return WaitUntil(() => boss.IsExposed, 14f, "should run into something");
            biters.Clear();
            yield return WaitUntil(() => fish.All(one => one == null || biters.Contains(one.Vitals)), 5f, "all followers should bite it");
            Assert.IsTrue(fish.Any(one => one != null));
        }

        [UnityTest]
        public IEnumerator ShiningBackBurstsTheWardensBulb()
        {
            yield return MeetTheWarden();
            Boss boss = Boss.Current;
            yield return WaitUntil(() => boss.IsExposed, 14f, "should charge first");
            yield return WaitUntil(() => !boss.IsExposed, 8f, "should get up");
            Hold(Key.F);
            // It would have charged again only after the light.
            yield return WaitUntil(() => boss.IsExposed, 9f, "should be dizzy from the light");
        }

        [UnityTest]
        public IEnumerator ABiteIntoTheWardenCanBeFelt()
        {
            yield return MeetTheWarden();
            Boss boss = Boss.Current;
            yield return WaitUntil(() => boss.IsExposed, 14f, "should run into something");
            // At its tail, far from the middle.
            game.Teleport((Vector2)boss.GetComponentInChildren<AnglerPuppet>().Body.TransformPoint(new Vector3(-2.2f, -0.4f)));
            float before = boss.Vitals.Health;
            Hold(Key.Space);
            yield return new WaitForSeconds(0.1f);
            Hold();
            yield return WaitUntil(() => boss.Vitals.Health < before - 0.025f * boss.Vitals.MaxHealth, 0.3f, "should take a visible bite");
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
            Time.timeScale = 3f;
            for (int stage = 0; stage < 3; stage++)
            {
                Boss.Current.Vitals.TakeHit(1000f, colony.LeaderVitals, PlayerBody.position);
                Assert.AreEqual(stage == 2, Boss.Current.Vitals.IsDead, "a third at a time");
                if (stage < 2) yield return WaitUntil(() => Boss.Current.Vitals.TakeHit(0.01f, colony.LeaderVitals, PlayerBody.position) > 0f, 25f, "should go on");
            }
            yield return WaitUntil(() => game.IsBossDefeated, 20f, "should fall");
            Assert.AreEqual(1, Cage.All.Count);
            game.Teleport(LevelMap.Current.NearestOpen(Cage.All[0].transform.position + Vector3.left * 6f, 2f));
            yield return WaitUntil(() => Cage.All.Any(cage => cage.HasSeenPlayer), 5f, "they should notice you");
        }
    }
}
#endif
