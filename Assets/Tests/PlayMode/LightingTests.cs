#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace LightSnack.Tests
{
    /// <summary>Looks at the picture the game draws. Compares pairs drawn at the same moment, so the sun beams match.</summary>
    public class LightingTests : GameTest
    {
        const int Width = 480, Height = 270;

        /// <summary>Average colour of a small square around a place in the world.</summary>
        static Color Look(Vector2 place)
        {
            Camera camera = Camera.main;
            var target = new RenderTexture(Width, Height, 24);
            camera.targetTexture = target;
            // The light settles over several frames.
            for (int i = 0; i < 40; i++) camera.Render();
            Vector3 pixel = camera.WorldToScreenPoint(place);
            RenderTexture.active = target;
            var picture = new Texture2D(8, 8, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(pixel.x - 4f, pixel.y - 4f, 8f, 8f), 0, 0);
            Color sum = Color.clear;
            foreach (Color colour in picture.GetPixels()) sum += colour.linear;
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.Destroy(picture);
            target.Release();
            return sum / 64f;
        }

        IEnumerator StartInOpenWater()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("needs a graphics card");
            yield return StartGame();
            yield return ClearScenery();
            PlayerBody.position += Vector2.up * 10f;
            PlayerBody.constraints = RigidbodyConstraints2D.FreezeAll;
            yield return new WaitForSeconds(1.5f);
        }

        [UnityTest]
        public IEnumerator ThingsInTheWayCastShadows()
        {
            yield return StartInOpenWater();
            Vector2 lamp = Player.GetComponentInChildren<WaterLamp>().Position;
            Vector2 behind = lamp + new Vector2(7f, 0f);
            GameObject fish = Spawn("MediumFish", lamp + new Vector2(3f, 0f));
            yield return null;
            Color shadow = Look(behind);
            fish.SetActive(false);
            Color lit = Look(behind);
            Assert.Less(shadow.g, lit.g * 0.85f, "the fish should block the lamp");
        }

        [UnityTest]
        public IEnumerator LampLightsTheWaterAndFadesWithDistance()
        {
            yield return StartInOpenWater();
            WaterLamp lamp = Player.GetComponentInChildren<WaterLamp>();
            Color near = Look(lamp.Position + new Vector2(2f, 1f));
            Color far = Look(lamp.Position + new Vector2(10f, 1f));
            lamp.Brightness = 0f;
            Color off = Look(lamp.Position + new Vector2(2f, 1f));
            Assert.Greater(near.g, off.g * 1.5f);
            Assert.Greater(near.g, far.g);
        }

        [UnityTest]
        public IEnumerator BigFishEyesGlowRedInTheDark()
        {
            yield return StartInOpenWater();
            Vector2 place = PlayerBody.position + new Vector2(-10f, 2f);
            GameObject fish = Spawn("BadFish", place);
            yield return new WaitForSeconds(0.2f);
            Vector2 beside = (Vector2)fish.GetComponentInChildren<BigFishRig>().Head.position + new Vector2(3f, 3f);
            Color withFish = Look(beside);
            fish.SetActive(false);
            Color without = Look(beside);
            Assert.Greater(withFish.r, without.r * 2f, "its eyes should light the water around its head");
        }
    }
}
#endif
