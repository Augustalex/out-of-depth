#if UNITY_EDITOR
using System.Collections;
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
            GameObject fish = Spawn(enemy, PlayerBody.position + Vector2.left * 4.5f);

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
            Spawn(enemy, PlayerBody.position + Vector2.left * 4.5f);
            yield return WaitUntil(() => Health.Lives < 3, 8f, $"{enemy} got stuck behind a shoe");
        }

        [UnityTest]
        public IEnumerator BadFishChasesSmoothlyWithItsMouthOpen()
        {
            yield return StartGame();
            yield return ClearScenery();
            GameObject fish = Spawn("BadFish", PlayerBody.position + Vector2.left * 9.5f);
            var body = fish.GetComponentInChildren<BodyController>();
            float startDistance = Vector2.Distance(fish.transform.position, PlayerBody.position);
            Vector2 previous = fish.transform.position;
            float longestStep = 0f;
            bool openedMouth = false;
            for (float end = Time.time + 1f; Time.time < end;)
            {
                yield return new WaitForFixedUpdate();
                longestStep = Mathf.Max(longestStep, Vector2.Distance(previous, fish.transform.position));
                previous = fish.transform.position;
                openedMouth |= body.IsMouthOpen;
            }
            Assert.Less(Vector2.Distance(fish.transform.position, PlayerBody.position), startDistance - 0.5f, "should approach");
            Assert.Less(longestStep, 0.5f, "should not jump when it turns");
            Assert.IsTrue(openedMouth);
            Assert.Greater(fish.GetComponentInChildren<FishVisualController>().transform.localScale.x, 0f, "should lead with its head");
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
