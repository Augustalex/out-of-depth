using System.Collections;
using System.Collections.Generic;
using LightSnack.Bosses;
using LightSnack.Colonies;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Between levels: the player swims alone through open water, down and away, with large shapes passing in the
    /// distance, while the name of the next place is written across the view.
    /// </summary>
    public sealed class Journey : MonoBehaviour
    {
        const float Length = 17f;
        const float SkipAfter = 1.5f;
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
        Color dark;

        public static IEnumerator Play(DeepGame game, int next, string name, string subtitle)
        {
            var journey = new GameObject("Journey").AddComponent<Journey>();
            yield return journey.Run(game, next, name, subtitle);
            Destroy(journey.gameObject);
        }

        IEnumerator Run(DeepGame game, int next, string name, string subtitle)
        {
            PlayerController player = game.Player;
            Hud hud = Hud.Current;
            float depth = next / 3f;
            dark = Color.Lerp(new Color(0.09f, 0.2f, 0.27f), new Color(0.035f, 0.06f, 0.1f), depth);
            WaterLightFeature.Surroundings = new WaterLightFeature.Environment
            {
                SurfaceHeight = Start.y + Mathf.Lerp(26f, 70f, depth), SunBrightness = Mathf.Lerp(1f, 0.15f, depth),
                Tint = Color.Lerp(new Color(0.35f, 0.75f, 0.9f), new Color(0.35f, 0.38f, 0.65f), depth),
            };
            game.Teleport(Start);
            game.View.Hold = 13f;
            BuildShapes(next);
            BuildDust();

            Lettering title = Lettering.Create(hud.transform, name, 74f, new Color(0.914f, 0.847f, 0.827f));
            Lettering second = Lettering.Create(hud.transform, subtitle, 30f, new Color(0.86f, 0.62f, 0.5f));
            title.rectTransform.anchoredPosition = new Vector2(0f, 300f);
            second.rectTransform.anchoredPosition = new Vector2(0f, 205f);
            title.Written = second.Written = 0f;

            for (float t = 0f; t < Length; t += Time.deltaTime)
            {
                if (t > SkipAfter && t < Length - 1.2f && AnyInput.WasPressedThisFrame) t = Length - 1.2f;
                // Down at first, and then level.
                float dive = Mathf.Lerp(-0.75f, -0.16f, Mathf.SmoothStep(0f, 1f, t / 9f));
                player.SetMoveInput(new Vector2(1f, dive + Mathf.Sin(t * 1.1f) * 0.16f).normalized);
                player.SetSprint(t > 2.2f && t < 5.5f);
                hud.Shade(Mathf.Max(1f - t / 1.6f, (t - (Length - 1.2f)) / 1.1f), Color.black);
                title.Written = Mathf.InverseLerp(5.5f, 8f, t);
                second.Written = Mathf.InverseLerp(8.2f, 9.8f, t);
                float fade = Mathf.InverseLerp(Length - 1f, Length - 2.6f, t);
                title.color = WithAlpha(title.color, fade);
                second.color = WithAlpha(second.color, fade);
                Move(game.View.transform.position);
                yield return null;
            }
            hud.Shade(1f, Color.black);
            player.SetMoveInput(Vector2.zero);
            player.SetSprint(false);
            game.View.Hold = 0f;
            Destroy(title.gameObject);
            Destroy(second.gameObject);
        }

        static Color WithAlpha(Color colour, float alpha) => new(colour.r, colour.g, colour.b, alpha);

        // ---- Shapes in the distance ----

        void BuildShapes(int next)
        {
            Add(Whale(5.5f), 0.72f, new Vector2(34f, 7f), new Vector2(-1.3f, 0.12f));
            Add(Jelly(1.4f), 0.55f, new Vector2(26f, -13f), new Vector2(-0.2f, 0.5f));
            Add(Jelly(0.8f), 0.65f, new Vector2(48f, -4f), new Vector2(-0.2f, 0.35f));
            Add(School("worker_body", "fish_body_1", 16), 0.45f, new Vector2(42f, 4f), new Vector2(-3.2f, 0.4f));
            // The deeper it gets, the bigger and closer.
            if (next > 1) Add(Whale(9f), 0.82f, new Vector2(70f, -20f), new Vector2(-1f, 0.5f));
            if (next > 1) Add(Jelly(2.2f), 0.6f, new Vector2(62f, -20f), new Vector2(-0.3f, 0.6f));
        }

        void Add(Transform body, float distance, Vector2 offset, Vector2 drift) =>
            shapes.Add(new Shape { Body = body, Distance = distance, Offset = offset, Drift = drift });

        SpriteRenderer Silhouette(Transform under, string picture, Vector2 place, Vector2 size, float shade)
        {
            SpriteRenderer drawn = Pictures.Add(under, picture, Vector2.zero, 1f, 0, "Silhouette", "Far");
            drawn.transform.localPosition = place;
            drawn.transform.localScale = size;
            // Lighter than the water behind, as big things far away are.
            shade *= 2.6f;
            drawn.color = new Color(dark.r * shade, dark.g * shade, dark.b * shade, 0.92f);
            return drawn;
        }

        Transform Whale(float size)
        {
            Transform whale = new GameObject("Whale").transform;
            whale.SetParent(transform, false);
            Silhouette(whale, "brute_body", Vector2.zero, new Vector2(-2.1f, 0.8f) * size, 0.55f);
            Silhouette(whale, "brute_fin_back", new Vector2(1.9f * size, 0f), new Vector2(-1.9f, 0.9f) * size, 0.55f);
            Silhouette(whale, "brute_fin_bottom", new Vector2(-0.4f * size, -0.15f * size), new Vector2(-1.5f, 1.3f) * size, 0.45f);
            return whale;
        }

        Transform Jelly(float size)
        {
            Transform jelly = new GameObject("Jelly").transform;
            jelly.SetParent(transform, false);
            Silhouette(jelly, "jelly_bell", Vector2.zero, Vector2.one * size, 0.7f);
            for (int i = -2; i <= 2; i++) Silhouette(jelly, "jelly_frill", new Vector2(i * 1.5f, -6f) * size, new Vector2(0.5f, 0.9f) * size, 0.6f);
            return jelly;
        }

        Transform School(string _, string picture, int count)
        {
            Transform school = new GameObject("School").transform;
            school.SetParent(transform, false);
            for (int i = 0; i < count; i++)
                Silhouette(school, picture, Vector2.Scale(Random.insideUnitCircle, new Vector2(13f, 6f)), new Vector2(-0.4f, 0.4f) * Random.Range(0.7f, 1.2f), 0.6f);
            return school;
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

        void Move(Vector2 eye)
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
