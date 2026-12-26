using LightSnack.Colonies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LightSnack.Tests
{
    public sealed class SoundTests
    {
        [TestCase("Assets/Sound/Effects")]
        [TestCase("Assets/Sound/Eating")]
        public void EveryEffectIsAvailableByName(string folder)
        {
            string[] effects = AssetDatabase.FindAssets("t:AudioClip", new[] { folder });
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

        [TestCase("bait", "Small")]
        [TestCase("worker", "Medium")]
        [TestCase("striker", "Large")]
        [TestCase("brute", "Large")]
        public void EachFishSizeHasAFullMealAndThreeChews(string species, string size)
        {
            var sounds = EatingSounds.ForLength(Species.Get(species).Length);
            string[] names = { sounds.Gulp, sounds.Chew(0), sounds.Chew(1), sounds.Chew(2), sounds.Swallow, sounds.Spit };
            string[] actions = { "Gulp", "Chew_A", "Chew_B", "Chew_C", "Swallow", "Spit" };
            for (int i = 0; i < names.Length; i++)
                Assert.AreEqual(size + "_" + actions[i], GameContent.Get<AudioClip>(names[i]).name);
            Assert.AreEqual(sounds.Chew(0), sounds.Chew(3));
        }
    }
}
