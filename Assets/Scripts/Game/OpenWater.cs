using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Water without a level in it: large shapes passing in the distance, and dust that shows the speed.</summary>
    public sealed class OpenWater : MonoBehaviour
    {
        /// <summary>Far away from every level.</summary>
        public static readonly Vector2 Start = new(-3000f, 0f);

        struct Shape
        {
            public Transform Body;
            public float Distance;
            public Vector2 Offset;
            public Vector2 Drift;
        }

        readonly List<Shape> shapes = new();
        readonly List<(Transform dot, float depth, Vector2 offset)> dust = new();
        Color shade;

        /// <param name="shade">The colour of the water far away.</param>
        public static OpenWater Create(Transform parent, Color shade)
        {
            var water = new GameObject("Open Water").AddComponent<OpenWater>();
            water.transform.SetParent(parent, false);
            water.shade = shade;
            water.BuildDust();
            return water;
        }

        /// <param name="distance">0 is close by, and 1 is so far away that it follows the view.</param>
        /// <param name="offset">From where the scene starts.</param>
        public void AddWhale(float size, float distance, Vector2 offset, Vector2 drift)
        {
            Transform whale = Group("Whale");
            Silhouette(whale, "brute_body", Vector2.zero, new Vector2(-2.1f, 0.8f) * size, 0.55f);
            Silhouette(whale, "brute_fin_back", new Vector2(1.9f * size, 0f), new Vector2(-1.9f, 0.9f) * size, 0.55f);
            Silhouette(whale, "brute_fin_bottom", new Vector2(-0.4f * size, -0.15f * size), new Vector2(-1.5f, 1.3f) * size, 0.45f);
            Add(whale, distance, offset, drift);
        }

        public void AddJelly(float size, float distance, Vector2 offset, Vector2 drift)
        {
            Transform jelly = Group("Jelly");
            Silhouette(jelly, "jelly_bell", Vector2.zero, Vector2.one * size, 0.7f);
            for (int i = -2; i <= 2; i++) Silhouette(jelly, "jelly_frill", new Vector2(i * 1.5f, -6f) * size, new Vector2(0.5f, 0.9f) * size, 0.6f);
            Add(jelly, distance, offset, drift);
        }

        public void AddSchool(int count, float distance, Vector2 offset, Vector2 drift)
        {
            Transform school = Group("School");
            for (int i = 0; i < count; i++)
                Silhouette(school, "fish_body_1", Vector2.Scale(Random.insideUnitCircle, new Vector2(13f, 6f)), new Vector2(-0.4f, 0.4f) * Random.Range(0.7f, 1.2f), 0.6f);
            Add(school, distance, offset, drift);
        }

        void Add(Transform body, float distance, Vector2 offset, Vector2 drift) =>
            shapes.Add(new Shape { Body = body, Distance = distance, Offset = offset, Drift = drift });

        Transform Group(string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(transform, false);
            return group;
        }

        void Silhouette(Transform under, string picture, Vector2 place, Vector2 size, float strength)
        {
            SpriteRenderer drawn = Pictures.Add(under, picture, Vector2.zero, 1f, 0, "Silhouette", "Far");
            drawn.transform.localPosition = place;
            drawn.transform.localScale = size;
            // Lighter than the water behind, as big things far away are.
            strength *= 2.6f;
            drawn.color = new Color(shade.r * strength, shade.g * strength, shade.b * strength, 0.92f);
        }

        void BuildDust()
        {
            for (int i = 0; i < 70; i++)
            {
                float depth = Random.Range(0.1f, 0.75f);
                SpriteRenderer dot = Pictures.Add(transform, "dot", Start, Random.Range(0.02f, 0.07f) * (1.2f - depth), 2, "Water Sprite", "Near");
                dot.color = new Color(0.8f, 0.9f, 0.95f, Random.Range(0.15f, 0.5f));
                dust.Add((dot.transform, depth, new Vector2(Random.Range(-28f, 28f), Random.Range(-16f, 16f))));
            }
        }

        /// <summary>Call every frame with the middle of the view.</summary>
        public void Move(Vector2 eye)
        {
            Vector2 moved = eye - Start;
            for (int i = 0; i < shapes.Count; i++)
            {
                Shape shape = shapes[i];
                shape.Offset += shape.Drift * Time.deltaTime;
                shapes[i] = shape;
                shape.Body.position = Start + moved * shape.Distance + shape.Offset;
                shape.Body.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.5f + i) * 4f);
            }
            foreach ((Transform dot, float depth, Vector2 offset) in dust)
            {
                Vector2 place = offset - moved * (1f - depth);
                dot.position = eye + new Vector2(Mathf.Repeat(place.x + 28f, 56f) - 28f, Mathf.Repeat(place.y + 16f, 32f) - 16f);
            }
        }
    }
}
