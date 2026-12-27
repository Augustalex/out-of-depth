using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>A gamepad with what each button does written beside it. Two buttons trade places when one is changed.</summary>
    public sealed class PadPage : ControlsPage
    {
        const float RowHeight = 72f, Top = 288f, Edge = 372f;
        /// <summary>From the picture in Tools/menu_art.py to the page.</summary>
        const float Scale = 0.72f;
        static readonly Vector2 PictureSize = new(900f, 560f), PadPlace = new(0f, 24f);
        static readonly Color Ink = new(0.13f, 0.2f, 0.23f);

        /// <summary>From the top down on both sides, with the place of each in the picture. Those with a name do the same for everyone.</summary>
        static readonly (string control, float x, float y)[] left =
        {
            ("leftTrigger", 198f, 36f), ("leftShoulder", 206f, 82f), ("select", 398f, 196f), ("left stick", 226f, 208f), ("leftStickPress", 226f, 208f),
            ("dpad/up", 330f, 280f), ("dpad/left", 292f, 318f), ("dpad/right", 368f, 318f), ("dpad/down", 330f, 356f),
        };
        static readonly (string control, float x, float y)[] right =
        {
            ("rightTrigger", 702f, 36f), ("rightShoulder", 694f, 82f), ("start", 502f, 196f), ("buttonNorth", 674f, 162f), ("buttonWest", 628f, 208f),
            ("buttonEast", 720f, 208f), ("buttonSouth", 674f, 254f), ("right stick", 570f, 318f), ("rightStickPress", 570f, 318f),
        };

        Image spot, line;
        PadItem heard;

        protected override InputKind Kind => InputKind.Gamepad;
        protected override float NeededHeight => 900f;
        protected override float NeededWidth => 1700f;

        static Vector2 OnPage(float x, float y) => PadPlace + new Vector2(x - PictureSize.x * 0.5f, PictureSize.y * 0.5f - y) * Scale;

        protected override void Build()
        {
            float head = Mathf.Min(Size.y * 0.5f - 66f, 460f);
            AddTabs(new Vector2(0f, head), 30f);
            Hud.AddImage(Page, "pad", Vector2.one * 0.5f, PadPlace, PictureSize * Scale, Color.white);
            Hud.AddImage(Page, "pad_cross", Vector2.one * 0.5f, OnPage(330f, 318f), 112f * Scale, Color.white);
            foreach ((string control, float x, float y) in left) Paint(control, OnPage(x, y));
            foreach ((string control, float x, float y) in right) Paint(control, OnPage(x, y));

            line = Hud.AddImage(Page, "dot", Vector2.one * 0.5f, Vector2.zero, 1f, Color.clear);
            line.sprite = null;
            line.preserveAspect = false;
            line.rectTransform.pivot = new Vector2(0f, 0.5f);
            spot = Hud.AddImage(Page, "slot", Vector2.one * 0.5f, Vector2.zero, 60f, Color.clear);
            for (int i = 0; i < left.Length; i++) AddItem(left[i], i, true);
            for (int i = 0; i < right.Length; i++) AddItem(right[i], i, false);
            Picked = null;
            foreach (MenuEntry item in Items)
                if (item is PadItem { CanBePicked: true }) { Picked = item; break; }

            float bottom = -Size.y * 0.5f + 58f;
            Add(new WordItem(Page, new Vector2(-820f, bottom), "back", 26f, Menu.Back)).HidesBulb();
            AddReset(new Vector2(820f, bottom), 26f);
            AddNews(new Vector2(-60f, bottom), 21f);
            Explain(Gamepad.current == null ? "connect a controller to change this" : "");
        }

        /// <summary>The buttons on the gamepad itself.</summary>
        void Paint(string control, Vector2 place)
        {
            var middle = Vector2.one * 0.5f;
            if (control.EndsWith("stick"))
            {
                Hud.AddImage(Page, "dot", middle, place + Vector2.down * 5f, 98f * Scale, new Color(0.15f, 0.27f, 0.3f));
                Hud.AddImage(Page, "dot", middle, place, 94f * Scale, new Color(0.73f, 0.74f, 0.64f));
                Hud.AddImage(Page, "dot", middle, place, 58f * Scale, new Color(0.62f, 0.65f, 0.56f));
            }
            else if (control is "select" or "start")
            {
                Hud.AddImage(Page, "dot", middle, place, 26f * Scale, new Color(0.96f, 0.9f, 0.69f));
            }
            else if (control.StartsWith("button"))
            {
                Hud.AddImage(Page, "dot", middle, place + Vector2.down * 4f, 52f * Scale, new Color(0.15f, 0.27f, 0.3f));
                Hud.AddImage(Page, "dot", middle, place, 50f * Scale, control == "buttonEast" ? Hud.Coral : new Color(0.96f, 0.9f, 0.69f));
                AddText(KeyNames.Of("<Gamepad>/" + control), 15f, Ink, place, TextAnchor.MiddleCenter).Weight = 0.17f;
            }
        }

        void AddItem((string control, float x, float y) at, int row, bool isLeft)
        {
            Bindings.PadButton button = null;
            foreach (Bindings.PadButton one in Bindings.Pad)
                if (one.Path == "<Gamepad>/" + at.control) button = one;
            string always = at.control == "start" ? "menu" : null;
            Add(new PadItem(Page, new Vector2(isLeft ? -Edge : Edge, Top - row * RowHeight), isLeft, at.control, button, always, OnPage(at.x, at.y), Ask));
        }

        protected override void Reset()
        {
            Bindings.ResetPad();
            Tell("everything is where it was");
        }

        void Ask(PadItem item)
        {
            if (item.Button == null)
            {
                Bindings.SwapSticks();
                item.Celebrate();
                Sounds.Play("bubble", 0.7f, 1.2f);
                Tell("the sticks have traded places");
                return;
            }
            if (Gamepad.current == null)
            {
                Sounds.Play("refuse", 0.4f);
                Tell("connect a controller to change this");
                return;
            }
            heard = item;
            item.IsAsking = IsListening = true;
            Sounds.Play("tick", 0.6f);
            Explain($"press the button for: {Name(item.Button.Act)}.    {KeyNames.Of("<Gamepad>/start")}: never mind");
        }

        protected override bool Listen(MenuInput input)
        {
            Bindings.PadButton pressed = null;
            if (Gamepad.current is { } pad)
                foreach (Bindings.PadButton button in Bindings.Pad)
                    if (pad[button.Path[(button.Path.IndexOf('/') + 1)..]] is ButtonControl { wasPressedThisFrame: true }) pressed = button;
            bool isOver = Gamepad.current is null or { startButton: { wasPressedThisFrame: true } } || Keyboard.current is { escapeKey: { wasPressedThisFrame: true } };
            if (pressed == null && !isOver) return true;
            heard.IsAsking = IsListening = false;
            Explain("");
            if (pressed == null)
            {
                Sounds.Play("tick", 0.4f, 0.8f);
                return true;
            }
            string act = heard.Button.Act;
            Bindings.Swap(heard.Button, pressed);
            foreach (MenuEntry item in Items)
            {
                if (item is not PadItem one || one.Button != pressed && one != heard) continue;
                one.Celebrate();
                if (one.Button == pressed) Picked = one;
            }
            Sounds.Play("bubble", 0.7f, 1.2f);
            Tell($"{KeyNames.Of(pressed.Path)}: {Name(act)}" + (pressed == heard.Button ? "" : $".   {KeyNames.Of(heard.Button.Path)}: {Name(heard.Button.Act)}"));
            return true;
        }

        protected override void Draw(float deltaTime)
        {
            base.Draw(deltaTime);
            bool isOn = Picked is PadItem;
            Color gold = Hud.Gold;
            gold.a = Mathf.MoveTowards(spot.color.a, isOn ? 1f : 0f, deltaTime * 6f);
            spot.color = gold;
            line.color = new Color(gold.r, gold.g, gold.b, gold.a * 0.75f);
            if (!isOn) return;
            var item = (PadItem)Picked;
            float follow = 1f - Mathf.Exp(-deltaTime * 18f);
            Vector2 at = deltaTime <= 0f ? item.OnPad : Vector2.Lerp(spot.rectTransform.anchoredPosition, item.OnPad, follow);
            spot.rectTransform.anchoredPosition = at;
            spot.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5f));
            Vector2 way = at - item.LineFrom;
            line.rectTransform.anchoredPosition = item.LineFrom;
            line.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, way.magnitude - 30f), 3f);
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
        }
    }

    /// <summary>What one button does, with its sign on the side of the gamepad.</summary>
    public sealed class PadItem : MenuEntry
    {
        const float Width = 480f, SignAt = 40f;
        static readonly Color Ink = new(0.13f, 0.2f, 0.23f);

        readonly Image glow, plate;
        readonly Lettering sign, words;
        readonly string control, always;
        readonly bool isLeft;
        readonly Action<PadItem> ask;
        float joy;

        /// <summary>Null for the sticks, which can only trade places.</summary>
        public Bindings.PadButton Button { get; }
        public Vector2 OnPad { get; }
        public Vector2 LineFrom { get; }
        public bool IsAsking { get; set; }
        public override bool CanBePicked => always == null;
        public override bool WantsBulb => false;

        public PadItem(Transform page, Vector2 edge, bool isLeft, string control, Bindings.PadButton button, string always, Vector2 onPad, Action<PadItem> ask)
            : base(page, edge, new Vector2(Width, 64f))
        {
            this.isLeft = isLeft;
            this.control = control;
            this.always = always;
            this.ask = ask;
            Button = button;
            OnPad = onPad;
            Area.pivot = new Vector2(isLeft ? 1f : 0f, 0.5f);
            LineFrom = edge + new Vector2(isLeft ? 4f : -4f, 0f);
            float signX = isLeft ? Width - SignAt : SignAt;
            glow = AddImage("glow", signX, 150f, Color.clear);
            plate = AddImage("key_cap", signX, 1f, Color.white);
            plate.preserveAspect = false;
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 1.5f;
            sign = AddText("", 17f, signX, TextAnchor.MiddleCenter);
            sign.Weight = 0.17f;
            sign.rectTransform.anchoredPosition = new Vector2(signX, 3f);
            words = AddText("", 22f, signX + (isLeft ? -52f : 52f), isLeft ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
        }

        public override void Press() => ask(this);
        public void Celebrate() => joy = 1f;

        string Title => always ?? (Button != null ? Button.Act == Bindings.Nothing ? "nothing" : Bindings.Title(Button.Act)
            : control == "left stick" == Bindings.AreSticksSwapped ? "aim" : "swim");

        protected override void Draw(float warmth, float deltaTime)
        {
            joy = Mathf.MoveTowards(joy, 0f, deltaTime * 2.6f);
            sign.Text = Button != null || always != null ? KeyNames.Of("<Gamepad>/" + control) : control == "left stick" ? "L" : "R";
            words.Text = IsAsking ? "..." : Title;
            bool isIdle = Button is { Act: Bindings.Nothing };
            float pulse = IsAsking ? 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f) : 0f;
            words.color = Color.Lerp(Fade(Hud.Chalk, always != null || isIdle ? 0.45f : 0.92f), Hud.Gold, Mathf.Max(warmth, joy));
            plate.color = always != null ? new Color(0.72f, 0.72f, 0.72f) : Color.Lerp(Color.white, new Color(1f, 0.88f, 0.62f), warmth);
            sign.color = Ink;
            float width = Mathf.Max(48f, sign.MeasureWidth() + 26f);
            // Those with long names grow away from the gamepad.
            float middle = isLeft ? Width - SignAt + 24f - width * 0.5f : SignAt - 24f + width * 0.5f;
            plate.rectTransform.sizeDelta = new Vector2(width, 48f);
            plate.rectTransform.anchoredPosition = new Vector2(middle, 0f);
            sign.rectTransform.anchoredPosition = new Vector2(middle, 3f);
            words.rectTransform.anchoredPosition = new Vector2(isLeft ? middle - width * 0.5f - 24f - 8f * warmth : middle + width * 0.5f + 24f + 8f * warmth, 0f);
            glow.color = Fade(Hud.Gold, Mathf.Max(0.35f * warmth, joy, 0.6f * pulse));
            plate.rectTransform.localScale = Vector3.one * (1f + 0.06f * warmth + 0.2f * joy * joy);
        }
    }
}
