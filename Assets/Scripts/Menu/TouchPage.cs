using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Shows the buttons of the touch screen right where they are. They can be dragged to other places, and a touch picks
    /// one to change what it does. The gestures are listed in the middle.
    /// </summary>
    public sealed class TouchPage : ControlsPage
    {
        const float TextSize = 21f, ValueAt = 304f, ValueWidth = 272f, NarrowWidth = 1450f;
        /// <summary>A finger that moves less than this only picks (pixels, as a part of the height of the screen).</summary>
        const float LeastDrag = 0.02f;
        static readonly string[] sizes = { "small", "normal", "big" };

        TouchControls touch;
        TouchLayout.Spot held;
        Vector2 landed;
        bool isDragging;
        ChoiceItem spotItem;
        float left, y, spacing;

        public override float Darkness => 0.85f;
        protected override InputKind Kind => InputKind.Touch;

        protected override void Build()
        {
            touch = TouchControls.Current;
            touch.IsEditing = true;
            Canvas canvas = touch.GetComponent<Canvas>();
            // Above the dark of the menu.
            canvas.sortingOrder += TouchOrder;
            touch.Picked ??= TouchLayout.Spots[0];

            // Between the thumbs where there is room for that, and above them on a tablet.
            bool isNarrow = Size.x < NarrowWidth;
            int rows = TouchLayout.Gestures.Count + 5;
            float middle = isNarrow ? 0f : TouchLayout.IsLeftHanded ? 104f : -104f;
            left = middle - (ValueAt + ValueWidth) * 0.5f;
            y = Size.y * 0.5f - 62f;
            AddTabs(new Vector2(middle, y), 27f);
            y -= 96f;
            spacing = isNarrow ? 52f : Mathf.Min(66f, (y + Size.y * 0.5f - 70f) / (rows - 1));

            AddNews(new Vector2(middle, Next().y), 19f);
            Explain("drag the buttons to where you want them");
            spotItem = AddChoice("this button", () => Name(touch.Picked.Act), step => TouchLayout.Change(touch.Picked, step));
            foreach (TouchLayout.Gesture gesture in TouchLayout.Gestures)
                AddChoice(gesture.Title, () => Name(gesture.Act) == Name("sprint") ? "sprint" : Name(gesture.Act), step => TouchLayout.Change(gesture, step));
            AddChoice("button size", () => sizes[TouchLayout.Size], step => TouchLayout.SetSize((TouchLayout.Size + step + 3) % 3));
            AddChoice("buttons on the", () => TouchLayout.IsLeftHanded ? "left" : "right", _ => ChangeHand());
            Vector2 last = Next();
            Add(new WordItem(Page, last, "back", TextSize + 2f, Menu.Back)).HidesBulb();
            AddReset(last + new Vector2(ValueAt + ValueWidth, 0f), TextSize + 2f);
            Picked = spotItem;
        }

        const int TouchOrder = 15;

        Vector2 Next()
        {
            var place = new Vector2(left, y);
            y -= spacing;
            return place;
        }

        ChoiceItem AddChoice(string text, System.Func<string> get, System.Action<int> change)
        {
            ChoiceItem item = Add(new ChoiceItem(Page, Next(), text, TextSize, ValueAt, ValueWidth, get, change));
            item.HidesBulb();
            return item;
        }

        void ChangeHand()
        {
            TouchLayout.SetLeftHanded(!TouchLayout.IsLeftHanded);
            // The buttons are where this page was.
            Menu.FitAgain();
        }

        protected override void Reset()
        {
            TouchLayout.Reset();
            Tell("everything is where it was");
            Menu.FitAgain();
        }

        public override void Close()
        {
            if (touch == null) return;
            touch.IsEditing = false;
            touch.GetComponent<Canvas>().sortingOrder -= TouchOrder;
        }

        protected override bool Use(MenuInput input)
        {
            if (input.Pointer is not { } pixels) return false;
            if (input.WasPointerPressed)
            {
                held = IsOnItem(pixels) ? null : touch.SpotAt(pixels);
                landed = pixels;
                isDragging = false;
                if (held != null)
                {
                    if (touch.Picked != held) Sounds.Play("tick", 0.5f);
                    touch.Picked = held;
                    Picked = spotItem;
                }
            }
            if (held == null) return false;
            isDragging |= (pixels - landed).magnitude > LeastDrag * Screen.height;
            if (isDragging) touch.Drag(held, pixels);
            if (!input.IsPointerDown)
            {
                if (isDragging) Sounds.Play("bubble", 0.5f, 1.1f);
                held = null;
            }
            return true;
        }

        bool IsOnItem(Vector2 pixels)
        {
            var canvas = Page.GetComponentInParent<Canvas>().rootCanvas;
            Camera view = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            foreach (MenuEntry item in Items)
                if (RectTransformUtility.RectangleContainsScreenPoint(item.Area, pixels, view)) return true;
            return false;
        }
    }
}
