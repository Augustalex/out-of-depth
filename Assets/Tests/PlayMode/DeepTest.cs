#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightSnack.Tests
{
    /// <summary>Plays the real game from the first level.</summary>
    public abstract class DeepTest : GameTest
    {
        protected DeepGame Game { get; private set; }

        protected IEnumerator Begin(int level = 0)
        {
            DeepGame.StartAt = level;
            SceneManager.LoadScene("Deep");
            yield return Frames(2);
            Game = DeepGame.Current;
            yield return WaitUntil(() => Game.IsPlaying, 10f, "the level never started");
            FindPlayer();
            Health.Protect(1000f);
        }

        protected static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }
    }
}
#endif
