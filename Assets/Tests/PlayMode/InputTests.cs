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
    /// <summary>Tries to make keys stick, get lost or fight each other.</summary>
    public sealed class InputTests : GameTest
    {
        IEnumerator Begin()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 60f;
            yield return Frames(4);
        }

        static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        IEnumerator HoldFor2Frames(params Key[] keys)
        {
            Hold(keys);
            yield return Frames(2);
        }

        [UnityTest]
        public IEnumerator TheNewestOfTwoOppositeKeysWins()
        {
            yield return Begin();
            yield return HoldFor2Frames(Key.A);
            Assert.AreEqual(Vector2.left, Player.MoveInput);
            yield return HoldFor2Frames(Key.A, Key.D);
            Assert.AreEqual(Vector2.right, Player.MoveInput, "should turn at once, not stop");
            yield return HoldFor2Frames(Key.A);
            Assert.AreEqual(Vector2.left, Player.MoveInput, "the first is still held");
            yield return HoldFor2Frames(Key.S, Key.W);
            yield return HoldFor2Frames(Key.S);
            Assert.AreEqual(Vector2.down, Player.MoveInput);
            yield return HoldFor2Frames();
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
        }

        [UnityTest]
        public IEnumerator MashingKeysNeverLeavesOneBehind()
        {
            yield return Begin();
            Health.Protect(1000f);
            var random = new System.Random(5);
            Key[] keys = { Key.W, Key.A, Key.S, Key.D, Key.UpArrow, Key.LeftArrow, Key.DownArrow, Key.RightArrow, Key.LeftShift, Key.Space, Key.C, Key.F };
            for (int round = 0; round < 400; round++)
            {
                // Sometimes many changes within the same frame.
                Key[] held = null;
                for (int i = random.Next(1, 5); i > 0; i--)
                {
                    held = keys.Where(_ => random.NextDouble() < 0.3).ToArray();
                    Hold(held);
                }
                yield return Frames(2);
                bool left = held.Contains(Key.A) || held.Contains(Key.LeftArrow), right = held.Contains(Key.D) || held.Contains(Key.RightArrow);
                bool down = held.Contains(Key.S) || held.Contains(Key.DownArrow), up = held.Contains(Key.W) || held.Contains(Key.UpArrow);
                string about = $"round {round}, holding {string.Join(' ', held)}, moves {Player.MoveInput}";
                Check(left, right, Player.MoveInput.x, about);
                Check(down, up, Player.MoveInput.y, about);
                Assert.AreEqual(held.Contains(Key.LeftShift) && Player.MoveInput != Vector2.zero, Player.IsSprinting, about);
            }
            yield return HoldFor2Frames();
            Assert.AreEqual(Vector2.zero, Player.MoveInput);

            static void Check(bool low, bool high, float moves, string about)
            {
                if (low && high) Assert.AreNotEqual(0f, moves, about);
                else Assert.AreEqual(high ? 1 : low ? -1 : 0, Mathf.Abs(moves) < 0.01f ? 0 : (int)Mathf.Sign(moves), about);
            }
        }

        [UnityTest]
        public IEnumerator APressShorterThanAFrameStillCounts()
        {
            yield return Begin();
            Hold(Key.LeftShift);
            Hold();
            yield return Frames(3);
            Assert.IsTrue(Player.IsDashing);
        }

        [UnityTest]
        public IEnumerator NothingSticksWhenControlIsTakenAway()
        {
            yield return Begin();
            var input = Player.GetComponent<PlayerInputManager>();
            yield return HoldFor2Frames(Key.D, Key.LeftShift, Key.Space);
            Assert.IsTrue(Player.IsMouthOpen);
            input.enabled = false;
            yield return null;
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
            Assert.IsFalse(Player.IsMouthOpen);
            Health.Revive();
            yield return Frames(2);
            Assert.IsFalse(input.enabled, "coming back to life should not give control back too early");
            Assert.AreEqual(Vector2.zero, Player.MoveInput);

            yield return HoldFor2Frames(Key.A, Key.Space);
            input.enabled = true;
            yield return Frames(2);
            Assert.AreEqual(Vector2.left, Player.MoveInput, "directions count at once");
            Assert.IsFalse(Player.IsMouthOpen, "the mouth has to be pressed anew");
            yield return HoldFor2Frames();
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
            yield return HoldFor2Frames(Key.Space);
            Assert.IsTrue(Player.IsMouthOpen);
        }

        [UnityTest]
        public IEnumerator KeysFromBeforeTheGameHadFocusAreIgnored()
        {
            yield return Begin();
            yield return HoldFor2Frames(Key.A, Key.LeftShift);
            Player.SendMessage("OnApplicationFocus", false, SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(Vector2.zero, Player.MoveInput, "should let go when another program takes over");
            Player.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
            yield return Frames(5);
            Assert.AreEqual(Vector2.zero, Player.MoveInput, "may be stuck, or not meant for the game");
            yield return HoldFor2Frames(Key.A, Key.D);
            Assert.AreEqual(Vector2.right, Player.MoveInput, "other keys work");
            yield return HoldFor2Frames();
            yield return HoldFor2Frames(Key.A);
            Assert.AreEqual(Vector2.left, Player.MoveInput, "works again once it has been released");
        }

        [UnityTest]
        public IEnumerator ADriftingStickDoesNotDisturbTheKeys()
        {
            yield return Begin();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0.17f, 0.08f) });
                yield return Frames(2);
                Assert.AreEqual(Vector2.zero, Player.MoveInput, "drift");
                yield return HoldFor2Frames(Key.A);
                Assert.AreEqual(Vector2.left, Player.MoveInput);
                yield return HoldFor2Frames();
                Assert.AreEqual(Vector2.zero, Player.MoveInput);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, 1f) });
                yield return Frames(2);
                Assert.AreEqual(1f, Player.MoveInput.y, 0.01f);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return Frames(2);
            Assert.AreEqual(Vector2.zero, Player.MoveInput, "pulled out while it was held");
        }

#if !OLD_INPUT
        [UnityTest]
        public IEnumerator KeysThatNobodyHoldsAreLetGoOf()
        {
            yield return Begin();
            var really = new System.Collections.Generic.HashSet<Key>();
            var stuck = new StuckKeys(new[] { Key.A, Key.D, Key.W }, really.Contains);

            // A system that never says anything is down can't be believed.
            Hold(Key.A);
            for (float end = Time.unscaledTime + 0.3f; Time.unscaledTime < end; stuck.Check(Keyboard)) yield return null;
            Assert.IsFalse(stuck.IsTrusted);
            Assert.AreEqual(Vector2.left, Player.MoveInput);

            really.UnionWith(new[] { Key.A, Key.W });
            Hold(Key.A, Key.W, Key.LeftShift);
            for (float end = Time.unscaledTime + 0.3f; Time.unscaledTime < end; stuck.Check(Keyboard)) yield return null;
            Assert.IsTrue(stuck.IsTrusted);
            Assert.AreEqual(-1f, Mathf.Sign(Player.MoveInput.x));

            // A is released, but nobody tells the game.
            really.Remove(Key.A);
            for (float end = Time.unscaledTime + 0.3f; Time.unscaledTime < end; stuck.Check(Keyboard)) yield return null;
            yield return Frames(2);
            Assert.AreEqual(Vector2.up, Player.MoveInput, "only the stuck one is let go of");
            Assert.IsTrue(Player.IsSprinting);
        }
#endif
    }
}
#endif
