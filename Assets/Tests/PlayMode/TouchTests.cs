#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace LightSnack.Tests
{
    /// <summary>Plays with thumbs.</summary>
    public sealed class TouchTests : DeepTest
    {
        Touchscreen screen;

        [SetUp]
        public void AddScreen()
        {
            screen = InputSystem.AddDevice<Touchscreen>();
            ScreenFit.Pretend = (2.6f, Vector4.zero);
        }

        [TearDown]
        public void RemoveScreen()
        {
            InputSystem.RemoveDevice(screen);
            ScreenFit.Pretend = null;
        }

        void Touch(int id, TouchPhase phase, Vector2 place) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = place });

        IEnumerator Down(int id, Vector2 place)
        {
            Touch(id, TouchPhase.Began, place);
            yield return Frames(2);
        }

        IEnumerator Move(int id, Vector2 place)
        {
            Touch(id, TouchPhase.Moved, place);
            yield return Frames(2);
        }

        IEnumerator Up(int id, Vector2 place)
        {
            Touch(id, TouchPhase.Ended, place);
            yield return Frames(2);
        }

        static float Unit => TouchControls.Current.GetComponent<Canvas>().scaleFactor;
        static Vector2 StickPlace => new(Screen.width * 0.2f, Screen.height * 0.35f);

        static Vector2 PlaceOf(string act)
        {
            TouchLayout.Spot spot = TouchLayout.Spots.First(one => one.Act == act);
            Vector2 place = spot.Place * (Unit * TouchLayout.Scale);
            bool isLeft = TouchLayout.IsLeftHanded && !spot.IsAtTop;
            return new Vector2(isLeft ? place.x : Screen.width - place.x, spot.IsAtTop ? Screen.height - place.y : place.y);
        }

        static Vector2 MenuPlace => new(Screen.width - 70f * Unit, Screen.height - 70f * Unit);

        /// <summary>The buttons come with the first touch.</summary>
        IEnumerator BeginWithTouch()
        {
            yield return Begin();
            yield return Down(99, StickPlace);
            yield return new WaitForSeconds(0.3f);
            yield return Up(99, StickPlace);
            Assert.IsTrue(Controls.UsesTouch);
        }

        [UnityTest]
        public IEnumerator FamilyCallClearsTheDodgeButton()
        {
            yield return BeginWithTouch();
            Vector2 view = ((RectTransform)Hud.Current.transform).rect.size;
            Vector2 button = PlaceOf("dodge") / Unit;
            Vector2 edge = new(view.x - 102f, button.y);
            Assert.IsTrue(TouchControls.Current.CoversMark(edge, 42f));
            Vector2 world = Camera.main.ScreenToWorldPoint(edge * Unit);
            Vector2 centre = Camera.main.transform.position;
            Cage.All.Single().transform.position = centre + (world - centre) * 3f;
            Game.Signal.Tick(true, PlayerBody.position, 20f);
            yield return Frames(3);
            foreach (string icon in new[] { "icon_heart", "icon_arrow" })
            {
                var mark = Hud.Current.GetComponentsInChildren<UnityEngine.UI.Image>().Single(i =>
                    i.enabled && i.transform.parent.name == "Marks" && i.sprite != null && i.sprite.name == icon);
                Vector2 at = mark.rectTransform.anchoredPosition;
                Assert.Greater(at.x, view.x - 110f);
                Assert.IsFalse(TouchControls.Current.CoversMark(at, icon == "icon_heart" ? 42f : 27f));
            }
        }

        [UnityTest]
        public IEnumerator BothThumbsWorkAtTheSameTime()
        {
            yield return BeginWithTouch();
            yield return Down(1, StickPlace);
            yield return Move(1, StickPlace + Vector2.right * (90f * Unit));
            Assert.Greater(Player.MoveInput.x, 0.6f);
            Assert.AreEqual(0f, Player.MoveInput.y, 0.01f);
            Assert.IsFalse(Player.IsSprinting);

            yield return Down(2, PlaceOf("mouth"));
            Assert.IsTrue(Player.IsMouthOpen);
            Assert.Greater(Player.MoveInput.x, 0.6f, "still steers");
            yield return Up(2, PlaceOf("mouth"));
            Assert.IsFalse(Player.IsMouthOpen);

            yield return Move(1, StickPlace + Vector2.right * (240f * Unit));
            Assert.IsTrue(Player.IsSprinting, "further is faster");
            yield return new WaitForSeconds(0.3f);
            yield return Up(1, StickPlace + Vector2.right * (240f * Unit));
            yield return Frames(2);
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
            Assert.IsFalse(Player.IsSprinting);
        }

        [UnityTest]
        public IEnumerator AFlickDashes()
        {
            yield return BeginWithTouch();
            yield return new WaitForSeconds(0.5f);
            Touch(1, TouchPhase.Began, StickPlace);
            yield return null;
            Touch(1, TouchPhase.Moved, StickPlace + Vector2.right * (110f * Unit));
            yield return null;
            Touch(1, TouchPhase.Ended, StickPlace + Vector2.right * (110f * Unit));
            bool hasDashed = false;
            for (int i = 0; i < 6; i++)
            {
                yield return null;
                hasDashed |= Player.IsDashing;
            }
            Assert.IsTrue(hasDashed);
        }

        [UnityTest]
        public IEnumerator ThePauseButtonLetsGoOfEverything()
        {
            yield return BeginWithTouch();
            yield return Down(1, StickPlace);
            yield return Move(1, StickPlace + Vector2.right * (90f * Unit));
            yield return Down(2, MenuPlace);
            Assert.IsTrue(Menu.Current.IsOpen);
            Assert.AreEqual(Vector2.zero, Player.MoveInput);
            yield return Up(2, MenuPlace);
            yield return Up(1, StickPlace);
            yield return Tap(Key.Escape);
            yield return Frames(3);
            Assert.IsFalse(Menu.Current.IsOpen);
            Assert.AreEqual(Vector2.zero, Player.MoveInput, "nobody touches the stick any more");
        }

        [UnityTest]
        public IEnumerator ButtonsCanBeMovedAndGivenSomethingElseToDo()
        {
            yield return BeginWithTouch();
            Vector2 old = PlaceOf("mouth");
            TouchLayout.Spot spot = TouchLayout.Spots.First(one => one.Act == "mouth");
            var next = new Vector2(Screen.width * 0.75f, Screen.height * 0.55f);
            Menu.Current.Open();
            Menu.Current.Go(new TouchPage());
            yield return Frames(3);
            yield return Down(1, old);
            yield return Move(1, (old + next) * 0.5f);
            yield return Move(1, next);
            yield return Up(1, next);
            Menu.Current.Close();
            yield return Frames(4);

            TouchLayout.Load();
            Assert.Less(Vector2.Distance(PlaceOf("mouth"), next), 6f, "it stays where it was dropped");
            yield return Down(2, next);
            Assert.IsTrue(Player.IsMouthOpen);
            yield return Up(2, next);

            string[] usual = TouchLayout.Spots.Select(one => one.Act).ToArray();
            TouchLayout.Change(spot, 1);
            TouchLayout.Change(spot, 1);
            Assert.AreNotEqual("mouth", spot.Act);
            Assert.AreEqual(2, TouchLayout.Spots.Where((one, i) => one.Act != usual[i]).Count(), "only two buttons trade places");
            Assert.AreEqual(1, TouchLayout.Spots.Count(one => one.Act == spot.Act), "two buttons never do the same");
            TouchLayout.Reset();
            Assert.AreEqual("mouth", spot.Act);
            Assert.Less(Vector2.Distance(PlaceOf("mouth"), old), 1f);
        }

        [UnityTest]
        public IEnumerator TheHandsCanTradePlaces()
        {
            yield return BeginWithTouch();
            TouchLayout.SetLeftHanded(true);
            yield return Down(1, new Vector2(Screen.width - StickPlace.x, StickPlace.y));
            yield return Move(1, new Vector2(Screen.width - StickPlace.x, StickPlace.y + 90f * Unit));
            Assert.Greater(Player.MoveInput.y, 0.6f);
            yield return Down(2, PlaceOf("mouth"));
            Assert.Less(PlaceOf("mouth").x, Screen.width * 0.5f);
            Assert.IsTrue(Player.IsMouthOpen);
        }
    }
}
#endif
