using System;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>Something in the menu that can be picked, with a key, a button, the mouse or a finger.</summary>
    public abstract class MenuEntry
    {
        protected static readonly Vector2 Centre = Vector2.one * 0.5f;
        /// <summary>From 0 to 1: how much it is picked.</summary>
        protected float Warmth { get; private set; }

        /// <summary>What a pointer has to hit.</summary>
        public RectTransform Area { get; }
        public virtual bool CanBePicked => true;
        /// <summary>It is passed by, unless there is nothing else in that direction.</summary>
        public virtual bool IsLastChoice => false;
        /// <summary>Hangs the bulb beside it. The others light up by themselves.</summary>
        public virtual bool WantsBulb => !hidesBulb;
        bool hidesBulb;

        /// <param name="place">Of its left edge, from the middle of the page.</param>
        protected MenuEntry(Transform page, Vector2 place, Vector2 size)
        {
            Area = (RectTransform)new GameObject(GetType().Name, typeof(RectTransform)).transform;
            Area.SetParent(page, false);
            Area.anchorMin = Area.anchorMax = Centre;
            Area.pivot = new Vector2(0f, 0.5f);
            Area.anchoredPosition = place;
            Area.sizeDelta = size;
        }

        internal void SetWithoutBulb() => hidesBulb = true;

        /// <summary>Its middle, on the page.</summary>
        public Vector2 Middle => Area.anchoredPosition + new Vector2(Area.sizeDelta.x * (0.5f - Area.pivot.x), Area.sizeDelta.y * (0.5f - Area.pivot.y));

        public virtual void Press() { }

        /// <summary>One step to the right or the left. Returns false if that means nothing to it.</summary>
        public virtual bool Change(int step) => false;

        /// <summary>A finger or the mouse is held down on it, at a place from its lower left corner.</summary>
        public virtual void Drag(Vector2 place) { }

        /// <summary>Let go of on it. Most of them are pressed by that.</summary>
        public virtual void Release(Vector2 place) => Press();

        public void Show(bool isPicked, float deltaTime)
        {
            Warmth = Mathf.MoveTowards(Warmth, isPicked ? 1f : 0f, deltaTime * 7f);
            Draw(Mathf.SmoothStep(0f, 1f, Warmth), deltaTime);
        }

        protected abstract void Draw(float warmth, float deltaTime);

        protected Lettering AddText(string text, float size, float x, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            Lettering made = Lettering.Create(Area, text, size, Hud.Chalk, anchor);
            made.rectTransform.anchorMin = made.rectTransform.anchorMax = made.rectTransform.pivot = new Vector2(0f, 0.5f);
            made.rectTransform.anchoredPosition = new Vector2(x, 0f);
            made.rectTransform.sizeDelta = Vector2.zero;
            return made;
        }

        protected Image AddImage(string picture, float x, float size, Color colour)
        {
            Image made = Hud.AddImage(Area, picture, new Vector2(0f, 0.5f), new Vector2(x, 0f), size, colour);
            return made;
        }

        protected static Color Fade(Color colour, float alpha) => new(colour.r, colour.g, colour.b, colour.a * alpha);
    }

    public static class MenuEntryExtensions
    {
        /// <summary>For pages that are too full for the bulb.</summary>
        public static T HidesBulb<T>(this T item) where T : MenuEntry
        {
            item.SetWithoutBulb();
            return item;
        }
    }

    /// <summary>Words that do something.</summary>
    public sealed class WordItem : MenuEntry
    {
        readonly Lettering words;
        readonly Action act;

        public WordItem(Transform page, Vector2 place, string text, float size, Action act) : base(page, place, new Vector2(520f, size * 2.3f))
        {
            this.act = act;
            words = AddText(text, size, 0f);
            Area.sizeDelta = new Vector2(words.MeasureWidth() + size * 1.4f, Area.sizeDelta.y);
        }

        public override void Press()
        {
            Sounds.Play("tick", 0.6f);
            act();
        }

        protected override void Draw(float warmth, float deltaTime)
        {
            words.color = Color.Lerp(Fade(Hud.Chalk, 0.82f), Hud.Gold, warmth);
            words.rectTransform.anchoredPosition = new Vector2(10f * warmth, 0f);
            words.Weight = Mathf.Lerp(0.125f, 0.15f, warmth);
        }
    }

    /// <summary>A name with something to set behind it.</summary>
    public abstract class SettingItem : MenuEntry
    {
        readonly Lettering words;
        protected float ValueAt { get; }

        protected SettingItem(Transform page, Vector2 place, string text, float size, float valueAt, float width) : base(page, place, new Vector2(width, size * 2.6f))
        {
            ValueAt = valueAt;
            words = AddText(text, size, 0f);
        }

        protected override void Draw(float warmth, float deltaTime) => words.color = Color.Lerp(Fade(Hud.Chalk, 0.82f), Hud.Gold, warmth);
    }

    /// <summary>An amount, shown as bubbles that grow. They can be touched and dragged across.</summary>
    public sealed class AmountItem : SettingItem
    {
        const int Steps = 10;
        const float Spacing = 45f;

        readonly Image[] bubbles = new Image[Steps], water = new Image[Steps];
        readonly float[] sizes = new float[Steps];
        readonly Func<float> get;
        readonly Action<float> set;
        readonly Action heard;

        /// <param name="heard">Lets the player hear or see what it is now.</param>
        public AmountItem(Transform page, Vector2 place, string text, float size, float valueAt, Func<float> get, Action<float> set, Action heard = null)
            : base(page, place, text, size, valueAt, valueAt + Steps * Spacing + 20f)
        {
            this.get = get;
            this.set = set;
            this.heard = heard;
            for (int i = 0; i < Steps; i++)
            {
                float across = 17f + 2.4f * i, x = ValueAt + (i + 0.5f) * Spacing, rise = Mathf.Sin(i * 1.9f) * 4f;
                sizes[i] = across;
                water[i] = AddImage("dot", x, across, Color.clear);
                bubbles[i] = AddImage("slot", x, across + 4f, Hud.Chalk);
                water[i].rectTransform.anchoredPosition = bubbles[i].rectTransform.anchoredPosition = new Vector2(x, rise);
            }
        }

        int Level => Mathf.RoundToInt(get() * Steps);

        public override bool Change(int step)
        {
            Set(Mathf.Clamp(Level + step, 0, Steps));
            return true;
        }

        void Set(int level)
        {
            if (level == Level) return;
            set(level / (float)Steps);
            heard?.Invoke();
        }

        public override void Drag(Vector2 place)
        {
            if (place.x > ValueAt - Spacing * 0.6f) Set(Mathf.Clamp(Mathf.CeilToInt((place.x - ValueAt) / Spacing), 0, Steps));
        }

        public override void Release(Vector2 place) { }

        protected override void Draw(float warmth, float deltaTime)
        {
            base.Draw(warmth, deltaTime);
            for (int i = 0; i < Steps; i++)
            {
                bool isFull = i < Level;
                Color full = Color.Lerp(Fade(Hud.Chalk, 0.9f), Hud.Gold, warmth);
                water[i].color = Color.Lerp(water[i].color, isFull ? full : Fade(full, 0f), deltaTime * 16f);
                bubbles[i].color = Fade(full, isFull ? 1f : 0.4f);
                float grown = isFull ? sizes[i] : sizes[i] * 0.4f;
                water[i].rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(water[i].rectTransform.sizeDelta.x, grown, Mathf.Clamp01(deltaTime * 18f));
            }
        }
    }

    /// <summary>One of a few things, with an arrow on both sides.</summary>
    public sealed class ChoiceItem : SettingItem
    {
        readonly Lettering value, less, more;
        readonly Func<string> get;
        readonly Action<int> change;
        readonly float width;
        float pop, side;

        public ChoiceItem(Transform page, Vector2 place, string text, float size, float valueAt, float width, Func<string> get, Action<int> change)
            : base(page, place, text, size, valueAt, valueAt + width + 20f)
        {
            this.get = get;
            this.change = change;
            this.width = width;
            less = AddText("<", size, ValueAt + 6f);
            value = AddText(get(), size, ValueAt + width * 0.5f, TextAnchor.MiddleCenter);
            more = AddText(">", size, ValueAt + width - size * 0.4f - 6f);
        }

        public override void Press() => Change(1);

        public override bool Change(int step)
        {
            change(step);
            side = step;
            pop = 1f;
            Sounds.Play("tick", 0.5f, 1.1f);
            return true;
        }

        public override void Release(Vector2 place)
        {
            if (place.x > ValueAt - 30f) Change(place.x < ValueAt + width * 0.5f ? -1 : 1);
        }

        protected override void Draw(float warmth, float deltaTime)
        {
            base.Draw(warmth, deltaTime);
            pop = Mathf.MoveTowards(pop, 0f, deltaTime * 5f);
            value.Text = get();
            value.color = Color.Lerp(Hud.Chalk, Hud.Gold, warmth);
            value.rectTransform.anchoredPosition = new Vector2(ValueAt + width * 0.5f + side * pop * 12f, 0f);
            less.color = more.color = Fade(value.color, 0.45f + 0.55f * warmth);
        }
    }
}
