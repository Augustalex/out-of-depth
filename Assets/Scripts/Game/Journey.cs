using System.Collections;
using LightSnack.Bosses;
using LightSnack.Colonies;
using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Between levels: out of one tunnel, down through wide water, and into the next. The place is a small level of its
    /// own, which the player swims through by itself with its family while the name of what comes next is written.
    /// </summary>
    public sealed class Journey : MonoBehaviour
    {
        const float SkipAfter = 1.5f;
        const float FadeTime = 1.1f;
        /// <summary>Goes on even if something is in the way (seconds).</summary>
        const float Longest = 45f;
        /// <summary>How big the view is on the way: close in the tunnels, and wide where it opens up.</summary>
        static readonly AnimationCurve ViewSize = new(new(0f, 9f), new(0.1f, 11f), new(0.24f, 19f), new(0.52f, 18.5f), new(0.72f, 13f), new(0.9f, 9f));
        static readonly Color Chalk = new(0.914f, 0.847f, 0.827f), Rust = new(0.86f, 0.62f, 0.5f);

        OpenWater water;
        LevelPlan plan;
        Giant giant;

        /// <summary>Somebody huge in the dark, who lights its bulb for a moment as the player passes.</summary>
        sealed class Giant
        {
            public AnglerPuppet Puppet;
            public float Light;
        }

        /// <param name="plan">The place in between, which has been built already.</param>
        public static IEnumerator Play(DeepGame game, LevelPlan plan, LevelPlan next)
        {
            var journey = new GameObject("Journey").AddComponent<Journey>();
            journey.plan = plan;
            yield return journey.Run(game, next);
            Destroy(journey.gameObject);
        }

        IEnumerator Run(DeepGame game, LevelPlan next)
        {
            PlayerController player = game.Player;
            var body = player.GetComponent<Rigidbody2D>();
            Hud hud = Hud.Current;
            Route route = Route.Of(plan.Find("path"));
            AddShapes(route.Points[0]);
            Lettering title = Write(next.Name, 74f, Chalk, 400f);
            Lettering second = Write(next.Subtitle, 30f, Rust, 310f);

            // Nobody chose this way, so it makes nobody hungry.
            var hunger = player.GetComponent<PlayerHunger>();
            hunger.IsCarried = true;
            float startedAt = Time.time, endsAt = float.MaxValue;
            while (Time.time < endsAt)
            {
                float now = Time.time - startedAt, part = route.Progress;
                bool isSkipped = now > SkipAfter && AnyInput.WasPressedThisFrame;
                if (endsAt == float.MaxValue && (part > 0.93f || isSkipped || now > Longest)) endsAt = Time.time + FadeTime;
                player.SetMoveInput(route.Steer(body.position));
                player.SetSprint(part > 0.06f);
                game.View.Hold = ViewSize.Evaluate(part);
                hud.Shade(Mathf.Clamp01(Mathf.Max(1f - now / FadeTime, 1f - (endsAt - Time.time) / FadeTime)), Color.black);
                Show(title, Mathf.InverseLerp(0.36f, 0.48f, part), part);
                Show(second, Mathf.InverseLerp(0.5f, 0.58f, part), part);
                water.Shade(ShadeAt(body.position.y));
                water.Move(game.View.transform.position);
                if (giant != null) Wake(giant, body.position);
                yield return null;
            }
            hud.Shade(1f, Color.black);
            player.SetMoveInput(Vector2.zero);
            player.SetSprint(false);
            hunger.IsCarried = false;
            game.View.Hold = 0f;
            Destroy(title.gameObject);
            Destroy(second.gameObject);
        }

        static Lettering Write(string text, float size, Color colour, float height)
        {
            Lettering line = Lettering.Create(Hud.Current.transform, text, size, colour);
            line.rectTransform.anchoredPosition = new Vector2(0f, height);
            line.Written = 0f;
            // Never above the dark at the end.
            line.transform.SetSiblingIndex(0);
            return line;
        }

        static void Show(Lettering line, float written, float part)
        {
            line.Written = written;
            Color colour = line.color;
            colour.a = Mathf.InverseLerp(0.86f, 0.76f, part);
            line.color = colour;
        }

        /// <summary>The colour of the water in the distance, darker the deeper it is.</summary>
        Color ShadeAt(float height)
        {
            float light = Mathf.Exp(-(plan.Surface - height) * 0.011f) * Mathf.Lerp(0.35f, 1f, plan.SunBrightness);
            return plan.Water * (0.05f + 0.42f * light);
        }

        void AddShapes(Vector2 start)
        {
            water = OpenWater.Create(transform, start, ShadeAt(start.y));
            foreach (LevelPlan.Thing thing in plan.Things)
            {
                if (thing.Kind is not ("whale" or "ray" or "jelly" or "giant")) continue;
                Vector2 place = thing.Position;
                float size = thing.Number(0, 1f), distance = thing.Number(1, 0.6f);
                switch (thing.Kind)
                {
                    case "whale": water.AddWhale(size, distance, place, new Vector2(-1.2f, 0.15f)); break;
                    case "ray": water.AddRay(size, distance, place, new Vector2(-2f, 0.5f)); break;
                    case "jelly": water.AddJelly(size, distance, place, new Vector2(-0.2f, 0.7f)); break;
                    case "giant":
                        var light = new Color(1f, 0.32f, 0.2f);
                        giant = new Giant { Puppet = AnglerPuppet.Create(transform, size, new Color(0.42f, 0.38f, 0.5f), light, -60) };
                        giant.Puppet.transform.position = place;
                        giant.Puppet.FacesRight = false;
                        giant.Puppet.Effort = 0.15f;
                        giant.Puppet.Lamp.Configure(light, 2.6f, 0.8f, 40f);
                        giant.Puppet.Lamp.Brightness = 0f;
                        break;
                }
            }
        }

        static void Wake(Giant giant, Vector2 player)
        {
            Vector2 offset = player - (Vector2)giant.Puppet.transform.position;
            bool isNear = offset.magnitude < 40f;
            if (isNear && giant.Light == 0f) Sounds.Play("deep_boom", 0.5f, 0.6f);
            giant.Light = Mathf.MoveTowards(giant.Light, isNear ? 1f : 0f, Time.deltaTime / 1.8f);
            giant.Puppet.Lamp.Brightness = giant.Light * (0.85f + 0.15f * Mathf.Sin(Time.time * 11f));
            giant.Puppet.Look = offset;
            giant.Puppet.Mouth = giant.Light * 0.25f;
        }
    }
}
