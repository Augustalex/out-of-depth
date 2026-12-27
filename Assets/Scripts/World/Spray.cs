using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Drops that fly up from the surface, and bubbles that rise to it.</summary>
    public sealed class Spray : MonoBehaviour
    {
        const float Gravity = 24f;
        static readonly int Emission = Shader.PropertyToID("_Emission");
        static readonly Color Pale = new(0.86f, 0.95f, 0.94f);

        struct Bit
        {
            public SpriteRenderer Picture;
            public Vector2 Velocity;
            public float Size;
            public float Age, Life;
            public bool IsBubble;
        }

        readonly List<Bit> bits = new();
        MaterialPropertyBlock glow;
        float surface;

        public static Spray Create(Transform parent, float surface)
        {
            var spray = new GameObject("Spray").AddComponent<Spray>();
            spray.transform.SetParent(parent, false);
            spray.surface = surface;
            spray.glow = new MaterialPropertyBlock();
            return spray;
        }

        /// <summary>Something fell in here.</summary>
        public void Burst(float x)
        {
            for (int i = 0; i < 40; i++)
            {
                float side = Random.Range(-1f, 1f);
                // A crown to the sides, and a column in the middle.
                var velocity = new Vector2(side * 6.5f, Random.Range(5f, 11.5f) * (1.15f - Mathf.Abs(side) * 0.5f));
                Add("dot", new Vector2(x + side * 0.7f, surface), velocity, Random.Range(0.08f, 0.27f), 2.5f, 0.45f, false);
            }
            for (int i = 0; i < 22; i++) Bubble(new Vector2(x, surface - 0.6f) + Random.insideUnitCircle * 1.1f, new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(-9f, -1f)));
        }

        public void Bubble(Vector2 place, Vector2 velocity) =>
            Add(Random.value < 0.5f ? "bubble_2" : "bubble_3", place, velocity, Random.Range(0.12f, 0.42f), Random.Range(1.4f, 2.8f), 0.3f, true);

        void Add(string picture, Vector2 place, Vector2 velocity, float width, float life, float light, bool isBubble)
        {
            Sprite sprite = GameContent.Get<Sprite>(picture);
            float size = width / sprite.bounds.size.x;
            SpriteRenderer drawn = Pictures.Add(transform, sprite, place, size, 25, "Water Sprite", "Light");
            drawn.color = Pale;
            drawn.GetPropertyBlock(glow);
            glow.SetFloat(Emission, light);
            drawn.SetPropertyBlock(glow);
            bits.Add(new Bit { Picture = drawn, Velocity = velocity, Size = size, Life = life, IsBubble = isBubble });
        }

        void Update()
        {
            float time = Time.deltaTime;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit bit = bits[i];
                Vector2 place = bit.Picture.transform.position;
                bit.Age += time;
                if (bit.IsBubble)
                {
                    var rise = new Vector2(Mathf.Sin(bit.Age * 6f + i) * 0.7f, 2.6f);
                    bit.Velocity = Vector2.Lerp(bit.Velocity, rise, 1f - Mathf.Exp(-3.2f * time));
                }
                else
                {
                    bit.Velocity += Vector2.down * (Gravity * time);
                }
                place += bit.Velocity * time;
                bool isBack = bit.IsBubble ? place.y > surface - 0.1f : place.y < surface - 0.1f && bit.Velocity.y < 0f;
                if (isBack || bit.Age > bit.Life)
                {
                    Destroy(bit.Picture.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                bit.Picture.transform.position = place;
                bit.Picture.transform.localScale = Vector3.one * (bit.Size * Mathf.Clamp01(Mathf.Min(bit.Age * 8f + 0.3f, (bit.Life - bit.Age) * 3f)));
                bits[i] = bit;
            }
        }
    }
}
