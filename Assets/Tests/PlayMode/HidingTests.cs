#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    public class HidingTests : GameTest
    {
        const float FloorY = -11.54f;

        PlayerHiding hiding;
        Vector2 den;

        IEnumerator StartAboveTheFloor()
        {
            yield return StartGame();
            yield return ClearScenery();
            hiding = Player.GetComponent<PlayerHiding>();
            den = new Vector2(PlayerBody.position.x, -5f);
            PlayerBody.position = den;
            yield return new WaitForFixedUpdate();
        }

        static GameObject Plant(float x) => Spawn("Seaweed", new Vector2(x, FloorY));

        GameObject[] Clump() => new[] { Plant(den.x - 2.3f), Plant(den.x + 2.3f) };

        [UnityTest]
        public IEnumerator HidesBetweenPlantsAndDimsTheLight()
        {
            yield return StartAboveTheFloor();
            WaterLamp lamp = Player.transform.Find("BulbContainer").GetComponentInChildren<WaterLamp>();
            Clump();
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(hiding.IsHidden);
            Assert.Less(lamp.Brightness, 0.5f);

            PlayerBody.position = den + Vector2.up * 15f;
            yield return new WaitForSeconds(1f);
            Assert.IsFalse(hiding.IsHidden);
            Assert.AreEqual(1f, lamp.Brightness, 0.001f);
        }

        [UnityTest]
        public IEnumerator SwimmingIntoOnePlantAndRestingThereKeepsThePlayerHidden()
        {
            yield return StartAboveTheFloor();
            Plant(den.x + 5f);
            Hold(Key.D);
            yield return WaitUntil(() => hiding.IsHidden, 3f, "should hide when swimming into seaweed");
            Hold();
            for (float end = Time.time + 3f; Time.time < end;)
            {
                Assert.IsTrue(hiding.IsHidden, "springy seaweed should not push the player out of hiding");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SeaweedNearbyIsNotEnoughToHide()
        {
            yield return StartAboveTheFloor();
            Plant(den.x + 5.2f);
            for (float end = Time.time + 1f; Time.time < end;)
            {
                Assert.IsFalse(hiding.IsHidden);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BadFishLosesTrackUntilTheCoverIsGone()
        {
            yield return StartAboveTheFloor();
            GameObject fish = Spawn("BadFish", den + Vector2.left * 14f);
            var mouth = fish.GetComponent<BadFishController>();
            yield return WaitUntil(() => mouth.IsMouthOpen, 1f, "should notice the player in open water");

            fish.GetComponent<Rigidbody2D>().position = den + Vector2.left * 14f;
            GameObject[] clump = Clump();
            yield return WaitUntil(() => !mouth.IsMouthOpen, 1.5f, "should lose track of a hidden player");
            Vector2 lostAt = fish.transform.position;
            for (float end = Time.time + 2f; Time.time < end;)
            {
                Assert.IsFalse(mouth.IsMouthOpen, "should not notice a hidden player again");
                yield return null;
            }
            Assert.Less(Vector2.Distance(lostAt, fish.transform.position), 5f, "should drift, not chase");
            Assert.AreEqual(3, Health.Lives);

            // It may have wandered either way. This is about its sight, so it starts out facing the player.
            fish.GetComponent<Rigidbody2D>().position = den + (fish.GetComponentInChildren<BigFishRig>().FacesRight ? Vector2.left : Vector2.right) * 14f;
            foreach (GameObject plant in clump) Object.Destroy(plant);
            yield return WaitUntil(() => mouth.IsMouthOpen, 1.5f, "should notice the player once the seaweed is gone");
        }

        [UnityTest]
        public IEnumerator BadFishTailIsHarmlessAndDoesNotRevealThePlayer()
        {
            yield return StartAboveTheFloor();
            Clump();
            yield return WaitUntil(() => hiding.IsHidden, 1f, "should hide");
            // It faces right, so its long tail lies across the player, as it does when it turns around.
            Spawn("BadFish", den + Vector2.right * 14f);
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                Assert.AreEqual(3, Health.Lives, "only the head should hurt");
                Assert.IsTrue(hiding.IsHidden, "the tail should not push the player out of hiding");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator BadFishDoesNotBiteAHiddenPlayerItBumpsInto()
        {
            yield return StartAboveTheFloor();
            Clump();
            yield return WaitUntil(() => hiding.IsHidden, 1f, "should hide");
            var fish = Spawn("BadFish", den + Vector2.left * 7f).GetComponent<Rigidbody2D>();
            for (float end = Time.time + 2f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                if (hiding.IsHidden) fish.linearVelocity = Vector2.right * 2f;
                Assert.IsTrue(!hiding.IsHidden || Health.Lives == 3, "should not bite what it can't see");
            }
        }

        [UnityTest]
        public IEnumerator BlowFishDoesNotPuffUpAtAHiddenPlayer()
        {
            yield return StartAboveTheFloor();
            Clump();
            yield return WaitUntil(() => hiding.IsHidden, 1f, "should hide");
            var blowFish = Spawn("BlowFish", den + Vector2.left * 7f).GetComponent<BlowFishController>();
            for (float end = Time.time + 2f; Time.time < end;)
            {
                Assert.IsFalse(blowFish.IsPuffed);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator SmallFishStillFollowTheOpenMouthOfAHiddenPlayer()
        {
            yield return StartAboveTheFloor();
            Clump();
            yield return WaitUntil(() => hiding.IsHidden, 1f, "should hide");
            Hold(Key.Space);
            GameObject fish = Spawn("TinyFish", den + Vector2.up * 9f);
            yield return new WaitForSeconds(1.5f);
            Assert.IsTrue(hiding.IsHidden, "opening the mouth should not reveal the player");
            Assert.Less(fish.transform.position.y, den.y + 7.5f, "should swim towards the mouth");
        }
    }
}
#endif
