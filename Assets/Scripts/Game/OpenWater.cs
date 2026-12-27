using System.Collections.Generic;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Water without a level in it: large shapes passing in the distance, and dust that shows the speed.</summary>
    public sealed class OpenWater : MonoBehaviour
    {
        const float WhaleSize = 0.45f;

        /// <summary>Lighter than the water behind, as big things far away are.</summary>
        const float Paleness = 2.6f;

        struct Shape
        {
            public Transform Body;
            /// <summary>Beats as it swims, or is null.</summary>
            public Transform Fluke;
            public float Distance;
            public Vector2 Offset;
            public Vector2 Drift;
            /// <summary>How much it gets flatter and rounder again, for those who swim that way.</summary>
            public float Pulse;
            public float Rhythm;
        }

        readonly List<Shape> shapes = new();
        readonly List<(SpriteRenderer picture, float strength)> silhouettes = new();
        readonly List<(Transform dot, float depth, Vector2 offset)> dust = new();
        Vector2 origin;
        Color shade;

        /// <param name="origin">Where the scene starts.</param>
        /// <param name="shade">The colour of the water far away.</param>
        public static OpenWater Create(Transform parent, Vector2 origin, Color shade)
        {
            var water = new GameObject("Open Water").AddComponent<OpenWater>();
            water.transform.SetParent(parent, false);
            water.origin = origin;
            water.BuildDust();
            water.Shade(shade);
            return water;
        }

        /// <summary>The colour of the water far away, which everything in the distance takes on.</summary>
        public void Shade(Color water)
        {
            foreach ((SpriteRenderer picture, float strength) in silhouettes)
            {
                float light = strength * Paleness;
                picture.color = new Color(water.r * light, water.g * light, water.b * light, 0.92f);
            }
            shade = water;
        }

        /// <param name="distance">0 is close by, and 1 is so far away that it follows the view.</param>
        /// <param name="offset">From where the scene starts.</param>
        public void AddWhale(float size, float distance, Vector2 offset, Vector2 drift)
        {
            Transform whale = Group("Whale");
            Transform fluke = Group("Fluke");
            fluke.SetParent(whale, false);
            fluke.localPosition = new Vector2(6.9f, -0.2f) * (size * WhaleSize);
            Silhouette(fluke, "far_fluke", new Vector2(1.6f, 0f) * (size * WhaleSize), size * WhaleSize, 0.5f, 0);
            Silhouette(whale, "far_whale", Vector2.zero, size * WhaleSize, 0.5f, 1);
            Add(new Shape { Body = whale, Fluke = fluke, Distance = distance, Offset = offset, Drift = drift, Rhythm = 1.1f });
        }

        public void AddJelly(float size, float distance, Vector2 offset, Vector2 drift)
        {
            Transform jelly = Group("Jelly");
            Silhouette(jelly, "far_jelly", Vector2.zero, size, 0.6f, 1);
            Add(new Shape { Body = jelly, Distance = distance, Offset = offset, Drift = drift, Pulse = 0.07f, Rhythm = 1.6f });
        }

        public void AddRay(float size, float distance, Vector2 offset, Vector2 drift)
        {
            Transform ray = Group("Ray");
            Silhouette(ray, "far_ray", Vector2.zero, size, 0.55f, 1);
            Add(new Shape { Body = ray, Distance = distance, Offset = offset, Drift = drift, Pulse = 0.28f, Rhythm = 1.4f });
        }

        public void AddSchool(int count, float distance, Vector2 offset, Vector2 drift)
        {
            Transform school = Group("School");
            for (int i = 0; i < count; i++)
            {
                Vector2 place = Vector2.Scale(Random.insideUnitCircle, new Vector2(13f, 6f));
                float size = Random.Range(0.35f, 0.6f);
                Silhouette(school, "fish_body_1", place, size, 0.6f, 1).flipX = true;
                Silhouette(school, "fish_fin_back_1", place, size, 0.6f, 0).flipX = true;
            }
            Add(new Shape { Body = school, Distance = distance, Offset = offset, Drift = drift, Rhythm = 0.5f });
        }

        void Add(Shape shape)
        {
            shapes.Add(shape);
            Shade(shade);
        }

        Transform Group(string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(transform, false);
            return group;
        }

        SpriteRenderer Silhouette(Transform under, string picture, Vector2 place, float size, float strength, int order)
        {
            SpriteRenderer drawn = Pictures.Add(under, picture, Vector2.zero, size, order, "Silhouette", "Far");
            drawn.transform.localPosition = place;
            silhouettes.Add((drawn, strength));
            return drawn;
        }

        void BuildDust()
        {
            for (int i = 0; i < 70; i++)
            {
                float depth = Random.Range(0.1f, 0.75f);
                SpriteRenderer dot = Pictures.Add(transform, "dot", origin, Random.Range(0.02f, 0.07f) * (1.2f - depth), 2, "Water Sprite", "Near");
                dot.color = new Color(0.8f, 0.9f, 0.95f, Random.Range(0.15f, 0.5f));
                dust.Add((dot.transform, depth, new Vector2(Random.Range(-28f, 28f), Random.Range(-16f, 16f))));
            }
        }

        /// <summary>Call every frame with the middle of the view.</summary>
        public void Move(Vector2 eye)
        {
            Vector2 moved = eye - origin;
            for (int i = 0; i < shapes.Count; i++)
            {
                Shape shape = shapes[i];
                shape.Offset += shape.Drift * Time.deltaTime;
                shapes[i] = shape;
                shape.Body.position = origin + moved * shape.Distance + shape.Offset;
                float beat = Mathf.Sin(Time.time * shape.Rhythm + i * 2f);
                shape.Body.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.5f + i) * 3f);
                shape.Body.localScale = new Vector3(1f - beat * shape.Pulse * 0.3f, 1f - (beat * 0.5f + 0.5f) * shape.Pulse, 1f);
                if (shape.Fluke != null) shape.Fluke.localRotation = Quaternion.Euler(0f, 0f, beat * 13f);
            }
            foreach ((Transform dot, float depth, Vector2 offset) in dust)
            {
                Vector2 place = offset - moved * (1f - depth);
                dot.position = eye + new Vector2(Mathf.Repeat(place.x + 28f, 56f) - 28f, Mathf.Repeat(place.y + 16f, 32f) - 16f);
            }
        }
    }
}
