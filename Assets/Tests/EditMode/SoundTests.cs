using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LightSnack.Tests
{
    public sealed class SoundTests
    {
        [Test]
        public void EveryEffectIsAvailableByName()
        {
            string[] effects = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Sound/Effects" });
            Assert.IsNotEmpty(effects);
            foreach (string guid in effects)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.IsNotNull(clip, path);
                Assert.Greater(clip.samples, 0, path);
                Assert.AreEqual(clip, GameContent.Get<AudioClip>(clip.name), path);
            }
        }
    }
}
