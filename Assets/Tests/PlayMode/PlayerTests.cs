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
        public IEnumerator SprintLastsUntilTheStaminaIsGone()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 60f;
            Hold(Key.D, Key.LeftShift);
            yield return new WaitForSeconds(1f);
            float lowest = float.MaxValue;
            for (float t = 0f; t < 4.5f; t += Time.deltaTime)
            {
                lowest = Mathf.Min(lowest, PlayerBody.linearVelocity.x);
                yield return null;
            }
            Assert.Greater(lowest, 10f, "should be just as fast all the way");
            Assert.Less(Player.Stamina.Amount, 0.3f);
            yield return WaitUntil(() => Player.Stamina.IsExhausted, 2.5f, "should use it all up");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Player.IsSprinting);
            Assert.Less(PlayerBody.linearVelocity.x, 7f, "should swim at its normal speed");
            yield return WaitUntil(() => Player.IsSprinting, 2.5f, "should go on when enough has come back");
            Hold();
            yield return WaitUntil(() => Player.Stamina.Amount >= 1f, 5f, "should come back with rest");
        }

        [UnityTest]
        public IEnumerator DashesAndDodgesArePaidWithStamina()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 60f;
            int refused = 0;
            Player.Stamina.Refused += () => refused++;
            Hold(Key.D);
            yield return new WaitForSeconds(0.8f);
            yield return Tap(Key.LeftShift, Key.D);
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(Player.IsDashing);
            Assert.Greater(PlayerBody.linearVelocity.x, 25f, "should be much faster than a sprint");
            Assert.AreEqual(1f - Stamina.DashCost, Player.Stamina.Amount, 0.03f);
            Assert.IsFalse(Player.TryDash(), "not twice at once");
            Assert.AreEqual(0, refused, "there is enough stamina, it is only too soon");
            yield return new WaitForSeconds(0.55f);
            Assert.IsTrue(Player.TryDash(), "a short moment is enough");
            yield return new WaitForSeconds(0.55f);
            Assert.IsFalse(Player.TryDash(), "should have too little left");
            Assert.AreEqual(1, refused, "should show it");
            Assert.IsTrue(Player.TryDodge(), "a dodge costs less");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(Player.TryDodge());
            Hold(Key.D, Key.LeftShift);
            yield return new WaitForSeconds(0.4f);
            Hold(Key.D);
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(Player.IsDashing, "a long press is no tap");
        }

        [UnityTest]
        public IEnumerator DodgesTheWayItMovesWithoutRolling()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 60f;
            Hold(Key.A, Key.W);
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Player.TryDodge());
            var way = new Vector2(-1f, 1f).normalized;
            while (Player.IsDodging)
            {
                yield return new WaitForFixedUpdate();
                if (!Player.IsDodging) break;
                Assert.Greater(Vector2.Dot(PlayerBody.linearVelocity, way), 12f);
                Assert.Less(Vector2.Angle(PlayerBody.linearVelocity, way), 5f);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, PlayerBody.rotation)), 70f, "should not roll over");
            }
        }

        [UnityTest]
        public IEnumerator SpeedChangesSmoothly()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 60f;
            float previous = 0f;
            Hold(Key.D, Key.LeftShift);
            for (float end = Time.time + 1f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                float speed = PlayerBody.linearVelocity.x;
                Assert.Less(speed - previous, 0.6f, "speed should never jump");
                Assert.Less(speed, 11.5f, "should not overshoot");
                previous = speed;
            }
        }

        [UnityTest]
        public IEnumerator BodyCollidesWhereItIsDrawn()
        {
            yield return StartGame();
            yield return new WaitForSeconds(0.2f);
            SpriteRenderer sprite = Player.transform.Find("CharacterControllerPivot")
                .GetComponentsInChildren<SpriteRenderer>().First(candidate => candidate.name == "Body");
            // The mesh has room to bulge, so look at the painted pixels.
            var art = new Texture2D(2, 2);
            art.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite.sprite.texture)));
            Color32[] pixels = art.GetPixels32();
            Bounds? painted = null;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 128) continue;
                var pixel = new Vector2(i % art.width, i / art.width);
                Vector3 place = sprite.transform.TransformPoint((pixel - sprite.sprite.pivot) / sprite.sprite.pixelsPerUnit);
                Bounds grown = painted ?? new Bounds(place, Vector3.zero);
                grown.Encapsulate(place);
                painted = grown;
            }
            Object.Destroy(art);
            Bounds drawn = painted.Value;
            Bounds solid = Player.GetComponent<PolygonCollider2D>().bounds;
            Assert.AreEqual(drawn.center.x, solid.center.x, 0.3f);
            Assert.AreEqual(drawn.center.y, solid.center.y, 0.3f);
            Assert.AreEqual(drawn.size.y, solid.size.y, 0.4f, "should be as tall as it looks");
            Assert.AreEqual(drawn.size.x, solid.size.x, 0.4f, "should be as long as it looks");
        }

        [UnityTest]
        public IEnumerator SwimmingPastSeaweedMovesItWithoutTouching()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position = new Vector2(PlayerBody.position.x, 7f);
            GameObject plant = Spawn("Seaweed", new Vector2(PlayerBody.position.x + 5f, -11.54f));
            yield return new WaitForSeconds(1.5f);
            Rigidbody2D top = plant.GetComponentsInChildren<Rigidbody2D>().OrderByDescending(body => body.position.y).First();
            Vector2 calm = top.linearVelocity;
            float stirred = 0f;
            Hold(Key.D, Key.LeftShift);
            for (float end = Time.time + 0.9f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                stirred = Mathf.Max(stirred, Vector2.Distance(calm, top.linearVelocity));
            }
            Assert.Greater(stirred, 0.5f, "the wake should move the seaweed");
        }

        [UnityTest]
        public IEnumerator ArrowKeysAndGamepadMoveTheFish()
        {
            yield return StartGame();
            Hold(Key.LeftArrow);
            yield return new WaitForSeconds(0.8f);
            Assert.Less(PlayerBody.linearVelocity.x, -4f);
            Hold();
            yield return new WaitForSeconds(0.1f);

            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputSystem.QueueStateEvent(gamepad, new GamepadState { leftStick = Vector2.right }.WithButton(GamepadButton.South));
                yield return new WaitForSeconds(0.8f);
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
                var place = new Vector2(Screen.width * 0.2f, Screen.height * 0.35f);
                Vector2 right = place + Vector2.right * (Screen.height * 0.09f);
                Touch(screen, UnityEngine.InputSystem.TouchPhase.Began, place);
                yield return null;
                Touch(screen, UnityEngine.InputSystem.TouchPhase.Moved, right);
                yield return new WaitForSeconds(0.8f);
                Assert.Greater(PlayerBody.linearVelocity.x, 4f, "should swim where the thumb points");

                Touch(screen, UnityEngine.InputSystem.TouchPhase.Ended, right);
                yield return new WaitForSeconds(0.8f);
                Assert.Less(PlayerBody.linearVelocity.magnitude, 0.5f, "should stop when the finger lifts");
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
            }
        }

        static void Touch(Touchscreen screen, UnityEngine.InputSystem.TouchPhase phase, Vector2 position) =>
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = phase, position = position });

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
