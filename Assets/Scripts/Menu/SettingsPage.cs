using System;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Sound, how things look, hints, and whether play time is shared.</summary>
    public sealed class SettingsPage : MenuPage
    {
        const float Left = 236f, Top = 128f, ValueAt = 390f, TextSize = 27f, NoteSize = 18f, NoteWidth = 1000f;
        static readonly string[] sizes = { "small", "normal", "big" };

        float left, y, spacing;

        protected override void Build()
        {
            int rows = Application.isMobilePlatform ? 7 : 8;
            left = -Size.x * 0.5f + Left;
            y = Size.y * 0.5f - Top;
            AddTitle("settings", new Vector2(left, y), 50f);
            y -= 150f;
            Lettering note = AddText("", NoteSize, Faint, Vector2.zero, TextAnchor.UpperLeft);
            note.Text = note.Wrap(PlayTime.Note, Mathf.Min(NoteWidth, Size.x - Left - 60f));
            float noteHeight = note.Text.Split('\n').Length * NoteSize * 1.75f + 14f;
            spacing = Mathf.Min(82f, (y + Size.y * 0.5f - 60f - noteHeight) / (rows - 1));

            Add(new AmountItem(Page, Next(), "sound", TextSize, ValueAt, () => Settings.Sound, value => Settings.Sound = value, () => Sounds.Play("bubble", 0.8f)));
            Add(new AmountItem(Page, Next(), "music", TextSize, ValueAt, () => Settings.Music, value => Settings.Music = value));
            Add(new AmountItem(Page, Next(), "camera shake", TextSize, ValueAt, () => Settings.Shake, value => Settings.Shake = value, () => Sounds.Play("tick", 0.4f)));
            AddChoice("signs and texts", () => sizes[Settings.Size], ChangeSize);
            AddChoice("hints", () => Settings.HasHints ? "on" : "off", _ => Settings.HasHints = !Settings.HasHints);
            if (!Application.isMobilePlatform) AddChoice("full screen", () => Screen.fullScreen ? "on" : "off", _ => SwitchFullScreen());
            AddChoice(PlayTime.Title, () => PlayTime.On ? "on" : "off", _ => PlayTime.On = !PlayTime.On);
            // What is sent is told right below it
            note.rectTransform.anchoredPosition = new Vector2(left, y + spacing - TextSize * 1.3f);
            y -= noteHeight;
            Add(new WordItem(Page, Next(), "back", TextSize, Menu.Back));
        }

        Vector2 Next()
        {
            var place = new Vector2(left, y);
            y -= spacing;
            return place;
        }

        void AddChoice(string text, Func<string> get, Action<int> change) =>
            Add(new ChoiceItem(Page, Next(), text, TextSize, ValueAt, 300f, get, change));

        void ChangeSize(int step)
        {
            Settings.Size = (Settings.Size + step + sizes.Length) % sizes.Length;
            Menu.FitAgain();
        }

        static void SwitchFullScreen()
        {
            if (Screen.fullScreen) Screen.fullScreen = false;
            else Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
        }
    }
}
