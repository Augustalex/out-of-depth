using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>A round button on a touch screen, with a picture of what it does.</summary>
    public sealed class TouchButton
    {
        /// <summary>Thumbs don't look where they press.</summary>
        const float Generosity = 1.28f;
        static readonly Color Dark = new(0.03f, 0.07f, 0.1f);

        readonly RectTransform root;
        readonly CanvasGroup group;
        readonly Image disc, ring, glow, picture, fill, badge;
        readonly Lettering count;
        float press, shown, attention;

        /// <summary>What it shows at the moment.</summary>
        public struct Look
        {
            public string Picture;
            /// <summary>Drawn over the picture from below, for as much as there is left. Null when it isn't used up.</summary>
            public string Filled;
            public float Fill;
            public int Count;
            public bool IsShown, IsReady;
            /// <summary>Pictures that are painted are smaller than those in chalk.</summary>
            public float Scale;
            /// <summary>Something can be done with it that can't be done otherwise.</summary>
            public bool IsUrgent;
        }

        public TouchLayout.Spot Spot { get; }
        public float Size { get; private set; }
        public bool IsHeld { get; set; }
        /// <summary>The menu shows and moves all of them.</summary>
        public bool IsMarked { get; set; }
        public Vector2 Place { get => root.anchoredPosition; set => root.anchoredPosition = value; }
        bool isThere;

        public bool Overlaps(Vector2 centre, float radius) =>
            shown > 0f && Vector2.Distance(Place, centre) < Size * 0.5f + radius;

        public TouchButton(Transform parent, TouchLayout.Spot spot)
        {
            Spot = spot;
            root = (RectTransform)new GameObject("Button", typeof(RectTransform)).transform;
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            group = root.gameObject.AddComponent<CanvasGroup>();
            glow = Add("glow", 1.9f, Color.clear);
            disc = Add("dot", 1.04f, Dark);
            ring = Add("slot", 1.08f, Hud.Chalk);
            picture = Add("dot", 0.6f, Color.white);
            fill = Add("dot", 0.6f, Color.white);
            badge = Hud.AddImage(root, "dot", Vector2.one * 0.5f, Vector2.zero, 1f, new Color(0.05f, 0.1f, 0.13f));
            count = Hud.AddText(root, 22f, Hud.Chalk, Vector2.one * 0.5f, Vector2.zero);
        }

        Image Add(string name, float size, Color colour)
        {
            Image made = Hud.AddImage(root, name, Vector2.one * 0.5f, Vector2.zero, 1f, colour);
            made.rectTransform.anchorMin = Vector2.one * (0.5f - size * 0.5f);
            made.rectTransform.anchorMax = Vector2.one * (0.5f + size * 0.5f);
            made.rectTransform.sizeDelta = Vector2.zero;
            return made;
        }

        public void Resize(float size)
        {
            Size = size;
            root.sizeDelta = Vector2.one * size;
            count.Size = size * 0.17f;
            badge.rectTransform.sizeDelta = Vector2.one * (size * 0.36f);
            count.rectTransform.anchoredPosition = badge.rectTransform.anchoredPosition = new Vector2(size * 0.38f, -size * 0.36f);
        }

        /// <summary>How far away a finger is, where 1 is the last place that still counts. Hidden buttons can't be hit.</summary>
        public float Reach(Vector2 place) => isThere ? Vector2.Distance(place, Place) / (Size * 0.5f * Generosity) : float.MaxValue;

        public void Show(in Look look, float deltaTime, bool isTaught)
        {
            isThere = look.IsShown;
            shown = Mathf.MoveTowards(shown, look.IsShown ? 1f : 0f, deltaTime * 6f);
            group.alpha = shown * (look.IsReady || IsHeld || IsMarked ? 1f : 0.42f);
            press = Mathf.MoveTowards(press, IsHeld ? 1f : 0f, deltaTime * (IsHeld ? 14f : 6f));
            attention = isTaught || look.IsUrgent || IsMarked ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f) : Mathf.MoveTowards(attention, 0f, deltaTime * 3f);
            float pop = 0.7f + 0.3f * Mathf.SmoothStep(0f, 1f, shown);
            root.localScale = Vector3.one * (pop * (1f + 0.1f * press + 0.07f * attention));

            float warmth = Mathf.Max(press, attention, IsMarked ? 1f : 0f);
            disc.color = new Color(Dark.r + 0.16f * press, Dark.g + 0.13f * press, Dark.b + 0.06f * press, 0.5f + 0.2f * press);
            ring.color = Color.Lerp(new Color(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.75f), Hud.Gold, warmth);
            glow.color = new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.3f * warmth);

            picture.sprite = GameContent.Get<Sprite>(look.Picture);
            float scale = look.Scale > 0f ? look.Scale : 1f;
            picture.rectTransform.localScale = Vector3.one * scale;
            fill.enabled = look.Filled != null;
            if (fill.enabled)
            {
                fill.sprite = GameContent.Get<Sprite>(look.Filled);
                fill.rectTransform.localScale = Vector3.one * scale;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillAmount = look.Fill;
            }
            count.enabled = badge.enabled = look.Count > 0;
            if (count.enabled) count.Text = look.Count.ToString();
        }
    }
}
