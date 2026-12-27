using System.Collections;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Closes the tunnel out of a level. It hangs from the same chain as the cage, and goes up when that falls.</summary>
    public sealed class Grate : MonoBehaviour
    {
        const float PictureLength = 15f, PictureWidth = 2.6f;
        const float RiseTime = 1.8f;

        PathFinder.Block block;
        float length;

        /// <param name="angle">Which way the tunnel runs (degrees).</param>
        /// <param name="width">Of the tunnel.</param>
        public static void Create(Transform parent, Vector2 place, float angle, float width)
        {
            var grate = new GameObject("Grate").AddComponent<Grate>();
            grate.transform.SetParent(parent, false);
            grate.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, 0f, angle));
            // It has to reach into the rock on both sides.
            grate.length = width + 5f;
            Transform picture = Pictures.Add(grate.transform, "grate", place, 1f, 57).transform;
            picture.localRotation = Quaternion.identity;
            picture.localScale = Vector3.one * (grate.length / PictureLength);
            var body = grate.gameObject.AddComponent<BoxCollider2D>();
            body.size = new Vector2(PictureWidth * grate.length / PictureLength, grate.length);
            grate.block = PathFinder.Current.AddBlock(place, width * 0.5f + 1.5f);
        }

        void OnEnable() => Cage.Opened += OnCageOpened;
        void OnDisable() => Cage.Opened -= OnCageOpened;

        void OnCageOpened(Cage cage) => StartCoroutine(Rise());

        IEnumerator Rise()
        {
            yield return new WaitForSeconds(0.5f);
            Sounds.Play("chain", 0.9f, 0.7f);
            Shake.Add(0.3f);
            Vector3 from = transform.position, to = from + transform.up * (length + 2f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / RiseTime)
            {
                transform.position = Vector3.Lerp(from, to, t * t);
                yield return null;
            }
            PathFinder.Current.Remove(block);
            Sounds.Play("cage", 0.7f, 0.6f);
            Splash.Debris(from + transform.up * (length * 0.4f), new Color(0.4f, 0.38f, 0.36f), 12, 6f, 0.5f);
            Shake.Add(0.35f);
            Destroy(gameObject);
        }
    }
}
