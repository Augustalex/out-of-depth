#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    public class GameFlowTests : GameTest
    {
        [UnityTest]
        public IEnumerator TitleWaitsAndThenAnyKeyStartsTheGame()
        {
            yield return LoadGame();
            Assert.IsNotNull(GameObject.Find("Canvas/Intro/Prompt"), "should show 'press any key'");
            yield return new WaitForSeconds(0.5f);
            Assert.IsFalse(FindPlayer(), "should not start by itself yet");

            yield return Tap(Key.Space);
            Assert.IsNull(GameObject.Find("Canvas/Intro"), "the title should be gone");
            AudioSource startSound = Object.FindAnyObjectByType<MusicController>().GetComponents<AudioSource>()
                .Single(source => source.isPlaying && source.clip == null);
            Assert.Greater(startSound.volume, 0.5f, "the start sound should be audible");
            yield return WaitUntil(FindPlayer, 3f, "the player never appeared");
            Assert.AreEqual(3, Health.Lives);
        }

        [UnityTest]
        public IEnumerator StarvingToDeathEndsTheGameAndAnyKeyRestarts()
        {
            yield return StartGame();
            GameObject bulb = Player.transform.Find("BulbContainer").gameObject;
            for (int lives = 2; lives >= 0; lives--)
            {
                Hunger.Hunger = 0f;
                int expected = lives;
                yield return WaitUntil(() => Health.Lives == expected, 4f, $"should go down to {lives} lives");
            }
            Assert.IsNotNull(GameObject.Find("Canvas/EndScreen"));
            Hunger.Hunger = 0f;
            Hold(Key.D);
            yield return new WaitForSeconds(1.3f);
            Assert.AreEqual(0, Health.Lives, "should not lose more lives after death");
            Assert.IsFalse(bulb.activeSelf, "the light should stay out");
            Assert.Less(PlayerBody.linearVelocity.magnitude, 0.5f, "should not swim after death");
            Assert.IsNotNull(GameObject.Find("Canvas/Prompt"), "should show 'press any key'");

            Hold();
            yield return null;
            yield return null;
            yield return Tap(Key.Space);
            yield return null;
            yield return WaitUntil(() => FindPlayer() && Health.Lives == 3, 4f, "the game should restart");
            Assert.IsNull(GameObject.Find("Canvas/Intro"), "should skip the title");
        }

        [UnityTest]
        public IEnumerator DangerMusicFollowsTheBadFishAndNeverCuts()
        {
            yield return LoadGame();
            var music = Object.FindAnyObjectByType<MusicController>();
            var badFish = Object.FindAnyObjectByType<BadFishAgent>().GetComponent<Rigidbody2D>();
            yield return Tap(Key.Enter);
            yield return WaitUntil(FindPlayer, 5f, "the game never started");
            Assert.AreEqual(MusicController.GameMode.Normal, music.Mode);

            badFish.position = PlayerBody.position + Vector2.up * 14f;
            yield return WaitUntil(() => music.Mode == MusicController.GameMode.Danger, 1f, "should play danger music");
            AudioSource[] sources = music.GetComponents<AudioSource>();
            float[] before = sources.Select(source => source.volume).ToArray();
            badFish.position = PlayerBody.position + Vector2.up * 60f;
            for (int frame = 0; frame < 60; frame++)
            {
                yield return null;
                for (int i = 0; i < sources.Length; i++)
                {
                    Assert.Less(Mathf.Abs(sources[i].volume - before[i]), 0.15f, "volume should never jump");
                    before[i] = sources[i].volume;
                }
            }
            Assert.AreEqual(MusicController.GameMode.Normal, music.Mode);
        }

        [UnityTest]
        public IEnumerator SeaFloorFollowsTheCamera()
        {
            yield return StartGame();
            Transform seaweeds = GameObject.Find("World/Seaweeds").transform;
            Assert.Less(seaweeds.childCount, 40, "should not fill the whole world");
            Assert.Greater(seaweeds.childCount + GameObject.Find("World/Rocks").transform.childCount, 1);

            for (int step = 0; step < 12; step++)
            {
                PlayerBody.position += Vector2.right * 40f;
                yield return new WaitForSeconds(0.15f);
            }
            float left = CameraView.Area.xMin - 95f;
            float right = CameraView.Area.xMax + 65f;
            Assert.Greater(CameraView.Area.center.x, 200f, "the camera should follow");
            Assert.Greater(seaweeds.childCount, 0);
            foreach (Transform seaweed in seaweeds)
                Assert.That(seaweed.position.x, Is.InRange(left, right), "old scenery should be gone");
        }
    }
}
#endif
