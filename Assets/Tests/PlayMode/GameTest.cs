#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace LightSnack.Tests
{
    /// <summary>Plays the real scene with a fake keyboard, in water emptied of other creatures.</summary>
    public abstract class GameTest
    {
        protected Keyboard Keyboard { get; private set; }
        protected PlayerController Player { get; private set; }
        protected Rigidbody2D PlayerBody { get; private set; }
        protected PlayerHealth Health { get; private set; }
        protected PlayerHunger Hunger { get; private set; }

        /// <summary>Hunger alone takes far longer than a test to make it look like a wound.</summary>
        protected bool IsUnhurt => Hunger.Hunger > 0.7f;
        protected bool IsHurtOnce => Hunger.Hunger is < 0.6f and > 0.35f;

        [SetUp]
        public void AddKeyboard()
        {
            Application.runInBackground = true;
            AudioListener.volume = 0f;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Keyboard = InputSystem.AddDevice<Keyboard>();
            Keyboard.MakeCurrent();
        }

        [TearDown]
        public void RemoveKeyboard() => InputSystem.RemoveDevice(Keyboard);

        protected static IEnumerator LoadGame()
        {
            SceneManager.LoadScene("SampleScene");
            yield return null;
            yield return null;
        }

        protected IEnumerator StartGame()
        {
            yield return LoadGame();
            yield return Tap(Key.Enter);
            yield return WaitUntil(() => FindPlayer(), 5f, "the game never started");
            foreach (PrefabSpawner spawner in All<PrefabSpawner>()) spawner.enabled = false;
            foreach (FishAgent fish in FishAgent.Active.ToArray()) Object.Destroy(fish.gameObject);
            yield return new WaitForFixedUpdate();
        }

        /// <summary>Removes seaweed, rocks and loose props, which fish can get caught on.</summary>
        protected static IEnumerator ClearScenery()
        {
            foreach (RockSpawner spawner in All<RockSpawner>()) spawner.enabled = false;
            foreach (ClusteredObjectSpawner spawner in All<ClusteredObjectSpawner>()) spawner.enabled = false;
            foreach (string parent in new[] { "World/Seaweeds", "World/Rocks" })
                foreach (Transform child in GameObject.Find(parent).transform) Object.Destroy(child.gameObject);
            foreach (Rigidbody2D body in All<Rigidbody2D>())
                if (body.gameObject.layer == LayerMask.NameToLayer("Props")) Object.Destroy(body.gameObject);
            yield return new WaitForFixedUpdate();
        }

        protected bool FindPlayer()
        {
            Player = Object.FindAnyObjectByType<PlayerController>();
            if (Player == null) return false;
            PlayerBody = Player.GetComponent<Rigidbody2D>();
            Health = Player.GetComponent<PlayerHealth>();
            Hunger = Player.GetComponent<PlayerHunger>();
            return true;
        }

        protected void Hold(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard, new KeyboardState(keys));

        protected IEnumerator Tap(Key key, params Key[] held)
        {
            Hold(held.Append(key).ToArray());
            yield return null;
            yield return null;
            Hold(held);
            yield return null;
            yield return null;
        }

        protected static GameObject Spawn(string prefab, Vector2 position) => Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{prefab}.prefab"), position, Quaternion.identity);

        protected static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude);

        protected static IEnumerator WaitUntil(Func<bool> condition, float timeout, string failure)
        {
            float end = Time.time + timeout;
            while (!condition())
            {
                if (Time.time > end) Assert.Fail(failure);
                yield return null;
            }
        }
    }
}
#endif
