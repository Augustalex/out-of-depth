#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    public class PlayerTests : GameTest
    {
        [UnityTest]
        public IEnumerator SpaceEatsFishAndFillsHunger()
        {
            yield return StartGame();
            float hunger = Hunger.Hunger;
            GameObject fish = Spawn("MediumFish", Player.GetComponent<Eater>().MouthPosition);

            Hold(Key.Space);
            yield return null;
            yield return null;
            Assert.IsTrue(Player.IsMouthOpen, "space should open the mouth");
            Hold();
            yield return null;
            yield return null;

            Assert.IsFalse(Player.IsMouthOpen);
            Assert.IsTrue(fish == null, "the fish should be eaten");
            Assert.AreEqual(hunger + 0.1f, Hunger.Hunger, 0.02f, "one fish should count once");
            Assert.Greater(All<FadeOutOverTime>().Length, 2, "there should be blood");
        }

        [UnityTest]
        public IEnumerator DashLastsWhileHeldAndEndsOnRelease()
        {
            yield return StartGame();
            Hold(Key.D);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(5f, PlayerBody.linearVelocity.x, 0.5f, "swimming speed");

            Hold(Key.D, Key.LeftShift);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(15f, PlayerBody.linearVelocity.x, 1f, "dash speed");

            Hold(Key.D);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(5f, PlayerBody.linearVelocity.x, 0.5f, "speed after letting go");

            Hold(Key.D, Key.LeftShift);
            yield return new WaitForSeconds(0.2f);
            Assert.IsFalse(Player.IsDashing, "needs rest between dashes");
        }

        [UnityTest]
        public IEnumerator ArrowKeysAndGamepadMoveTheFish()
        {
            yield return StartGame();
            Hold(Key.LeftArrow);
            yield return new WaitForSeconds(0.2f);
            Assert.Less(PlayerBody.linearVelocity.x, -4f);
            Hold();
            yield return new WaitForSeconds(0.1f);

            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
                yield return new WaitForSeconds(0.2f);
                Assert.Greater(PlayerBody.linearVelocity.x, 4f);
                Assert.IsTrue(Player.IsMouthOpen);
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
            }
        }

        [UnityTest]
        public IEnumerator TouchSteersAndStopsWhenTheFingerLifts()
        {
            yield return StartGame();
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                var right = new Vector2(Screen.width * 0.5f + Screen.height * 0.4f, Screen.height * 0.5f);
                Touch(screen, UnityEngine.InputSystem.TouchPhase.Began, right);
                yield return new WaitForSeconds(0.2f);
                Assert.Greater(PlayerBody.linearVelocity.x, 4f, "should swim towards the finger");
                Assert.IsTrue(Player.IsMouthOpen);

                Touch(screen, UnityEngine.InputSystem.TouchPhase.Ended, right);
                yield return new WaitForSeconds(0.2f);
                Assert.Less(PlayerBody.linearVelocity.magnitude, 0.5f, "should stop when the finger lifts");
                Assert.IsFalse(Player.IsMouthOpen);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        static void Touch(Touchscreen screen, UnityEngine.InputSystem.TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = phase, position = position });

        [UnityTest]
        public IEnumerator SnusSpeedsTheFishUp()
        {
            yield return StartGame();
            var snus = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Images/Fx/SnusPrilla.prefab");
            Object.Instantiate(snus, Player.GetComponent<Eater>().MouthPosition, Quaternion.identity);
            yield return Tap(Key.Space);
            Hold(Key.D);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(7.5f, PlayerBody.linearVelocity.x, 0.7f);
        }

        [UnityTest]
        public IEnumerator HappyAnimationEndsWhereItStarted()
        {
            yield return StartGame();
            Vector2 start = PlayerBody.position;
            var happy = Player.GetComponent<HappyAnimation>();
            yield return Tap(Key.H);
            Assert.IsTrue(happy.IsPlaying);
            float farthest = 0f;
            yield return WaitUntil(() =>
            {
                farthest = Mathf.Max(farthest, Vector2.Distance(start, Player.transform.position));
                return !happy.IsPlaying;
            }, 4f, "the animation never ended");
            Assert.AreEqual(2f, farthest, 0.2f, "should swim a full circle");
            Assert.Less(Vector2.Distance(start, Player.transform.position), 0.2f);
            Assert.IsTrue(PlayerBody.simulated);
        }

        [UnityTest]
        public IEnumerator BloodIsReused()
        {
            yield return StartGame();
            var blood = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Images/Fx/Blood/Blood.prefab");
            GameObject first = GlobalItemSpawner.Spawn(blood, Vector3.zero);
            GlobalItemSpawner.Despawn(first);
            Assert.IsFalse(first.activeSelf);
            GameObject second = GlobalItemSpawner.Spawn(blood, Vector3.one);
            Assert.AreSame(first, second);
            Assert.AreEqual(1f, second.GetComponent<SpriteRenderer>().color.a, 0.001f, "should be opaque again");
            for (int i = 0; i < 150; i++) GlobalItemSpawner.Spawn(blood, Vector3.zero);
            Assert.LessOrEqual(All<FadeOutOverTime>().Length, 100);
            yield return null;
        }
    }
}
#endif
