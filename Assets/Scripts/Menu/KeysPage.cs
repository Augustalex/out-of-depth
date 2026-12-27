using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>The keyboard and the mouse. Everything can be on two keys.</summary>
    public sealed class KeysPage : ControlsPage
    {
        const float RowHeight = 56f, TextSize = 22f, KeysAt = 372f, KeySpacing = 156f, HeadSize = 26f;
        const float LeftColumn = -752f, RightColumn = 92f, Top = 356f;

        float x, y;
        KeyItem heard;

        protected override InputKind Kind => InputKind.Keyboard;
        protected override float NeededHeight => 1040f;
        protected override float NeededWidth => 1720f;

        protected override void Build()
        {
            AddTabs(new Vector2(0f, 460f), 30f);
            Begin(LeftColumn, "swimming");
            foreach (string act in new[] { "up", "left", "down", "right", "sprint", "dash", "dodge" }) AddRow(act);
            Skip();
            AddHead("looking");
            foreach (string act in new[] { "map", "zoom in", "zoom out", "pause" }) AddRow(act);
            Begin(RightColumn, "teeth and weapons");
            foreach (string act in new[] { "mouth", "spit", "browse", "browse back" }) AddRow(act);
            AddWeapons();
            Skip();
            AddHead("friends");
            foreach (string act in new[] { "shine", "stay", "ram", "happy" }) AddRow(act);

            float bottom = -Size.y * 0.5f + 62f;
            Add(new WordItem(Page, new Vector2(LeftColumn, bottom), "back", 26f, Menu.Back)).HidesBulb();
            AddReset(new Vector2(RightColumn + KeysAt + KeySpacing * 1.5f + 40f, bottom), 26f);
            AddNews(new Vector2(-100f, bottom), 21f);
            Explain("");
        }

        protected override void Reset()
        {
            Bindings.ResetKeys();
            Tell("everything is where it was");
        }

        void Begin(float column, string head)
        {
            x = column;
            y = Top;
            AddHead(head);
        }

        void AddHead(string text)
        {
            AddText(text, HeadSize, Hud.Coral, new Vector2(x, y));
            y -= RowHeight + 6f;
        }

        void Skip() => y -= 26f;

        void AddRow(string act)
        {
            AddText(Bindings.Title(act), TextSize, Hud.Chalk, new Vector2(x, y));
            bool isMenu = act == "pause";
            for (int slot = 0; slot < Bindings.KeySlots; slot++)
            {
                // Nobody should be able to lose the way to this menu.
                bool isFixed = isMenu && slot == 0;
                int real = isMenu ? 0 : slot;
                AddKey(new Vector2(x + KeysAt + slot * KeySpacing, y), act, real, isFixed ? "<Keyboard>/escape" : null);
            }
            y -= RowHeight;
        }

        /// <summary>All five in one row.</summary>
        void AddWeapons()
        {
            AddText("take weapon", TextSize, Hud.Chalk, new Vector2(x, y));
            for (int i = 1; i <= 5; i++) AddKey(new Vector2(x + KeysAt - 28f + (i - 1) * 66f, y), $"weapon {i}", 0, null);
            y -= RowHeight;
        }

        void AddKey(Vector2 middle, string act, int slot, string always) => Add(new KeyItem(Page, middle, act, slot, always, Ask));

        void Ask(KeyItem item)
        {
            heard = item;
            item.IsAsking = IsListening = true;
            Sounds.Play("tick", 0.6f);
            Explain($"press a key for: {Bindings.Title(item.Act)}.    esc: never mind.    backspace: none");
        }

        protected override bool Listen(MenuInput input)
        {
            string path = Pressed(out bool isOver);
            if (path == null && !isOver) return true;
            heard.IsAsking = IsListening = false;
            Explain("");
            if (isOver) Sounds.Play("tick", 0.4f, 0.8f);
            else Bind(heard, path);
            return true;
        }

        void Bind(KeyItem item, string path)
        {
            Bindings.Act robbed = Bindings.SetKey(item.Act, item.Slot, path);
            item.Celebrate();
            Sounds.Play("bubble", 0.7f, 1.2f);
            string title = Bindings.Title(item.Act);
            if (path == "") Tell(Bindings.Key(item.Act) == "" ? $"nothing does this now: {title}" : $"one key less for: {title}");
            else if (robbed == null) Tell($"{KeyNames.Of(path)}: {title}");
            else if (Bindings.Key(robbed.Name) == "") Tell($"{KeyNames.Of(path)}: {title}.   no key is left for: {robbed.Title}");
            else Tell($"{KeyNames.Of(path)}: {title}.   {KeyNames.Of(Bindings.Key(robbed.Name))}: {robbed.Title}");
        }

        /// <returns>What was pressed right now. An empty text takes a key away.</returns>
        static string Pressed(out bool isOver)
        {
            isOver = Gamepad.current is { buttonEast: { wasPressedThisFrame: true } } or { startButton: { wasPressedThisFrame: true } };
            if (Mouse.current is { } mouse)
                foreach ((ButtonControl button, string name) in new[]
                         {
                             (mouse.leftButton, "leftButton"), (mouse.rightButton, "rightButton"), (mouse.middleButton, "middleButton"),
                             (mouse.forwardButton, "forwardButton"), (mouse.backButton, "backButton"),
                         })
                    if (button.wasPressedThisFrame) return "<Mouse>/" + name;
            if (Keyboard.current is not { } keys) return null;
            foreach (KeyControl key in keys.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                switch (key.keyCode)
                {
                    case Key.Escape:
                        isOver = true;
                        return null;
                    case Key.Backspace or Key.Delete:
                        return "";
                    // The system keeps these for itself.
                    case Key.LeftMeta or Key.RightMeta or Key.ContextMenu or Key.PrintScreen:
                        continue;
                    default:
                        return "<Keyboard>/" + key.name;
                }
            }
            return null;
        }
    }

    /// <summary>A key, or a mouse with one of its buttons painted.</summary>
    public sealed class KeyItem : MenuEntry
    {
        const float Height = 48f;
        static readonly Color Ink = new(0.13f, 0.2f, 0.23f);

        readonly Image glow, cap, empty, mouse;
        readonly Lettering words;
        readonly string always;
        readonly Action<KeyItem> ask;
        string shown;
        float joy;

        public override bool CanBePicked => always == null;
        public override bool WantsBulb => false;
        public string Act { get; }
        public int Slot { get; }
        /// <summary>Waits for a new key.</summary>
        public bool IsAsking { get; set; }

        /// <param name="always">A key that can't be changed, or null.</param>
        public KeyItem(Transform page, Vector2 middle, string act, int slot, string always, Action<KeyItem> ask) : base(page, middle, new Vector2(60f, 54f))
        {
            Act = act;
            Slot = slot;
            this.always = always;
            this.ask = ask;
            Area.pivot = Centre;
            glow = AddStretched("glow", new Vector2(64f, 64f), false);
            empty = AddStretched("frame", new Vector2(-6f, -8f), true);
            cap = AddStretched("key_cap", new Vector2(-4f, -2f), true);
            mouse = Hud.AddImage(Area, "mouse", Centre, Vector2.zero, 48f, Color.white);
            words = Lettering.Create(Area, "", 18f, Ink);
            words.rectTransform.sizeDelta = Vector2.zero;
            words.Weight = 0.16f;
        }

        Image AddStretched(string picture, Vector2 margin, bool isSliced)
        {
            Image made = Hud.AddImage(Area, picture, Centre, Vector2.zero, 1f, Color.white);
            made.preserveAspect = false;
            MapView.Stretch(made.rectTransform);
            made.rectTransform.sizeDelta = margin;
            if (!isSliced) return made;
            made.type = Image.Type.Sliced;
            made.pixelsPerUnitMultiplier = 1.5f;
            return made;
        }

        public override void Press() => ask(this);

        /// <summary>It has just got a new key.</summary>
        public void Celebrate() => joy = 1f;

        protected override void Draw(float warmth, float deltaTime)
        {
            joy = Mathf.MoveTowards(joy, 0f, deltaTime * 2.6f);
            string path = always ?? Bindings.Key(Act, Slot);
            if (shown != path) Dress(shown = path);
            bool isMouse = mouse.enabled;
            float pulse = IsAsking ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
            empty.enabled = path == "" || IsAsking;
            empty.color = IsAsking ? Color.Lerp(Hud.Chalk, Hud.Gold, pulse) : Color.Lerp(Fade(Hud.Chalk, 0.22f), Hud.Gold, warmth);
            cap.enabled = path != "" && !isMouse && !IsAsking;
            words.enabled = !isMouse && !IsAsking;
            mouse.enabled = isMouse;
            mouse.color = new Color(1f, 1f, 1f, IsAsking ? 0f : 1f);
            cap.color = always != null ? new Color(0.72f, 0.72f, 0.72f) : Color.Lerp(Color.white, new Color(1f, 0.88f, 0.62f), Mathf.Max(warmth, joy));
            words.color = path == "" ? Fade(Color.Lerp(Hud.Chalk, Hud.Gold, warmth), 0.35f + 0.65f * warmth) : Ink;
            glow.color = Fade(Hud.Gold, Mathf.Max(0.4f * warmth, joy, 0.6f * pulse));
            Area.localScale = Vector3.one * (1f + 0.08f * warmth + 0.22f * joy * joy);
        }

        void Dress(string path)
        {
            bool isMouse = KeyNames.IsMouse(path);
            mouse.enabled = isMouse;
            if (isMouse) mouse.sprite = GameContent.Get<Sprite>(path[(path.IndexOf('/') + 1)..] switch
            {
                "leftButton" => "mouse_left", "rightButton" => "mouse_right", "middleButton" => "mouse_middle", _ => "mouse",
            });
            words.Text = path == "" ? "+" : KeyNames.Of(path);
            words.rectTransform.anchoredPosition = new Vector2(0f, path == "" ? 0f : 3f);
            Area.sizeDelta = new Vector2(isMouse ? 60f : Mathf.Max(56f, words.MeasureWidth() + 34f), Height + 6f);
        }
    }
}
