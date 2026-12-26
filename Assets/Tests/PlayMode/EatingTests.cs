#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    public class EatingTests : GameTest
    {
        PlayerMouth mouth;

        [UnityTest]
        public IEnumerator MealKeepsItsSizeThroughTheBoneSpit([Values("TinyFish", "Fish", "Brute")] string prefab)
        {
            yield return StartInOpenWater();
            string size = prefab == "TinyFish" ? "Small" : prefab == "Fish" ? "Medium" : "Large";
            Spawn(prefab, mouth.MouthPosition);
            yield return null;
            yield return Bite();
            AssertSound(size + "_Gulp");
            yield return WaitUntil(() => mouth.State == MouthState.Chewing, 1f, "should chew");
            AssertSound(size + "_Chew_A");
            yield return WaitUntil(() => mouth.HoldsBones, 4f, "should swallow");
            AssertSound(size + "_Swallow");
            mouth.SpitBones();
            AssertSound(size + "_Spit");
        }

        [UnityTest]
        public IEnumerator FishIsSuckedInChewedAndSwallowed()
        {
            yield return StartInOpenWater();
            float hunger = Hunger.Hunger;
            GameObject fish = Spawn("MediumFish", mouth.MouthPosition + Vector2.right * 1.2f);
            yield return null;
            yield return Bite();

            Assert.AreEqual(MouthState.Gulping, mouth.State);
            Assert.IsTrue(fish != null, "should be sucked in and not vanish");
            Assert.AreEqual(hunger, Hunger.Hunger, 0.01f, "should not be fed before it has swallowed");
            Vector3 previous = fish.transform.position;
            while (mouth.State is MouthState.Gulping or MouthState.Chewing)
            {
                yield return null;
                Assert.Less(Vector3.Distance(previous, fish.transform.position), 0.8f, "should slide in and not jump");
                previous = fish.transform.position;
                Assert.IsFalse(Player.IsMouthOpen);
            }
            Assert.Less(Vector2.Distance(fish.transform.position, PlayerBody.position), 1.5f, "should end up inside the mouth");
            Assert.Greater(All<FadeOutOverTime>().Length, 2, "there should be blood");
            Assert.AreEqual(MouthState.Swallowing, mouth.State);
            yield return WaitUntil(() => fish == null, 1f, "should be swallowed");
            Assert.AreEqual(hunger + 0.1f, Hunger.Hunger, 0.03f, "one fish should count once");
        }

        [UnityTest]
        public IEnumerator MouthStaysShutUntilTheBonesAreSpatOut()
        {
            yield return StartInOpenWater();
            Spawn("Fish", mouth.MouthPosition);
            yield return null;
            yield return Bite();
            yield return Tap(Key.Space);
            Assert.IsFalse(Player.IsMouthOpen, "should not open while chewing");
            yield return WaitUntil(() => mouth.State == MouthState.FullOfBones, 4f, "should be left with bones");
            Assert.AreEqual(0, LooseBones().Length, "the bones should still be in the mouth");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MouthState.FullOfBones, mouth.State, "should wait for the player to spit");

            Hold(Key.Space);
            yield return null;
            yield return null;
            Assert.AreEqual(MouthState.Spitting, mouth.State);
            Rigidbody2D[] bones = LooseBones();
            Assert.Greater(bones.Length, 3);
            Assert.Greater(bones.Average(bone => bone.linearVelocity.x), 6f, "should fly out forwards");
            Hold();
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(MouthState.Closed, mouth.State);
            Assert.Greater(bones.Average(bone => bone.position.x), PlayerBody.position.x + 3.5f);

            Hold(Key.Space);
            yield return null;
            yield return null;
            Assert.IsTrue(Player.IsMouthOpen, "should open again without the bones");
        }

        [UnityTest]
        public IEnumerator HoldingOnAfterSpittingOpensTheMouth()
        {
            yield return StartInOpenWater();
            Spawn("TinyFish", mouth.MouthPosition);
            Spawn("Fish", mouth.MouthPosition);
            yield return null;
            yield return Bite();
            Hold(Key.Space);
            yield return WaitUntil(() => Player.IsMouthOpen, 4f, "should spit and then open");
            Assert.AreEqual(14, LooseBones().Length, "should spit out both skeletons");
            AssertSound("Medium_Gulp");
            AssertSound("Medium_Spit");
        }

        [UnityTest]
        public IEnumerator SnusIsSwallowedWithoutBonesAndGivesABoost()
        {
            yield return StartInOpenWater();
            Object.Instantiate(Load("SnusPrilla"), mouth.MouthPosition, Quaternion.identity);
            yield return Bite();
            yield return WaitUntil(() => Player.IsBoosted, 2f, "should give a boost");
            yield return null;
            Assert.AreEqual(MouthState.Closed, mouth.State, "there is nothing to spit out");
            Hold(Key.D);
            yield return new WaitForSeconds(0.8f);
            Assert.AreEqual(7.5f, PlayerBody.linearVelocity.x, 0.7f);
        }

        [UnityTest]
        public IEnumerator CanBreaksBetweenTheTeeth()
        {
            yield return StartInOpenWater();
            GameObject can = Object.Instantiate(Load("Snus"), mouth.MouthPosition, Quaternion.identity);
            yield return Bite();
            yield return null;
            Assert.IsTrue(can == null, "should break at once");
            Assert.AreEqual(MouthState.Closed, mouth.State);
            Assert.Greater(All<Edible>().Length, 0, "should spill what is in it");
        }

        [UnityTest]
        public IEnumerator BigFishSwallowsThePlayerAndSpitsItOut()
        {
            yield return StartInOpenWater();
            GameObject bulb = Player.transform.Find("BulbContainer").gameObject;
            GameObject fish = Spawn("BadFish", PlayerBody.position + Vector2.left * 12f);
            var rig = fish.GetComponent<BigFishRig>();
            yield return WaitUntil(() => Player.IsCaught, 8f, "should catch the player");
            Assert.IsTrue(IsUnhurt, "should be swallowed before it hurts");

            float deepest = 0f;
            Vector3 previous = Player.transform.position;
            while (Player.IsCaught)
            {
                yield return null;
                deepest = Mathf.Max(deepest, rig.Lump.Depth);
                Assert.Less(Vector3.Distance(previous, Player.transform.position), 2.5f, "should not jump around");
                previous = Player.transform.position;
            }
            Assert.Greater(deepest, 0.2f, "a lump should go down its throat");
            foreach (string action in new[] { "Gulp", "Chew_A", "Chew_B", "Chew_C", "Swallow", "Spit" })
                AssertSound("Large_" + action);
            Assert.IsTrue(IsHurtOnce);
            Assert.IsFalse(bulb.activeSelf, "the light should go out");
            Assert.AreEqual(Vector3.one, Player.transform.localScale);
            yield return new WaitForFixedUpdate();
            float forwards = rig.FacesRight ? 1f : -1f; // It may have caught the player on its way back.
            Assert.Greater(PlayerBody.linearVelocity.x * forwards, 8f, "should be spat out forwards");

            yield return new WaitForSeconds(1.2f);
            Assert.IsTrue(IsHurtOnce, "should be invulnerable for a while");
            Assert.IsTrue(bulb.activeSelf, "the light should come back");
            Assert.IsTrue(PlayerBody.simulated);
            Hold(Key.D);
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(PlayerBody.linearVelocity.x, 4f, "should swim again");
        }

        [UnityTest]
        public IEnumerator BigFishKeepsThePlayerDownWhenItIsWeak()
        {
            yield return StartInOpenWater();
            Hunger.Hunger = 0.3f;
            GameObject fish = Spawn("BadFish", PlayerBody.position + Vector2.left * 12f);
            yield return WaitUntil(() => Player.IsCaught, 8f, "should catch the player");
            Assert.IsNull(GameObject.Find("Canvas/EndScreen"), "should not end before it is swallowed");
            yield return WaitUntil(() => Health.IsDead, 6f, "should be the end");
            Assert.IsNotNull(GameObject.Find("Canvas/EndScreen"));
            Assert.IsTrue(Player.IsCaught, "should never come out");
            Object.Destroy(fish);
            yield return null;
            yield return null;
        }

        IEnumerator StartInOpenWater()
        {
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 40f;
            yield return new WaitForSeconds(0.1f);
            mouth = Player.GetComponent<PlayerMouth>();
            // Pooled voices survive scene changes. Discard clips left by earlier tests.
            foreach (AudioSource voice in Voices())
            {
                voice.Stop();
                voice.clip = null;
            }
        }

        static AudioSource[] Voices() => All<Sounds>().SelectMany(pool => pool.GetComponents<AudioSource>()).ToArray();

        static void AssertSound(string name)
        {
            AudioSource voice = Voices().FirstOrDefault(v => v.clip != null && v.clip.name == name);
            Assert.IsNotNull(voice, name);
            Assert.AreEqual(1f, voice.pitch, name);
        }

        /// <summary>Opens the mouth and shuts it again.</summary>
        IEnumerator Bite()
        {
            Hold(Key.Space);
            yield return null;
            yield return null;
            Assert.IsTrue(Player.IsMouthOpen, "space should open the mouth");
            Hold();
            yield return null;
            yield return null;
        }

        static Rigidbody2D[] LooseBones() => All<Rigidbody2D>().Where(body => body.name.StartsWith("FishBone")).ToArray();

        static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Images/Fx/{name}.prefab");
    }
}
#endif
