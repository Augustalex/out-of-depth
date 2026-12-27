using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// The menu. Time stands still while it is open. It opens over everything, by itself too when the player is called
    /// away or a gamepad runs out of power.
    /// </summary>
    [DefaultExecutionOrder(-55)] // After the touch buttons, and before anything that waits for a key.
    public sealed class Menu : MonoBehaviour
    {
        const float FadeTime = 0.22f;
        static readonly Color Water = new(0.02f, 0.06f, 0.09f);

        readonly Stack<MenuPage> pages = new();
        readonly MenuInput input = new();
        DeepGame game;
        RectTransform area, safe;
        Image tint, wash;
        CanvasGroup group;
        MenuBulb bulb;
        Lettering corner;
        MenuEntry pressed;
        bool isDragging;
        int closedAt = -10, fitsAt = -1;
        float shown;

        public static Menu Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        /// <summary>What is pressed now is not meant for the game.</summary>
        public static bool TakesInput => Current != null && (Current.IsOpen || Time.frameCount <= Current.closedAt + 1);

        public bool IsOpen => pages.Count > 0;
        public MenuPage Page => pages.Peek();
        public DeepGame Game => game;

        public static Menu Create(DeepGame game)
        {
            var menu = ScreenFit.CreateCanvas("Menu", 20).gameObject.AddComponent<Menu>();
            menu.game = game;
            menu.Build();
            return menu;
        }

        void Build()
        {
            Current = this;
            area = (RectTransform)transform;
            corner = Hud.AddText(transform, 22f, Hud.Chalk, Vector2.one, new Vector2(-64f, -58f));
            corner.Anchor = TextAnchor.MiddleRight;
            corner.rectTransform.sizeDelta = Vector2.zero;
            var root = new GameObject("Pages", typeof(RectTransform));
            root.transform.SetParent(transform, false);
            MapView.Stretch((RectTransform)root.transform);
            group = root.AddComponent<CanvasGroup>();
            tint = Hud.AddImage(root.transform, "dot", Vector2.zero, Vector2.zero, 1f, Color.clear);
            tint.sprite = null;
            MapView.Stretch(tint.rectTransform);
            wash = Hud.AddImage(root.transform, "wash", Vector2.zero, Vector2.zero, 1f, Color.white);
            wash.preserveAspect = false;
            wash.rectTransform.anchorMin = Vector2.zero;
            wash.rectTransform.anchorMax = new Vector2(1.06f, 1f);
            wash.rectTransform.sizeDelta = Vector2.zero;
            safe = (RectTransform)new GameObject("Safe Area", typeof(RectTransform)).transform;
            safe.SetParent(root.transform, false);
            bulb = new MenuBulb(root.transform);
            InputSystem.onDeviceChange += OnDeviceChange;
        }

        void OnDestroy()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            if (Current == this) Current = null;
        }

        // ---- When it opens by itself ----

        void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && !Application.isBatchMode) Interrupt();
        }

        void OnApplicationPause(bool isPaused)
        {
            if (isPaused) Interrupt();
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad && change is InputDeviceChange.Disconnected or InputDeviceChange.Removed && Controls.UsesGamepad) Interrupt();
        }

        void Interrupt()
        {
            if (!IsOpen && game != null && game.IsPlaying) Open();
        }

        // ---- Pages ----

        public void Open()
        {
            GameSpeed.IsPaused = true;
            Sounds.Play("map", 0.4f, 1.15f);
            // The size may have changed since it was last open.
            ScreenFit.Fill(safe);
            Canvas.ForceUpdateCanvases();
            Go(new PausePage());
        }

        public void Go(MenuPage page) => Go(page, 1);

        void Go(MenuPage page, int from)
        {
            if (IsOpen) Page.Discard();
            pages.Push(page);
            page.Open(this, safe, from);
            pressed = null;
        }

        /// <summary>Shows a page in place of this one.</summary>
        public void Replace(MenuPage page, int from)
        {
            pages.Pop().Discard();
            pages.Push(page);
            page.Open(this, safe, from);
            pressed = null;
        }

        public void Back()
        {
            Sounds.Play("tick", 0.5f, 0.75f);
            MenuPage left = pages.Pop();
            left.Discard();
            if (!IsOpen)
            {
                Leave();
                return;
            }
            MakeAnew(-1);
        }

        /// <summary>Makes the page again with the same thing picked, so that it shows what has changed.</summary>
        void MakeAnew(int from)
        {
            MenuPage page = pages.Pop();
            int picked = page.IndexOfPicked;
            page.Discard();
            var again = (MenuPage)System.Activator.CreateInstance(page.GetType());
            pages.Push(again);
            again.Open(this, safe, from);
            if (picked >= 0 && picked < again.Items.Count) again.Picked = again.Items[picked];
            pressed = null;
        }

        /// <summary>Fits the page to the screen again, once everything on it has got its new size.</summary>
        public void FitAgain() => fitsAt = Time.frameCount + 2;

        public void Close()
        {
            while (IsOpen) pages.Pop().Discard();
            Leave();
        }

        void Leave()
        {
            closedAt = Time.frameCount;
            GameSpeed.IsPaused = false;
            PlayerPrefs.Save();
        }

        // ---- Every frame ----

        void Update()
        {
            input.Read();
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (!IsOpen) WaitToOpen();
            else Use();
            if (IsOpen && Time.frameCount == fitsAt) MakeAnew(0);

            shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, deltaTime / FadeTime);
            group.alpha = shown;
            if (!IsOpen)
            {
                bulb.Move(null, area.rect.height * 0.5f, deltaTime);
                return;
            }
            Page.Move(deltaTime);
            tint.color = new Color(Water.r, Water.g, Water.b, Mathf.MoveTowards(tint.color.a, Page.Darkness, deltaTime * 4f));
            float washed = Mathf.MoveTowards(wash.color.a, Page.HasWash ? 1f : 0f, deltaTime * 5f);
            wash.color = new Color(1f, 1f, 1f, washed);
            wash.rectTransform.anchoredPosition = new Vector2(-area.rect.width * 0.25f * Mathf.Pow(1f - Mathf.Min(shown, washed), 2f), 0f);
            bulb.Move(BulbPlace(), area.rect.height * 0.5f, deltaTime);
        }

        Vector2? BulbPlace()
        {
            if (Page.Picked is not { WantsBulb: true } picked) return null;
            Vector3 corner = picked.Area.TransformPoint(new Vector3(picked.Area.rect.xMin, picked.Area.rect.center.y));
            return (Vector2)area.InverseTransformPoint(corner) + new Vector2(-62f, 6f);
        }

        void WaitToOpen()
        {
            bool isOnTitle = game.IsOnTitle;
            corner.enabled = isOnTitle && !Controls.UsesTouch;
            if (corner.enabled) corner.Text = Controls.UsesGamepad ? $"{KeyNames.Of("<Gamepad>/start")}: settings" : "esc: settings";
            bool isCornerPressed = corner.enabled && input.WasPointerPressed && input.Pointer is { } at && IsInCorner(at);
            bool isTouched = TouchControls.Current != null && TouchControls.Current.WasMenuTouched;
            if (game.CanPause && (input.IsMenu || isCornerPressed || isTouched)) Open();
        }

        bool IsInCorner(Vector2 pixels)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, pixels, View, out Vector2 place);
            return place.x > area.rect.xMax - 340f && place.y > area.rect.yMax - 120f;
        }

        Camera View => GetComponent<Canvas>() is { renderMode: not RenderMode.ScreenSpaceOverlay } canvas ? canvas.worldCamera : null;

        void Use()
        {
            MenuPage page = Page;
            if (page.Read(input)) return;
            if (UsePointer(page)) return;
            if (input.IsBack || input.IsMenu)
            {
                // The button that opened it closes all of it, but escape goes back one page at a time.
                if (input.IsMenu && !input.IsBack) Close();
                else Back();
            }
            else if (input.IsConfirmed)
            {
                page.Picked?.Press();
            }
            else if (input.Step != Vector2Int.zero)
            {
                page.Step(input.Step);
            }
        }

        /// <returns>Whether something was pressed, which may have led to another page.</returns>
        bool UsePointer(MenuPage page)
        {
            if (input.Pointer is not { } pixels) return false;
            MenuEntry under = ItemAt(page, pixels);
            if (under != null && (input.HasPointerMoved || input.WasPointerPressed) && !isDragging) page.Picked = under;
            if (input.WasPointerPressed)
            {
                pressed = under;
                isDragging = under != null;
            }
            if (pressed != null && (input.IsPointerDown || input.WasPointerPressed)) pressed.Drag(PlaceOn(pressed, pixels));
            if (!input.WasPointerReleased) return false;
            isDragging = false;
            MenuEntry released = pressed;
            pressed = null;
            if (released == null || released != under) return false;
            released.Release(PlaceOn(released, pixels));
            return true;
        }

        MenuEntry ItemAt(MenuPage page, Vector2 pixels)
        {
            foreach (MenuEntry item in page.Items)
                if (item.CanBePicked && RectTransformUtility.RectangleContainsScreenPoint(item.Area, pixels, View)) return item;
            return null;
        }

        /// <summary>From the lower left corner of an item.</summary>
        Vector2 PlaceOn(MenuEntry item, Vector2 pixels)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(item.Area, pixels, View, out Vector2 place);
            return place - item.Area.rect.min;
        }
    }
}
