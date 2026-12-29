using LightSnack.Colonies;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Under the eye in the upper right corner: a scale from a skull to a smile that shows how bad or good the others think
    /// that the player is, with the reason for the last change below it.
    /// </summary>
    public sealed class MoralityMeter : MonoBehaviour
    {
        const float HalfWidth = 74f, Thickness = 7f;
        /// <summary>From the upper right corner.</summary>
        static readonly Vector2 Place = new(-140f, -152f);
        const float NewsLasts = 2.6f;
        /// <summary>Smaller changes, such as mouthfuls of food, make no fuss.</summary>
        const float Noticeable = 0.02f;
        static readonly Color Dark = new(0.03f, 0.06f, 0.09f, 0.75f);
        static readonly Color Dim = new(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.55f);

        Image filled, knob, halo, skull, smile;
        Lettering word;
        Morality morality;
        float shown;
        float newsAge = 99f;
        float shock;
        float direction;
        string news;

        public static MoralityMeter Create(Transform parent)
        {
            var root = (RectTransform)new GameObject("Morality", typeof(RectTransform)).transform;
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            root.anchoredPosition = Place;
            var meter = root.gameObject.AddComponent<MoralityMeter>();
            meter.Build();
            return meter;
        }

        void Build()
        {
            Bar(0f, 2f * HalfWidth + 6f, Thickness + 6f, Dark);
            Bar(0f, 2f * HalfWidth, Thickness, new Color(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.28f));
            filled = Bar(0f, 0f, Thickness, Hud.Gold);
            // Where it turns bad or good, and the middle.
            foreach (float at in new[] { -Morality.Edge, 0f, Morality.Edge }) Bar(at * HalfWidth, 3f, at == 0f ? 17f : 12f, Hud.Chalk);
            var centre = Vector2.one * 0.5f;
            skull = Hud.AddImage(transform, "icon_skull", centre, new Vector2(-HalfWidth - 24f, 0f), 34f, Dim);
            smile = Hud.AddImage(transform, "icon_happy", centre, new Vector2(HalfWidth + 26f, 0f), 36f, Dim);
            halo = Hud.AddImage(transform, "dot", centre, Vector2.zero, 44f, Color.clear);
            knob = Hud.AddImage(transform, "dot", centre, Vector2.zero, 19f, Hud.Chalk);
            word = Hud.AddText(transform, 18f, Dim, centre, new Vector2(0f, -28f));
        }

        Image Bar(float x, float width, float height, Color colour)
        {
            Image made = Hud.AddImage(transform, "dot", Vector2.one * 0.5f, new Vector2(x, 0f), new Vector2(width, height), colour);
            made.sprite = null;
            return made;
        }

        public void Watch(Morality whose)
        {
            morality = whose;
            morality.Changed += (amount, why) =>
            {
                news = why;
                newsAge = 0f;
                direction = Mathf.Sign(amount);
                if (Mathf.Abs(amount) >= Noticeable) shock = 1f;
            };
        }

        void LateUpdate()
        {
            if (morality == null) return;
            shown = Mathf.MoveTowards(shown, morality.Value, Time.deltaTime * 0.7f);
            newsAge += Time.deltaTime;
            shock = Mathf.MoveTowards(shock, 0f, Time.deltaTime * 0.9f);

            float x = shown * HalfWidth;
            filled.rectTransform.anchoredPosition = new Vector2(x * 0.5f, 0f);
            filled.rectTransform.sizeDelta = new Vector2(Mathf.Abs(x), Thickness);
            Color side = shown < 0f ? Hud.Coral : Hud.Gold, change = direction < 0f ? Hud.Coral : Hud.Gold;
            filled.color = side;
            knob.rectTransform.anchoredPosition = halo.rectTransform.anchoredPosition = new Vector2(x, 0f);
            knob.color = Color.Lerp(Hud.Chalk, change, shock);
            knob.rectTransform.localScale = Vector3.one * (1f + 0.6f * shock);
            halo.color = new Color(change.r, change.g, change.b, 0.5f * shock);
            halo.rectTransform.localScale = Vector3.one * (1f + 1.2f * (1f - shock));
            Light(skull, Hud.Coral, morality.IsBad, direction < 0f);
            Light(smile, Hud.Gold, morality.IsGood, direction > 0f);

            bool isNews = newsAge < NewsLasts;
            word.Text = isNews ? news : morality.IsBad ? "bad" : morality.IsGood ? "good" : "neutral";
            word.color = isNews ? change : morality.IsBad ? Hud.Coral : morality.IsGood ? Hud.Gold : Dim;
        }

        void Light(Image end, Color colour, bool isReached, bool isGoingThere)
        {
            end.color = isReached ? colour : isGoingThere ? Color.Lerp(Dim, colour, shock) : Dim;
            end.rectTransform.localScale = Vector3.one * (1f + (isGoingThere ? 0.35f * shock : 0f));
        }
    }
}
