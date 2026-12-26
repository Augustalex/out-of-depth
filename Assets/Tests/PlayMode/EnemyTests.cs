#if UNITY_EDITOR
using System.Collections;
using LightSnack.Simulation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    public class EnemyTests : GameTest
    {
        [UnityTest]
        public IEnumerator TouchingAnEnemyCostsOneLifeAndKnocksBack([Values("BlowFish", "BadFish")] string enemy)
        {
            yield return StartGame();
            yield return ClearScenery();
            GameObject bulb = Player.transform.Find("BulbContainer").gameObject;
            GameObject fish = Spawn(enemy, PlayerBody.position + Vector2.left * (enemy == "BadFish" ? 8f : 4.5f));

            yield return WaitUntil(() => Health.Lives < 3, 8f, $"{enemy} never reached or hurt the player");
            Assert.AreEqual(2, Health.Lives);
            Assert.IsFalse(bulb.activeSelf, "the light should go out");
            yield return new WaitForFixedUpdate();
            Assert.Greater(PlayerBody.linearVelocity.x, 3f, "should be knocked away and not stop at once");

            yield return new WaitForSeconds(1.2f);
            Assert.AreEqual(2, Health.Lives, "should be invulnerable for a while");
            Assert.IsTrue(bulb.activeSelf, "the light should come back");
            Object.Destroy(fish);
        }

        [UnityTest]
        public IEnumerator LoosePropsDoNotShieldThePlayer([Values("BlowFish", "BadFish")] string enemy)
        {
            yield return StartGame();
            yield return ClearScenery();
            var shoe = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Images/Fx/Shoe.prefab");
            Object.Instantiate(shoe, PlayerBody.position + new Vector2(-2.2f, 0.4f), Quaternion.identity);
            Spawn(enemy, PlayerBody.position + Vector2.left * (enemy == "BadFish" ? 8f : 4.5f));
            yield return WaitUntil(() => Health.Lives < 3, 8f, $"{enemy} got stuck behind a shoe");
        }

        [UnityTest]
        public IEnumerator BadFishWarnsThenLungesHeadFirst()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 30f;
            PlayerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            GameObject fish = Spawn("BadFish", PlayerBody.position + Vector2.left * 15f);
            var agent = fish.GetComponent<FishAgent>();
            var rig = fish.GetComponent<BigFishRig>();
            var fishBody = fish.GetComponent<Rigidbody2D>();
            yield return WaitUntil(() => agent.Phase == HuntPhase.WindUp, 4f, "should wind up first");
            float warnedAt = Time.time;
            Assert.IsTrue(fish.GetComponent<BadFishController>().IsMouthOpen);
            yield return WaitUntil(() => agent.Phase == HuntPhase.Lunge, 2f, "should lunge");
            Assert.Greater(Time.time - warnedAt, 0.5f, "should give the player time to react");
            Assert.Greater(rig.EyeBrightness, 2f, "its eyes should flare up");

            float topSpeed = 0f;
            while (agent.Phase == HuntPhase.Lunge)
            {
                topSpeed = Mathf.Max(topSpeed, fishBody.linearVelocity.x);
                Assert.IsTrue(rig.FacesRight, "should lead with its head");
                yield return null;
            }
            Assert.Greater(topSpeed, 9f);
            Assert.AreEqual(HuntPhase.Recover, agent.Phase, "should rest after a lunge");
        }

        [UnityTest]
        public IEnumerator BadFishTurnsAroundWithoutJumping()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 40f;
            GameObject fish = Spawn("BadFish", PlayerBody.position + Vector2.right * 17f);
            var rig = fish.GetComponent<BigFishRig>();
            yield return new WaitForSeconds(0.1f);
            Assert.IsTrue(rig.FacesRight, "starts facing away");
            Vector3[] previous = null;
            float smallestTurn = 1f;
            for (float end = Time.time + 2.5f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                var joints = new Vector3[rig.Backbone.Joints.Length];
                for (int i = 0; i < joints.Length; i++) joints[i] = rig.Backbone.Joints[i];
                for (int i = 0; previous != null && i < joints.Length; i++)
                    Assert.Less(Vector3.Distance(previous[i], joints[i]), 1f, $"joint {i} should move smoothly");
                previous = joints;
                smallestTurn = Mathf.Min(smallestTurn, Mathf.Abs(rig.HeadForward.x));
            }
            Assert.IsFalse(rig.FacesRight, "should face the player");
            Assert.Less(smallestTurn, 0.3f, "should turn its face past the viewer instead of flipping");
            Assert.Greater(previous[^1].x, previous[0].x + rig.Backbone.Length * 0.6f, "the tail should follow the head around");
        }

        [UnityTest]
        public IEnumerator BadFishBodyBendsAndPushesThePlayer()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 40f;
            Vector2 start = PlayerBody.position;
            // The body lies across the player, but the head is far away.
            Spawn("BadFish", start + new Vector2(15f, -0.6f));
            yield return new WaitForSeconds(0.7f);
            Assert.Greater(Vector2.Distance(start, PlayerBody.position), 0.5f, "should be shoved aside");
            Assert.AreEqual(3, Health.Lives, "only the head should hurt");
        }

        [UnityTest]
        public IEnumerator MovingBadFishElsewhereDoesNotBatThePlayerAway()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 40f;
            Vector2 start = PlayerBody.position;
            GameObject fish = Spawn("BadFish", start + Vector2.left * 30f);
            yield return new WaitForSeconds(0.2f);
            // The body passes right over the player on the way.
            fish.GetComponent<Rigidbody2D>().position = start + Vector2.right * 60f;
            for (float end = Time.time + 0.5f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                Assert.Less(PlayerBody.linearVelocity.magnitude, 3f);
            }
        }

        [UnityTest]
        public IEnumerator BlowFishPuffsUpNearThePlayerAndCalmsDown()
        {
            yield return StartGame();
            yield return ClearScenery();
            GameObject fish = Spawn("BlowFish", PlayerBody.position + Vector2.right * 8f);
            var controller = fish.GetComponent<BlowFishController>();
            Assert.IsFalse(controller.IsPuffed);
            yield return WaitUntil(() => controller.IsPuffed, 1f, "should puff up");

            fish.GetComponent<Rigidbody2D>().position = PlayerBody.position + Vector2.right * 25f;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(controller.IsPuffed, "should stay puffed for a while");
            yield return WaitUntil(() => !controller.IsPuffed, 4f, "should calm down");
        }

        [UnityTest]
        public IEnumerator FishFleeFromEnemiesAndFollowAnOpenMouth()
        {
            yield return StartGame();
            yield return ClearScenery();
            Vector2 far = PlayerBody.position + new Vector2(0f, 60f);
            GameObject scared = Spawn("Fish", far);
            Spawn("BlowFish", far + Vector2.right * 5f);
            GameObject curious = Spawn("TinyFish", PlayerBody.position + Vector2.right * 8f);
            Hold(Key.Space);
            yield return new WaitForSeconds(1.5f);
            Assert.Less(scared.transform.position.x, far.x - 1.5f, "should flee");
            Assert.Less(curious.transform.position.x, PlayerBody.position.x + 6.5f, "should swim towards the mouth");
        }

        [UnityTest]
        public IEnumerator TiltedFishTurnUpright()
        {
            yield return StartGame();
            yield return ClearScenery();
            GameObject fish = Spawn("Fish", PlayerBody.position + new Vector2(0f, 40f));
            fish.GetComponent<Rigidbody2D>().rotation = 70f;
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, fish.GetComponent<Rigidbody2D>().rotation), 5f);
        }

        [UnityTest]
        public IEnumerator FinsMoveWhileSwimming()
        {
            yield return StartGame();
            yield return ClearScenery();
            GameObject fish = Spawn("Fish", PlayerBody.position + new Vector2(0f, 6f));
            Transform fin = null;
            foreach (FlutterDriver driver in fish.GetComponentsInChildren<FlutterDriver>())
                if (driver.name == "Back") fin = driver.transform;
            Quaternion rest = fin.localRotation;
            float swing = 0f;
            for (float end = Time.time + 1.5f; Time.time < end;)
            {
                swing = Mathf.Max(swing, Quaternion.Angle(rest, fin.localRotation));
                yield return null;
            }
            Assert.Greater(swing, 0.3f);
        }
    }
}
#endif
