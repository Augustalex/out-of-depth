using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>One page of the menu. Places on it are measured from its middle.</summary>
    public abstract class MenuPage
    {
        const float SlideTime = 0.2f, Slide = 46f;

        readonly List<MenuEntry> items = new();
        CanvasGroup group;
        float shown;
        int direction;

        protected Menu Menu { get; private set; }
        protected RectTransform Page { get; private set; }
        /// <summary>The size of the page. It is as high as asked for, or as the screen.</summary>
        protected Vector2 Size { get; private set; }

        public IReadOnlyList<MenuEntry> Items => items;
        public MenuEntry Picked { get; set; }
        public int IndexOfPicked => items.IndexOf(Picked);

        /// <summary>How much of the water it hides, from 0 to 1.</summary>
        public virtual float Darkness => 0.45f;
        /// <summary>Whether it is written on dark water that comes in from the side.</summary>
        public virtual bool HasWash => true;
        /// <summary>How high it has to be at least. On lower screens everything on it gets smaller.</summary>
        protected virtual float NeededHeight => 0f;
        protected virtual float NeededWidth => 0f;

        public void Open(Menu menu, Transform parent, int from)
        {
            Menu = menu;
            direction = from;
            Page = (RectTransform)new GameObject(GetType().Name, typeof(RectTransform)).transform;
            Page.SetParent(parent, false);
            group = Page.gameObject.AddComponent<CanvasGroup>();
            Vector2 room = ((RectTransform)parent).rect.size;
            float scale = Mathf.Min(1f, NeededHeight > 0f ? room.y / NeededHeight : 1f, NeededWidth > 0f ? room.x / NeededWidth : 1f);
            Page.localScale = Vector3.one * scale;
            Page.sizeDelta = Size = room / scale;
            Build();
            Picked ??= items.Find(item => item.CanBePicked && !item.IsLastChoice);
            Move(0f);
        }

        protected abstract void Build();

        protected T Add<T>(T item) where T : MenuEntry
        {
            items.Add(item);
            return item;
        }

        /// <summary>Before anything else is done with what was pressed. Returns true if it needs nothing more to be done.</summary>
        public virtual bool Read(MenuInput input) => false;

        public virtual void Close() { }

        public void Move(float deltaTime)
        {
            shown = Mathf.MoveTowards(shown, 1f, deltaTime / SlideTime);
            float part = Mathf.SmoothStep(0f, 1f, shown);
            group.alpha = part;
            Page.anchoredPosition = new Vector2(direction * Slide * (1f - part), 0f);
            foreach (MenuEntry item in items) item.Show(item == Picked, deltaTime);
            Draw(deltaTime);
        }

        protected virtual void Draw(float deltaTime) { }

        public void Discard()
        {
            // Those that wait below another page are gone already.
            if (Page == null) return;
            Close();
            Object.Destroy(Page.gameObject);
            Page = null;
        }

        /// <summary>The closest thing in a direction from the one that is picked.</summary>
        public void Step(Vector2Int way)
        {
            if (Picked == null) return;
            if (way.x != 0 && Picked.Change(way.x)) return;
            MenuEntry best = Find(way, false) ?? (way.y != 0 ? Find(-way, true) : null);
            if (best == null) return;
            Picked = best;
            Sounds.Play("tick", 0.35f, 0.9f);
        }

        /// <param name="isLast">The furthest one instead, to go around from the top to the bottom.</param>
        MenuEntry Find(Vector2 way, bool isLast)
        {
            MenuEntry best = null;
            float least = float.MaxValue;
            foreach (MenuEntry item in items)
            {
                if (item == Picked || !item.CanBePicked) continue;
                Vector2 offset = item.Middle - Picked.Middle;
                float along = Vector2.Dot(offset, way), across = Mathf.Abs(offset.x * way.y) + Mathf.Abs(offset.y * way.x);
                // Things of different widths in the same column begin at the same place.
                if (way.y != 0f) across = Mathf.Min(across, Mathf.Abs(item.Area.anchoredPosition.x - Picked.Area.anchoredPosition.x));
                if (along < 6f || way.x != 0f && across > along) continue;
                float cost = (isLast ? -along : along) + across * 2.4f;
                if (item.IsLastChoice) cost += 1000f;
                if (cost >= least) continue;
                least = cost;
                best = item;
            }
            return best;
        }

        // ---- Building blocks ----

        protected static readonly Color Faint = new(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.55f);

        protected Lettering AddText(string text, float size, Color colour, Vector2 place, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            Lettering made = Lettering.Create(Page, text, size, colour, anchor);
            made.rectTransform.sizeDelta = Vector2.zero;
            made.rectTransform.anchoredPosition = place;
            return made;
        }

        /// <summary>The name of the page, with a wave under it.</summary>
        protected void AddTitle(string text, Vector2 place, float size = 50f)
        {
            Lettering title = AddText(text, size, Hud.Chalk, place);
            var wave = Wave.Create(Page, title.MeasureWidth(), new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.8f));
            wave.rectTransform.anchoredPosition = place + new Vector2(0f, -size * 1.02f);
        }
    }
}
