using System.Collections.Generic;
using LightSnack.Colonies;
using LightSnack.Items;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace LightSnack
{
    /// <summary>
    /// Plays the game with thumbs. One steers, anywhere on its side of the screen. The other has the buttons, and the
    /// water itself: whatever is touched there is what it aims at. Buttons are only there when they are of use.
    /// </summary>
    [DefaultExecutionOrder(-60)] // Before the controls are read.
    public sealed class TouchControls : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        /// <summary>
        /// Unity draws a frame inside every touch in a browser, so that a keyboard can open. Its frames may no longer run there,
        /// and the first touch stopped the game. There is nothing to write here, so it does without the keyboard.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        static void AllowTouch() => WebGLInput.mobileKeyboardSupport = false;

#endif
        /// <summary>The side of the stick, as a part of the width.</summary>
        const float StickSide = 0.44f;
        /// <summary>A thumb that has moved this far from where it landed on a button is aiming.</summary>
        const float LeastAim = 34f;
        /// <summary>It keeps looking at a place for a moment after the finger has left it (seconds).</summary>
        const float PointerMemory = 0.8f;
        /// <summary>A second finger that lands so soon after the first belongs with it (seconds).</summary>
        const float PinchTime = 0.25f;
        const float PinchStep = 1.05f;
        const float SelfRange = 2.2f;
        static readonly Vector2 StickHome = new(236f, 214f);

        enum Role { Nothing, Stick, Button, Water, Pinch }

        sealed class Finger
        {
            public int Id;
            public Role Role;
            public TouchButton Button;
            /// <summary>In pixels, and on the canvas.</summary>
            public Vector2 Pixels, Start, Now;
            public float Since;
            public bool HasAimed, IsSeen;
        }

        readonly List<TouchButton> buttons = new();
        readonly List<Finger> fingers = new();
        PlayerInputManager manager;
        PlayerController player;
        PlayerMouth mouth;
        Stomach stomach;
        Orders orders;
        Canvas canvas;
        RectTransform safe;
        CanvasGroup group;
        TouchStick stick;
        TouchButton menuButton;
        /// <summary>Something to do for one frame.</summary>
        string tapped;
        Vector2 pointer;
        float pointerUntil;
        float pinched;
        bool isLaidOut;
        Vector2 laidOutFor;

        public static TouchControls Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        /// <summary>The menu button was touched in this frame.</summary>
        public bool WasMenuTouched { get; private set; }
        /// <summary>Set by the menu to see all buttons, and not to use them.</summary>
        public bool IsEditing { get; set; }
        /// <summary>The button that the menu has picked.</summary>
        public TouchLayout.Spot Picked { get; set; }

        public static TouchControls Create(PlayerInputManager manager)
        {
            Canvas canvas = ScreenFit.CreateCanvas("Touch", 8);
            var controls = canvas.gameObject.AddComponent<TouchControls>();
            controls.canvas = canvas;
            controls.manager = manager;
            controls.player = manager.GetComponent<PlayerController>();
            controls.mouth = manager.GetComponent<PlayerMouth>();
            controls.Build();
            return controls;
        }

        void Build()
        {
            Current = this;
            safe = (RectTransform)new GameObject("Safe Area", typeof(RectTransform)).transform;
            safe.SetParent(transform, false);
            group = safe.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            stick = new TouchStick(safe);
            foreach (TouchLayout.Spot spot in TouchLayout.Spots) buttons.Add(new TouchButton(safe, spot));
            menuButton = new TouchButton(transform, new TouchLayout.Spot { Name = "menu", Act = "pause", Place = new Vector2(70f, 70f), IsAtTop = true, Size = 92f });
            TouchLayout.Changed += LayOut;
        }

        void OnDestroy()
        {
            TouchLayout.Changed -= LayOut;
            if (Current == this) Current = null;
        }

        void OnDisable() => LetGo();

        /// <summary>Forgets every finger, without doing what lifting them would do.</summary>
        void LetGo()
        {
            if (fingers.Count == 0) return;
            fingers.Clear();
            stick.LetGo();
            tapped = null;
            foreach (TouchButton button in buttons) button.IsHeld = false;
        }

        // ---- Places ----

        void LayOut()
        {
            ScreenFit.Fill(safe);
            Canvas.ForceUpdateCanvases();
            foreach (TouchButton button in buttons)
            {
                button.Resize(button.Spot.Size * TouchLayout.Scale);
                button.Place = ToCanvas(button.Spot.Place * TouchLayout.Scale, button.Spot.IsAtTop);
            }
            menuButton.Resize(menuButton.Spot.Size);
            menuButton.Place = safe.offsetMin + ToCanvas(menuButton.Spot.Place, true) + new Vector2(safe.anchorMin.x, safe.anchorMin.y) * ((RectTransform)transform).rect.size;
            stick.Home = new Vector2(TouchLayout.IsLeftHanded ? safe.rect.width - StickHome.x : StickHome.x, StickHome.y);
            isLaidOut = true;
        }

        /// <summary>From the corner by the thumb. What is at the top stays on the right for everybody.</summary>
        Vector2 ToCanvas(Vector2 place, bool isAtTop) => new(
            TouchLayout.IsLeftHanded && !isAtTop ? place.x : safe.rect.width - place.x, isAtTop ? safe.rect.height - place.y : place.y);

        /// <summary>A place on the screen in pixels, from the lower left corner of the part that is always visible.</summary>
        public Vector2 FromPixels(Vector2 pixels)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, pixels, canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, out Vector2 local);
            return local - safe.rect.min;
        }

        // The HUD and the touch canvas have the same scale. Only the buttons inside safe
        // measure from the safe corner. The pause button measures from the screen corner.
        public bool CoversMark(Vector2 centre, float radius)
        {
            if (menuButton.Overlaps(centre, radius)) return true;
            centre -= safe.anchorMin * ((RectTransform)transform).rect.size;
            foreach (TouchButton button in buttons)
                if (button.Overlaps(centre, radius)) return true;
            return false;
        }

        TouchButton ButtonAt(Vector2 place)
        {
            TouchButton best = null;
            float bestReach = 1f;
            foreach (TouchButton button in buttons)
            {
                float reach = button.Reach(place);
                if (reach >= bestReach) continue;
                best = button;
                bestReach = reach;
            }
            return best;
        }

        // ---- For the menu ----

        /// <summary>The button at a place, or null.</summary>
        public TouchLayout.Spot SpotAt(Vector2 pixels) => ButtonAt(FromPixels(pixels))?.Spot;

        public void Drag(TouchLayout.Spot spot, Vector2 pixels)
        {
            float edge = spot.Size * TouchLayout.Scale * 0.5f;
            Vector2 at = FromPixels(pixels);
            at.x = Mathf.Clamp(at.x, edge, safe.rect.width - edge);
            at.y = Mathf.Clamp(at.y, edge, safe.rect.height - edge);
            bool isAtTop = at.y > safe.rect.height * 0.6f;
            var place = new Vector2(TouchLayout.IsLeftHanded && !isAtTop ? at.x : safe.rect.width - at.x, isAtTop ? safe.rect.height - at.y : at.y);
            TouchLayout.Move(spot, place / TouchLayout.Scale, isAtTop);
        }

        // ---- Every frame ----

        void Update()
        {
            WasMenuTouched = false;
            manager.Touch.Clear();
            bool isUsed = ScreenFit.HasTouch && (Controls.UsesTouch || IsEditing || HasFinger);
            canvas.enabled = isUsed;
            if (!isUsed)
            {
                LetGo();
                return;
            }
            if (!isLaidOut || laidOutFor != ((RectTransform)transform).rect.size)
            {
                laidOutFor = ((RectTransform)transform).rect.size;
                LayOut();
            }
            FindParts();
            if (!GameSpeed.IsPaused) ReadFingers();
            else LetGo();
            if (manager.IsInControl) Press(manager.Touch);
            Show();
        }

        static bool HasFinger => Touchscreen.current is { } screen && screen.press.isPressed;

        /// <summary>The player gets them when the deep begins, which is after this was made.</summary>
        void FindParts()
        {
            if (stomach == null) stomach = manager.GetComponent<Stomach>();
            if (orders == null) orders = manager.GetComponent<Orders>();
        }

        void ReadFingers()
        {
            foreach (Finger finger in fingers) finger.IsSeen = false;
            if (Touchscreen.current is { } screen)
                foreach (TouchControl touch in screen.touches)
                {
                    if (!touch.press.isPressed && !touch.press.wasPressedThisFrame) continue;
                    int id = touch.touchId.ReadValue();
                    Vector2 pixels = touch.position.ReadValue();
                    Finger finger = fingers.Find(one => one.Id == id);
                    if (finger == null)
                    {
                        finger = new Finger { Id = id, Pixels = pixels, Start = FromPixels(pixels), Since = Time.unscaledTime };
                        finger.Now = finger.Start;
                        fingers.Add(finger);
                        Land(finger);
                    }
                    // One that is gone again before anyone saw it still counts for this frame.
                    finger.IsSeen = true;
                    finger.Pixels = pixels;
                    finger.Now = FromPixels(pixels);
                    if (finger.Role == Role.Stick) stick.Move(finger.Now);
                }
            for (int i = fingers.Count - 1; i >= 0; i--)
            {
                if (fingers[i].IsSeen) continue;
                Finger gone = fingers[i];
                fingers.RemoveAt(i);
                Lift(gone);
            }
        }

        static bool IsMap => MapView.Current is { IsMap: true };

        void Land(Finger finger)
        {
            Controls.InUse = InputKind.Touch;
            Vector2 onScreen = finger.Start + safe.offsetMin + safe.anchorMin * ((RectTransform)transform).rect.size;
            if (menuButton.Reach(onScreen) < 1f)
            {
                WasMenuTouched = true;
                return;
            }
            if (!manager.IsInControl) return;
            if (ButtonAt(finger.Start) is { } button)
            {
                finger.Role = Role.Button;
                finger.Button = button;
                button.IsHeld = true;
                return;
            }
            if (Pinches(finger)) return;

            float part = finger.Start.x / safe.rect.width;
            bool isStickSide = TouchLayout.IsLeftHanded ? part > 1f - StickSide : part < StickSide;
            if (isStickSide && !fingers.Exists(one => one != finger && one.Role == Role.Stick))
            {
                finger.Role = Role.Stick;
                stick.Begin(finger.Start);
                return;
            }
            finger.Role = TouchWater(finger) ? Role.Nothing : Role.Water;
        }

        /// <summary>Two fingers in the water zoom.</summary>
        bool Pinches(Finger finger)
        {
            foreach (Finger other in fingers)
            {
                if (other == finger || other.Role is not (Role.Water or Role.Stick)) continue;
                if (other.Role == Role.Stick && (!IsMap || finger.Since - other.Since > PinchTime)) continue;
                if (other.Role == Role.Stick) stick.End();
                else manager.Touch.IsCancelled = true;
                other.Role = finger.Role = Role.Pinch;
                pinched = Vector2.Distance(other.Now, finger.Now);
                return true;
            }
            return false;
        }

        /// <summary>Things in the water that do something when they are touched.</summary>
        bool TouchWater(Finger finger)
        {
            Vector2 place = Camera.main.ScreenToWorldPoint(finger.Pixels);
            if (orders != null && orders.Rammable is { } boulder && Vector2.Distance(place, boulder.Place) < boulder.Radius + 1f)
            {
                tapped = "ram";
                return true;
            }
            if (Vector2.Distance(place, player.transform.position) > SelfRange) return false;
            tapped = TouchLayout.ActOf("self");
            return true;
        }

        void Lift(Finger finger)
        {
            switch (finger.Role)
            {
                case Role.Stick:
                    if (stick.End()) tapped = TouchLayout.ActOf("flick");
                    break;
                case Role.Button:
                    finger.Button.IsHeld = false;
                    // Back in the middle of the button after aiming: nothing should happen.
                    if (finger.HasAimed && !IsAiming(finger)) manager.Touch.IsCancelled = true;
                    break;
                case Role.Pinch:
                    foreach (Finger other in fingers)
                        if (other.Role == Role.Pinch) other.Role = Role.Nothing;
                    break;
            }
        }

        static bool IsAiming(Finger finger) => Vector2.Distance(finger.Start, finger.Now) > LeastAim;

        bool CanSpit => stomach != null && (stomach.Selected != null || mouth.IsLoaded);

        void Press(TouchPresses touch)
        {
            touch.Stick = stick.Direction;
            if (stick.IsFar) touch.Hold(TouchLayout.ActOf("push"));
            if (tapped != null) touch.Hold(tapped);
            tapped = null;

            foreach (Finger finger in fingers)
            {
                if (finger.Role == Role.Button)
                {
                    string act = finger.Button.Spot.Act;
                    touch.Hold(act);
                    if (act != "spit" && !(act == "mouth" && mouth.IsLoaded) || !IsAiming(finger)) continue;
                    finger.HasAimed = true;
                    touch.Aim = (finger.Now - finger.Start).normalized;
                }
                else if (finger.Role == Role.Water && !IsMap)
                {
                    string act = TouchLayout.ActOf("water");
                    if (act == "spit" && !CanSpit) continue;
                    touch.Hold(act);
                    pointer = finger.Pixels;
                    pointerUntil = Time.time + PointerMemory;
                }
            }
            if (Time.time < pointerUntil && touch.Aim == Vector2.zero) touch.Pointer = pointer;
            touch.Zoom = Pinch();
        }

        float Pinch()
        {
            Finger one = fingers.Find(finger => finger.Role == Role.Pinch), other = fingers.FindLast(finger => finger.Role == Role.Pinch);
            if (one == null || one == other || pinched <= 0f) return 0f;
            float ratio = Vector2.Distance(one.Now, other.Now) / pinched;
            if (ratio > PinchStep)
            {
                pinched *= PinchStep;
                return 1f;
            }
            if (ratio > 1f / PinchStep) return 0f;
            pinched /= PinchStep;
            return -1f;
        }

        // ---- What can be seen ----

        void Show()
        {
            float deltaTime = Time.unscaledDeltaTime;
            bool isPlaying = manager.IsInControl && !GameSpeed.IsPaused;
            group.alpha = Mathf.MoveTowards(group.alpha, isPlaying || IsEditing ? 1f : 0f, deltaTime * 5f);
            foreach (TouchButton button in buttons)
            {
                TouchButton.Look look = LookOf(button.Spot.Act);
                if (IsEditing) look.IsShown = look.IsReady = true;
                else if (IsMap && button.Spot.Act != "map") look.IsShown = false;
                button.IsMarked = IsEditing && button.Spot == Picked;
                button.Show(look, deltaTime, isPlaying && Hints.Teaching == button.Spot.Act);
            }
            stick.Show(deltaTime, isPlaying && Hints.Teaching == "move");
            var menu = new TouchButton.Look { Picture = isPlaying ? "icon_pause" : "icon_menu", IsShown = !GameSpeed.IsPaused, IsReady = true };
            menuButton.Show(menu, deltaTime, false);
        }

        TouchButton.Look LookOf(string act)
        {
            var look = new TouchButton.Look { IsShown = true, IsReady = true };
            Colony colony = Colony.Current;
            switch (act)
            {
                case "mouth":
                    look.Picture = mouth.IsLoaded ? "ui_fish_bone" : "icon_bite";
                    look.Scale = mouth.IsLoaded ? 1.35f : 1.12f;
                    break;
                case "shine":
                    look.Picture = "angler_bulb_off";
                    look.Filled = "angler_bulb";
                    look.Fill = colony != null ? colony.Light.Battery : 1f;
                    look.Scale = 1.3f;
                    look.IsReady = look.Fill > 0.02f;
                    break;
                case "spit":
                    look.IsReady = CanSpit;
                    look.Picture = stomach != null && stomach.Selected != null ? stomach.Selected.Picture : mouth.IsLoaded ? "ui_fish_bone" : "item_pebble";
                    look.Count = stomach != null && stomach.Selected != null ? stomach.Count(stomach.Selected) : 0;
                    look.Scale = 1.1f;
                    break;
                case "browse":
                    ItemKind next = stomach != null ? stomach.Following : null;
                    look.IsShown = next != null;
                    look.Picture = next != null ? next.Picture : "icon_arrow";
                    look.Scale = 1.05f;
                    break;
                case "dodge":
                    look.Picture = "icon_dash";
                    look.IsReady = player.CanDodge;
                    look.Scale = 1.05f;
                    break;
                case "dash" or "sprint":
                    look.Picture = "icon_exit";
                    look.IsReady = player.CanDash;
                    break;
                case "stay":
                    look.Picture = "icon_anchor";
                    look.IsShown = colony != null && colony.Followers.Count > 0;
                    break;
                case "ram":
                    look.Picture = "icon_ram";
                    look.IsShown = look.IsUrgent = orders != null && orders.Rammable != null;
                    break;
                case "map":
                    look.Picture = "icon_map";
                    look.IsShown = MapView.Current != null;
                    break;
                default:
                    look.Picture = "icon_happy";
                    break;
            }
            return look;
        }
    }
}
