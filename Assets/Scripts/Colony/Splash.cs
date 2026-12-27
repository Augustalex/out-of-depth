using System.Collections;
using LightSnack.Items;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>Short-lived effects: blood, bones, blasts and rings.</summary>
    public static class Splash
    {
        public static void Blood(Vector2 place, float amount)
        {
            int count = Mathf.Clamp(Mathf.RoundToInt(amount * 1.5f), 1, 8);
            for (int i = 0; i < count; i++)
                GlobalItemSpawner.Spawn(GameContent.Get<GameObject>("Blood"), place + Random.insideUnitCircle * 0.5f, 360f, Random.Range(0.5f, 1.1f));
        }

        public static void Bones(ColonyFish fish)
        {
            if (!fish.TryGetComponent(out FishEaten eaten) || eaten.BoneTemplate == null) return;
            GameObject bones = GlobalItemSpawner.Spawn(eaten.BoneTemplate, fish.Position, 40f);
            if (bones == null) return;
            bones.transform.localScale = eaten.BoneScale;
            Spittable.AddTo(bones);
        }

        /// <summary>A ring that grows and fades.</summary>
        public static void Ring(Vector2 place, float radius, Color colour, float time = 0.5f, float width = 0.25f)
        {
            LineRenderer ring = Ring(null, 48, colour, width);
            ring.gameObject.AddComponent<Runner>().StartCoroutine(Grow());

            IEnumerator Grow()
            {
                for (float t = 0f; t < 1f; t += Time.deltaTime / time)
                {
                    float eased = 1f - (1f - t) * (1f - t);
                    SetRing(ring, place, radius * eased);
                    Color faded = colour;
                    faded.a *= 1f - t;
                    ring.startColor = ring.endColor = faded;
                    ring.widthMultiplier = width * (1.2f - t);
                    yield return null;
                }
                Object.Destroy(ring.gameObject);
            }
        }

        public static LineRenderer Ring(Transform parent, int points, Color colour, float width)
        {
            var ring = new GameObject("Ring").AddComponent<LineRenderer>();
            ring.transform.SetParent(parent, false);
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = points;
            ring.sharedMaterial = GameContent.Get<Material>("Glow Line");
            ring.startColor = ring.endColor = colour;
            ring.widthMultiplier = width;
            ring.sortingLayerName = "Light";
            ring.sortingOrder = 20;
            return ring;
        }

        public static void SetRing(LineRenderer ring, Vector2 place, float radius, float wobble = 0f, float phase = 0f)
        {
            int count = ring.positionCount;
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2f * Mathf.PI / count;
                float reach = radius * (1f + wobble * Mathf.Sin(angle * 5f + phase));
                ring.SetPosition(i, place + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach);
            }
        }

        /// <summary>Small bits of food that fly into somebody's mouth.</summary>
        public static void Morsels(Vector2 place, ColonyFish eater, Color colour, int count, string material = "Water Sprite")
        {
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer bit = Pictures.Add(null, "dot", place + Random.insideUnitCircle * 0.3f, Random.Range(0.1f, 0.2f), 30, material);
                bit.color = colour;
                bit.gameObject.AddComponent<Runner>().StartCoroutine(Fly(bit.transform));
            }

            IEnumerator Fly(Transform bit)
            {
                Vector2 start = bit.position, burst = Random.insideUnitCircle * 0.9f;
                Vector3 size = bit.localScale;
                float time = Random.Range(0.22f, 0.45f);
                for (float t = 0f; t < 1f && eater != null; t += Time.deltaTime / time)
                {
                    bit.position = Vector2.Lerp(start, eater.MouthPlace, t * t) + burst * Mathf.Sin(t * Mathf.PI);
                    bit.localScale = size * (1f - 0.5f * t);
                    yield return null;
                }
                Object.Destroy(bit.gameObject);
            }
        }

        /// <summary>A flash of light in the water.</summary>
        public static void Flash(Vector2 place, Color colour, float strength, float range, float time)
        {
            var lamp = new GameObject("Flash").AddComponent<WaterLamp>();
            lamp.transform.position = place;
            lamp.Configure(colour, strength, 1.2f, range);
            lamp.gameObject.AddComponent<Runner>().StartCoroutine(Fade());

            IEnumerator Fade()
            {
                for (float t = 0f; t < 1f; t += Time.deltaTime / time)
                {
                    lamp.Brightness = (1f - t) * (1f - t);
                    yield return null;
                }
                Object.Destroy(lamp.gameObject);
            }
        }

        /// <summary>Pieces of something that broke.</summary>
        public static void Debris(Vector2 place, Color colour, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer piece = Pictures.Add(null, "item_pebble", place + Random.insideUnitCircle * size, Random.Range(0.25f, 0.9f) * size * 0.5f, 30);
                piece.color = colour;
                piece.gameObject.AddComponent<Runner>().StartCoroutine(Fall(piece, Random.insideUnitCircle * speed + Vector2.up * speed * 0.3f));
            }

            static IEnumerator Fall(SpriteRenderer piece, Vector2 velocity)
            {
                float spin = Random.Range(-240f, 240f), time = Random.Range(1.4f, 2.6f);
                Color colour = piece.color;
                for (float t = 0f; t < time; t += Time.deltaTime)
                {
                    velocity = Vector2.Lerp(velocity, Vector2.down * 2.5f, 1f - Mathf.Exp(-2.4f * Time.deltaTime));
                    piece.transform.position += (Vector3)velocity * Time.deltaTime;
                    piece.transform.Rotate(0f, 0f, spin * Time.deltaTime);
                    colour.a = Mathf.Clamp01((time - t) * 2f);
                    piece.color = colour;
                    yield return null;
                }
                Object.Destroy(piece.gameObject);
            }
        }

        /// <summary>A small cloud that spreads and is gone.</summary>
        public static void Dust(Vector2 place, Color colour)
        {
            for (int i = 0; i < 12; i++)
            {
                SpriteRenderer puff = Pictures.Add(null, "puff", place + Random.insideUnitCircle * 0.3f, 1f, 31);
                puff.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                float size = Random.Range(0.5f, 1.2f) / puff.sprite.bounds.size.x;
                puff.gameObject.AddComponent<Runner>().StartCoroutine(Spread(puff, Random.insideUnitCircle * 3.4f, size));
            }
            Debris(place, colour, 9, 5f, 0.28f);

            IEnumerator Spread(SpriteRenderer puff, Vector2 velocity, float size)
            {
                float time = Random.Range(0.7f, 1.3f);
                for (float t = 0f; t < 1f; t += Time.deltaTime / time)
                {
                    velocity *= Mathf.Exp(-3f * Time.deltaTime);
                    puff.transform.position += (Vector3)(velocity * Time.deltaTime);
                    puff.transform.localScale = Vector3.one * (size * (0.5f + 1.5f * Mathf.Sqrt(t)));
                    puff.color = new Color(colour.r, colour.g, colour.b, 0.65f * (1f - t) * (1f - t));
                    yield return null;
                }
                Object.Destroy(puff.gameObject);
            }
        }

        /// <summary>Something to run coroutines on.</summary>
        public sealed class Runner : MonoBehaviour
        {
        }
    }
}
