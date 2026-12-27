#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    /// <summary>The menu, and changing the controls in it.</summary>
    public sealed class MenuTests : DeepTest
    {
        static T PageOf<T>() where T : MenuPage => Menu.Current.Page as T;

        IEnumerator OpenControls()
        {
            yield return Tap(Key.Escape);
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.Enter);
        }

        [UnityTest]
        public IEnumerator TimeStandsStillAndNothingReachesTheFish()
        {
            yield return Begin();
            yield return Tap(Key.Escape);
            Assert.IsTrue(Menu.Current.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Vector2 place = PlayerBody.position;
            Hold(Key.D, Key.LeftShift);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(place, PlayerBody.position);
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
            Hold();
            yield return Frames(2);

            // Space chooses what is picked, which is to go on. It may not open the mouth too.
            Hold(Key.Space);
            yield return Frames(6);
            Assert.IsFalse(Menu.Current.IsOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Player.IsMouthOpen, "the mouth has to be pressed anew");
            Hold();
            yield return Frames(2);
            Hold(Key.Space);
            yield return Frames(3);
            Assert.IsTrue(Player.IsMouthOpen);
        }

        [UnityTest]
        public IEnumerator EscapeGoesBackOnePageAtATime()
        {
            yield return Begin();
            yield return OpenControls();
            Assert.IsNotNull(PageOf<KeysPage>());
            yield return Tap(Key.Tab);
            Assert.IsNotNull(PageOf<PadPage>());
            yield return Tap(Key.Escape);
            Assert.IsNotNull(PageOf<PausePage>());
            yield return Tap(Key.Escape);
            Assert.IsFalse(Menu.Current.IsOpen);
        }

        [UnityTest]
        public IEnumerator AKeyCanBeChangedAndIsRemembered()
        {
            yield return Begin();
            yield return OpenControls();
            // Up is the first one.
            yield return Tap(Key.Enter);
            yield return Tap(Key.Escape);
            Assert.AreEqual("<Keyboard>/w", Bindings.Key("up", 0), "escape changes nothing");
            Assert.IsTrue(Menu.Current.IsOpen, "escape only stops asking");
            yield return Tap(Key.Enter);
            yield return Tap(Key.I);
            Assert.AreEqual("<Keyboard>/i", Bindings.Key("up", 0));
            yield return Tap(Key.Escape);
            yield return Tap(Key.Escape);

            Hold(Key.I);
            yield return Frames(2);
            Assert.AreEqual(Vector2.up, Player.MoveInput);
            Hold(Key.W);
            yield return Frames(2);
            Assert.AreEqual(Vector2.zero, Player.MoveInput, "the old key does nothing now");
            Hold();
            yield return Frames(2);

            Bindings.Load();
            Assert.AreEqual("<Keyboard>/i", Bindings.Key("up", 0), "it is saved");
            Bindings.ResetKeys();
            yield return Frames(2);
            Hold(Key.W);
            yield return Frames(2);
            Assert.AreEqual(Vector2.up, Player.MoveInput);
        }

        [Test]
        public void AKeyThatIsTakenTradesPlaces()
        {
            Bindings.Act robbed = Bindings.SetKey("mouth", 0, "<Keyboard>/e");
            Assert.AreEqual("ram", robbed.Name);
            Assert.AreEqual("<Keyboard>/space", Bindings.Key("ram", 0));
            Assert.AreEqual("<Keyboard>/e", Bindings.Key("mouth", 0));
            Bindings.SetKey("mouth", 0, "");
            Bindings.Load();
            Assert.AreEqual("", Bindings.Key("mouth", 0), "taking a key away is saved too");
        }

        [UnityTest]
        public IEnumerator GamepadButtonsTradePlaces()
        {
            yield return Begin();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                IEnumerator Press(GamepadButton button)
                {
                    InputSystem.QueueStateEvent(pad, new GamepadState(button));
                    yield return Frames(2);
                    InputSystem.QueueStateEvent(pad, new GamepadState());
                    yield return Frames(2);
                }

                yield return Press(GamepadButton.Start);
                yield return Press(GamepadButton.DpadDown);
                yield return Press(GamepadButton.South);
                Assert.IsNotNull(PageOf<PadPage>(), "it should open what is in the hands");
                // The left trigger, where the light is.
                yield return Press(GamepadButton.South);
                yield return Press(GamepadButton.South);
                Assert.Contains("<Gamepad>/buttonSouth", Bindings.Paths("shine"));
                Assert.Contains("<Gamepad>/leftTrigger", Bindings.Paths("mouth"));
                yield return Press(GamepadButton.Start);
                Assert.IsFalse(Menu.Current.IsOpen);

                InputSystem.QueueStateEvent(pad, new GamepadState { leftTrigger = 1f });
                yield return Frames(3);
                Assert.IsTrue(Player.IsMouthOpen);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
            yield return Frames(2);
            Assert.IsTrue(Menu.Current.IsOpen, "it should pause when the gamepad is gone");
        }

        [UnityTest]
        public IEnumerator ALevelCanBeStartedOver()
        {
            yield return Begin();
            DeepGame before = Game;
            yield return Tap(Key.Escape);
            for (int i = 0; i < 3; i++) yield return Tap(Key.DownArrow);
            yield return Tap(Key.Enter);
            Assert.IsNotNull(PageOf<AskAgainPage>());
            yield return Tap(Key.DownArrow);
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => DeepGame.Current != null && DeepGame.Current != before && DeepGame.Current.IsPlaying, 12f, "the level never started again");
            Assert.AreEqual(0, DeepGame.Current.Level);
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
#endif
