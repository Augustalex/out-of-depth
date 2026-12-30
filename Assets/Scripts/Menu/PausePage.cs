using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The first page: go on, or go somewhere else.</summary>
    public sealed class PausePage : MenuPage
    {
        const float Left = 236f, Top = 128f;

        Lettering help;

        protected override void Build()
        {
            DeepGame game = Menu.Game;
            float left = -Size.x * 0.5f + Left, top = Size.y * 0.5f - Top;
            AddTitle(game.IsOnTitle ? "a light snack" : "paused", new Vector2(left, top), 54f);

            var words = new List<(string, Action)>
            {
                (game.IsOnTitle ? "back" : "swim on", Menu.Close),
                ("controls", () => Menu.Go(ControlsPage.ForDevice())),
                ("settings", () => Menu.Go(new SettingsPage())),
            };
            if (!game.IsOnTitle) words.Add(("start this level over", () => Menu.Go(new AskAgainPage())));
            if (game.IsOnTitle && game.Level > 0) words.Add(("start from the beginning", () => Menu.Go(new AskBeginningPage())));
            if (!game.IsOnTitle) words.Add(("leave to the title", () => Menu.Go(new AskLeavePage())));
            if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) words.Add(("quit the game", () => Menu.Go(new AskQuitPage())));

            float first = top - (Controls.UsesTouch ? 138f : 156f), room = first + Size.y * 0.5f - (Controls.UsesTouch ? 66f : 130f);
            float spacing = Mathf.Min(88f, room / (words.Count - 1));
            for (int i = 0; i < words.Count; i++)
                Add(new WordItem(Page, new Vector2(left, first - i * spacing), words[i].Item1, 33f, words[i].Item2));

            if (!game.IsOnTitle) AddText(game.LevelTitle, 22f, Faint, new Vector2(Size.x * 0.5f - 60f, -Size.y * 0.5f + 56f), TextAnchor.MiddleRight);
            help = AddText("", 18f, Faint, new Vector2(left, -Size.y * 0.5f + 56f));
        }

        protected override void Draw(float deltaTime) => help.Text = Controls.InUse switch
        {
            InputKind.Gamepad => $"{KeyNames.Of("<Gamepad>/buttonSouth")}: choose    {KeyNames.Of("<Gamepad>/buttonEast")}: back",
            InputKind.Keyboard => "arrows and enter, or the mouse",
            _ => "",
        };
    }

    /// <summary>Asks before something is lost.</summary>
    public abstract class AskPage : MenuPage
    {
        const float Left = 236f;

        protected abstract string Question { get; }
        protected abstract string Consequence { get; }
        protected abstract string Yes { get; }
        protected virtual string No => "no, go back";
        protected abstract void Do();

        protected override void Build()
        {
            float left = -Size.x * 0.5f + Left;
            AddTitle(Question, new Vector2(left, 190f), 44f);
            Lettering text = AddText("", 24f, Hud.Chalk, new Vector2(left, 62f));
            text.Text = text.Wrap(Consequence, 640f);
            MenuEntry no = Add(new WordItem(Page, new Vector2(left, -70f), No, 32f, Menu.Back));
            Add(new WordItem(Page, new Vector2(left, -160f), Yes, 32f, Do));
            Picked = no;
        }
    }

    public sealed class AskAgainPage : AskPage
    {
        protected override string Question => "start over?";
        protected override string Consequence => "you wake up where this level began, without the friends and the weapons that you found in it";
        protected override string Yes => "yes, this level again";
        protected override void Do() => Menu.Game.PlayLevelAgain();
    }

    public sealed class AskLeavePage : AskPage
    {
        protected override string Question => "leave?";
        protected override string Consequence => "the game remembers which level you are in, but not what you have done in it";
        protected override string Yes => "yes, to the title";
        protected override void Do() => Menu.Game.LeaveToTitle();
    }

    public sealed class AskBeginningPage : AskPage
    {
        protected override string Question => "from the beginning?";
        protected override string Consequence => "you start in the first level again, and your family is lost again";
        protected override string Yes => "yes, from the beginning";
        protected override void Do() => Menu.Game.StartFromBeginning();
    }

    public sealed class AskQuitPage : AskPage
    {
        protected override string Question => "quit?";
        protected override string Consequence => Menu.Game.IsOnTitle ? "the fish will wait for you"
            : "the game remembers which level you are in, but not what you have done in it";
        protected override string Yes => "yes, quit";
        protected override void Do() => Application.Quit();
    }
}
