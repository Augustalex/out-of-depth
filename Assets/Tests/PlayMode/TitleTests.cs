#if UNITY_EDITOR
using System.Collections;
using LightSnack.Colonies;
using LightSnack.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    /// <summary>The title in the sky, and the way down from it into the game.</summary>
    public sealed class TitleTests : GameTest
    {
        const string SavedLevel = "deep.level";
        /// <summary>Faster than the camera ever falls (units per second).</summary>
        const float TopSpeed = 48f;

        int savedLevel, savedFamily;
        DeepGame game;

        // The game saves how far the player has come, and that must survive the tests.
        [SetUp]
        public void KeepProgress()
        {
            savedLevel = PlayerPrefs.GetInt(SavedLevel, -1);
            savedFamily = PlayerPrefs.GetInt(Family.SavedAs, -1);
            PlayerPrefs.DeleteKey(Family.SavedAs);
        }

        [TearDown]
        public void RestoreProgress()
        {
            Restore(SavedLevel, savedLevel);
            Restore(Family.SavedAs, savedFamily);

            static void Restore(string name, int value)
            {
                if (value < 0) PlayerPrefs.DeleteKey(name);
                else PlayerPrefs.SetInt(name, value);
            }
        }

        static float SkySurface => Shader.GetGlobalVector("_Sky").x;
        static bool HasShaft => Shader.GetGlobalVector("_Shaft").w > 0f;

        IEnumerator BeginTitle(int level, bool waitsForPrompt = true)
        {
            PlayerPrefs.SetInt(SavedLevel, level);
            DeepGame.StartAt = null;
            SceneManager.LoadScene("Deep");
            yield return null;
            yield return null;
            game = DeepGame.Current;
            Transform prompt = GameObject.Find("Canvas").transform.Find("Intro/Prompt");
            yield return WaitUntil(() => !waitsForPrompt || prompt.gameObject.activeInHierarchy, 10f, "the title never asked for a key");
            FindPlayer();
        }

        WaterLamp Lamp => Player.GetComponent<LeaderLight>().Lamp;

        [UnityTest]
        public IEnumerator TheCameraGoesFromTheTitleToTheFishWithoutACut([Values(0, 1, 2)] int level)
        {
            yield return BeginTitle(level);
            Camera view = Camera.main;
            Assert.Greater(view.transform.position.y, SkySurface, "the title should be above the water");
            Assert.Greater(SkySurface, Player.transform.position.y, "the fish should be below the surface");
            Assert.AreEqual(level > 0, HasShaft, "only a level without a sky needs a shaft");
            Assert.IsFalse(Lamp.isActiveAndEnabled, "the bulb is still in the title");

            yield return Tap(Key.Space);
            Vector2 place = view.transform.position;
            float size = view.orthographicSize, lastTime = Time.deltaTime, after = 0f;
            for (float waited = 0f; after < 1.5f; waited += Time.deltaTime)
            {
                Assert.Less(waited, 15f, "the game never began");
                yield return null;
                Vector2 next = view.transform.position;
                float time = Mathf.Max(Time.deltaTime, lastTime);
                Assert.Less(Vector2.Distance(place, next), TopSpeed * time + 0.05f, $"the camera jumped after {waited} s");
                Assert.Less(Mathf.Abs(size - view.orthographicSize), 6f * time + 0.02f, $"the zoom jumped after {waited} s");
                place = next;
                size = view.orthographicSize;
                lastTime = Time.deltaTime;
                if (game.IsPlaying) after += Time.deltaTime;
            }

            Assert.Less(Vector2.Distance(place, game.CameraHome), 1f, "the camera should be with the fish");
            Assert.IsTrue(Lamp.isActiveAndEnabled, "the fish should have its bulb");
            Assert.IsFalse(HasShaft, "the shaft should be gone");
            Assert.AreEqual(Stage.Current.Plan.Surface, WaterLightFeature.Surroundings.SurfaceHeight, 0.01f);
            Assert.AreEqual(Stage.Current.Plan.SunBrightness, WaterLightFeature.Surroundings.SunBrightness, 0.001f);
        }

        [UnityTest]
        public IEnumerator AnotherKeyMakesTheWayDownFaster()
        {
            yield return BeginTitle(0);
            yield return Tap(Key.Space);
            float start = Time.time;
            yield return new WaitForSeconds(1f);
            yield return Tap(Key.Space);
            yield return WaitUntil(() => game.IsPlaying, 10f, "the game never began");
            Assert.Less(Time.time - start, 4.2f);
        }

        [UnityTest]
        public IEnumerator AKeyCountsBeforeTheTitleHasFadedIn()
        {
            yield return BeginTitle(0, waitsForPrompt: false);
            yield return WaitUntil(() => Object.FindAnyObjectByType<TitleScene>() != null, 10f, "there was no title");
            yield return Tap(Key.Space);
            yield return WaitUntil(() => game.IsPlaying, 10f, "the game never began");
        }

        [UnityTest]
        public IEnumerator StartingOverGoesDownIntoTheFirstLevel()
        {
            yield return BeginTitle(1);
            yield return Tap(Key.N);
            yield return WaitUntil(() => game.IsPlaying, 15f, "the game never began");
            yield return null;
            Assert.AreEqual(0, game.Level);
            Assert.AreEqual(Stage.Current.Plan.Surface, SkySurface, "the first level has a sky of its own");
            Assert.IsFalse(HasShaft);
            Assert.IsTrue(Lamp.isActiveAndEnabled);
            Assert.IsTrue(Player.GetComponent<PlayerHunger>().enabled);
        }
    }
}
#endif
