using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// The end: whoever is left of the family swims with the player up towards the light, while the credits pass by, to
    /// the music that was written for them.
    /// </summary>
    public sealed class Homecoming : MonoBehaviour
    {
        const float Length = 46f;
        const float SkipAfter = 4f, SkipTime = 1.8f;
        /// <summary>Far away from every level.</summary>
        static readonly Vector2 Start = new(-3000f, 0f);
        /// <summary>To the right, since the credits are to the left.</summary>
        static readonly Vector2 PlayerPlace = new(0.2f, 0.06f);
        static readonly Color Chalk = new(0.95f, 0.9f, 0.87f);
        static readonly Color Deep = new(0.35f, 0.5f, 0.75f), Shallow = new(0.42f, 0.86f, 0.95f);
        /// <summary>The light that it begins and ends in.</summary>
        public static readonly Color Glare = new(0.8f, 0.94f, 0.95f);

        Hud hud;
        float now;

        public static IEnumerator Play(DeepGame game)
        {
            var home = new GameObject("Homecoming").AddComponent<Homecoming>();
            yield return home.Run(game);
            Destroy(home.gameObject);
        }

        IEnumerator Run(DeepGame game)
        {
            hud = Hud.Current;
            PlayerController player = game.Player;
            Light(0f);
            game.Teleport(Start);
            game.Frame(PlayerPlace);
            game.View.Hold = 13f;
            Score.Current.Play("IntroMusic", 0.8f, fromStart: true);
            OpenWater water = OpenWater.Create(transform, Start, new Color(0.1f, 0.25f, 0.33f));
            water.AddWhale(6f, 0.75f, new Vector2(46f, 20f), new Vector2(-1.1f, 0.4f));
            water.AddSchool(18, 0.5f, new Vector2(30f, 5f), new Vector2(-1.5f, 0.8f));
            water.AddSchool(22, 0.6f, new Vector2(95f, 45f), new Vector2(-1.8f, 0.2f));
            water.AddRay(1.5f, 0.55f, new Vector2(78f, 14f), new Vector2(-1.6f, 0.5f));
            water.AddJelly(1.4f, 0.6f, new Vector2(60f, 5f), new Vector2(-0.2f, 0.9f));
            Escort.Create(transform, player);

            string ending = Family.NumberAlong switch
            {
                3 => "together again",
                0 => "alone again",
                _ => "what is left of the family",
            };
            StartCoroutine(Write(ending, 62f, new Vector2(0f, 330f), 2f, 9f));
            StartCoroutine(ShowCredits(10f, 26f));
            StartCoroutine(Write("more music", 34f, new Vector2(-520f, 40f), 27f, 36f));
            StartCoroutine(Write("kevin macleod\nstellardrone\nsei mutsuki (peritune)\nemma_ma, holiznacc0", 25f, new Vector2(-520f, -90f), 27.6f, 36f));
            StartCoroutine(Write("a light snack", 66f, new Vector2(0f, 330f), 37f, Length));
            StartCoroutine(Write("thank you for playing", 32f, new Vector2(0f, 230f), 38.4f, Length));

            for (now = 0f; now < Length; now += Time.deltaTime)
            {
                if (now > SkipAfter && now < Length - SkipTime && AnyInput.WasPressedThisFrame) now = Length - SkipTime;
                float part = now / Length;
                Light(part);
                player.SetMoveInput(new Vector2(1f, 0.3f + Mathf.Sin(now * 0.8f) * 0.22f).normalized);
                hud.Shade(Mathf.Max(1f - now / 2.5f, (now - (Length - SkipTime)) / (SkipTime - 0.1f)), Glare);
                water.Move(game.View.transform.position);
                yield return null;
            }
            hud.Shade(1f, Glare);
            player.SetMoveInput(Vector2.zero);
        }

        /// <summary>The surface comes closer, and the sun with it.</summary>
        static void Light(float part) => WaterLightFeature.Surroundings = new WaterLightFeature.Environment
        {
            SurfaceHeight = Start.y + 125f, SunBrightness = Mathf.Lerp(0.8f, 2.2f, part), Tint = Color.Lerp(Deep, Shallow, part),
        };

        IEnumerator Write(string text, float size, Vector2 place, float from, float until)
        {
            while (now < from) yield return null;
            Lettering line = Lettering.Create(hud.transform, text, size, Chalk);
            line.rectTransform.anchoredPosition = place;
            // Never above the light at the end.
            line.transform.SetSiblingIndex(0);
            while (now < until)
            {
                line.Written = (now - from) / 1.8f;
                line.color = new Color(Chalk.r, Chalk.g, Chalk.b, Mathf.Clamp01(until - now));
                yield return null;
            }
            Destroy(line.gameObject);
        }

        /// <summary>As they were drawn for the first version of the game.</summary>
        IEnumerator ShowCredits(float from, float until)
        {
            while (now < from) yield return null;
            var drawn = new GameObject("Credits", typeof(RectTransform)).AddComponent<Image>();
            drawn.transform.SetParent(hud.transform, false);
            drawn.transform.SetSiblingIndex(0);
            drawn.sprite = GameContent.Get<Sprite>("Credits");
            drawn.preserveAspect = true;
            drawn.raycastTarget = false;
            RectTransform rect = drawn.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(70f, 40f);
            rect.sizeDelta = Vector2.one * 1080f;
            while (now < until)
            {
                drawn.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(now - from, until - now) / 1.4f));
                yield return null;
            }
            Destroy(drawn.gameObject);
        }

        void OnDestroy() => StopAllCoroutines();
    }
}
