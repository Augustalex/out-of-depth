using System.Collections;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Between levels: the player and the family swim through open water, down and away, while the name of the next
    /// place is written across the view.
    /// </summary>
    public sealed class Journey : MonoBehaviour
    {
        const float Length = 17f;
        const float SkipAfter = 1.5f;

        OpenWater water;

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
            WaterLightFeature.Surroundings = new WaterLightFeature.Environment
            {
                SurfaceHeight = OpenWater.Start.y + Mathf.Lerp(26f, 70f, depth), SunBrightness = Mathf.Lerp(1f, 0.15f, depth),
                Tint = Color.Lerp(new Color(0.35f, 0.75f, 0.9f), new Color(0.35f, 0.38f, 0.65f), depth),
            };
            game.Teleport(OpenWater.Start);
            game.View.Hold = 13f;
            water = OpenWater.Create(transform, Color.Lerp(new Color(0.09f, 0.2f, 0.27f), new Color(0.035f, 0.06f, 0.1f), depth));
            AddShapes(next);
            Escort.Create(transform, player);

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
                water.Move(game.View.transform.position);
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

        void AddShapes(int next)
        {
            water.AddWhale(5.5f, 0.72f, new Vector2(34f, 7f), new Vector2(-1.3f, 0.12f));
            water.AddJelly(1.4f, 0.55f, new Vector2(26f, -13f), new Vector2(-0.2f, 0.5f));
            water.AddJelly(0.8f, 0.65f, new Vector2(48f, -4f), new Vector2(-0.2f, 0.35f));
            water.AddSchool(16, 0.45f, new Vector2(42f, 4f), new Vector2(-3.2f, 0.4f));
            // The deeper it gets, the bigger and closer.
            if (next < 2) return;
            water.AddWhale(9f, 0.82f, new Vector2(70f, -20f), new Vector2(-1f, 0.5f));
            water.AddJelly(2.2f, 0.6f, new Vector2(62f, -20f), new Vector2(-0.3f, 0.6f));
        }
    }
}
