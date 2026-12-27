using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightSnack
{
    /// <summary>All controls of one kind of device, where each can be changed. There is a page for every kind, side by side.</summary>
    public abstract class ControlsPage : MenuPage
    {
        const float NewsLasts = 4.5f;

        WordItem reset;
        Lettering news, before, after;
        string standing = "";
        float newsUntil;

        public override float Darkness => 0.9f;
        public override bool HasWash => false;
        protected abstract InputKind Kind { get; }
        /// <summary>Waits for the player to press what it wants to use.</summary>
        protected bool IsListening { get; set; }

        /// <summary>The page for what the player holds in its hands.</summary>
        public static ControlsPage ForDevice() => Make(Controls.InUse);

        static ControlsPage Make(InputKind kind) => kind switch { InputKind.Gamepad => new PadPage(), InputKind.Touch => new TouchPage(), _ => new KeysPage() };

        static List<InputKind> Kinds()
        {
            var kinds = new List<InputKind>();
            if (!Application.isMobilePlatform || Keyboard.current != null) kinds.Add(InputKind.Keyboard);
            kinds.Add(InputKind.Gamepad);
            if (ScreenFit.HasTouch) kinds.Insert(Application.isMobilePlatform ? 0 : kinds.Count, InputKind.Touch);
            return kinds;
        }

        /// <summary>The names of the pages, in a row around the middle.</summary>
        protected void AddTabs(Vector2 middle, float size)
        {
            float width = 0f;
            List<InputKind> kinds = Kinds();
            var tabs = new List<TabItem>();
            foreach (InputKind kind in kinds)
            {
                string name = kind switch { InputKind.Gamepad => "controller", InputKind.Touch => "touch", _ => "keyboard" };
                TabItem tab = Add(new TabItem(Page, name, size, kind == Kind, () => Turn(kind)));
                tabs.Add(tab);
                width += tab.Area.sizeDelta.x;
            }
            float x = middle.x - width * 0.5f;
            foreach (TabItem tab in tabs)
            {
                tab.Area.anchoredPosition = new Vector2(x, middle.y);
                x += tab.Area.sizeDelta.x;
            }
            before = AddText("", size * 0.62f, Faint, middle - new Vector2(width * 0.5f + 8f, 0f), TextAnchor.MiddleRight);
            after = AddText("", size * 0.62f, Faint, middle + new Vector2(width * 0.5f + 8f, 0f));
        }

        /// <summary>What turns to the pages on both sides.</summary>
        void ShowTurns()
        {
            before.Text = Controls.UsesGamepad ? KeyNames.Of("<Gamepad>/leftShoulder") : "";
            after.Text = Controls.InUse switch
            {
                InputKind.Gamepad => KeyNames.Of("<Gamepad>/rightShoulder"), InputKind.Keyboard => KeyNames.Of("<Keyboard>/tab"), _ => "",
            };
        }

        void Turn(InputKind kind)
        {
            if (kind == Kind) return;
            Sounds.Play("map", 0.3f, 1.4f);
            Menu.Replace(Make(kind), kind > Kind ? 1 : -1);
        }

        /// <param name="end">Of the words, to the right.</param>
        protected void AddReset(Vector2 end, float size)
        {
            reset = Add(new WordItem(Page, end, "as it was at first", size, Reset)).HidesBulb();
            reset.Area.anchoredPosition = end - new Vector2(reset.Area.sizeDelta.x, 0f);
        }

        protected abstract void Reset();

        /// <summary>The line at the bottom, which says what to do.</summary>
        protected void AddNews(Vector2 place, float size) => news = AddText("", size, Hud.Chalk, place, TextAnchor.MiddleCenter);

        /// <param name="text">Shown whenever there is no news.</param>
        protected void Explain(string text) => standing = text;

        protected void Tell(string text)
        {
            news.Text = text;
            newsUntil = Time.unscaledTime + NewsLasts;
        }

        public sealed override bool Read(MenuInput input)
        {
            if (IsListening) return Listen(input);
            if (input.Turn != 0)
            {
                List<InputKind> kinds = Kinds();
                Turn(kinds[(kinds.IndexOf(Kind) + input.Turn + kinds.Count) % kinds.Count]);
                return true;
            }
            return Use(input);
        }

        /// <summary>Everything that is pressed comes here while it is listening. Returns true.</summary>
        protected virtual bool Listen(MenuInput input) => true;
        protected virtual bool Use(MenuInput input) => false;

        protected override void Draw(float deltaTime)
        {
            ShowTurns();
            // The question needs its place.
            reset.Area.gameObject.SetActive(!IsListening);
            bool isNew = Time.unscaledTime < newsUntil && !IsListening;
            if (!isNew) news.Text = standing;
            Color colour = isNew || IsListening ? Hud.Gold : Faint;
            if (IsListening) colour.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            news.color = colour;
        }

        protected static string Name(string act) => act == Bindings.Nothing ? "nothing" : Bindings.Title(act);
    }

    /// <summary>The name of a page, underlined when it is this one.</summary>
    public sealed class TabItem : MenuEntry
    {
        readonly Lettering words;
        readonly bool isHere;
        readonly Action act;

        public override bool CanBePicked => !isHere;
        public override bool WantsBulb => false;
        public override bool IsLastChoice => true;

        public TabItem(Transform page, string text, float size, bool isHere, Action act) : base(page, Vector2.zero, Vector2.one)
        {
            this.isHere = isHere;
            this.act = act;
            words = AddText(text, size, size);
            float width = words.MeasureWidth();
            Area.sizeDelta = new Vector2(width + size * 2f, size * 2.6f);
            if (!isHere) return;
            var wave = Wave.Create(Area, width, Hud.Gold);
            wave.rectTransform.anchorMin = wave.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            wave.rectTransform.anchoredPosition = new Vector2(size, -size * 1.05f);
        }

        public override void Press() => act();

        protected override void Draw(float warmth, float deltaTime) =>
            words.color = isHere ? Hud.Gold : Color.Lerp(Fade(Hud.Chalk, 0.5f), Hud.Gold, warmth);
    }
}
