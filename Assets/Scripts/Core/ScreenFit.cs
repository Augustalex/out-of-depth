using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Makes everything on the screen big enough to read and to hit, also on a phone, and keeps it clear of round corners
    /// and cameras.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class ScreenFit : MonoBehaviour
    {
        /// <summary>The height of a screen that everything is drawn for.</summary>
        const float Height = 1080f, Width = 1920f;
        /// <summary>Phones are lower than this, and tablets than that (inches).</summary>
        const float PhoneHeight = 3.7f, TabletHeight = 7.5f;
        const float PhoneScale = 1.42f, TabletScale = 1.12f;

        /// <summary>For trying out a kind of screen on another one. Tests use it.</summary>
        public static (float inches, Vector4 insets)? Pretend { get; set; }

        CanvasScaler scaler;
        float scale;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Pretend = null;

        /// <summary>Whether fingers can be used at all.</summary>
        public static bool HasTouch => Application.isMobilePlatform || Touchscreen.current != null;

        static float Inches => Pretend?.inches ?? (Application.isMobilePlatform && Screen.dpi > 0f ? Mathf.Min(Screen.width, Screen.height) / Screen.dpi : 99f);

        public static bool IsPhone => Inches < PhoneHeight;
        /// <summary>A small screen is looked at from closer by, and shows less of the water.</summary>
        public static float ViewScale => IsPhone ? 0.86f : 1f;

        static float Scale => (Inches < PhoneHeight ? PhoneScale : Inches < TabletHeight ? TabletScale : 1f) * Settings.Scale;

        /// <summary>How much to keep clear at the left, the bottom, the right and the top, as parts of the screen.</summary>
        public static Vector4 Insets
        {
            get
            {
                if (Pretend is { } screen) return screen.insets;
                Rect safe = Screen.safeArea;
                if (Screen.width == 0 || safe.width <= 0f) return Vector4.zero;
                return new Vector4(safe.xMin / Screen.width, safe.yMin / Screen.height, 1f - safe.xMax / Screen.width, 1f - safe.yMax / Screen.height);
            }
        }

        /// <summary>Lets something fill the part of the screen that is always visible.</summary>
        public static void Fill(RectTransform area)
        {
            Vector4 insets = Insets;
            area.anchorMin = new Vector2(insets.x, insets.y);
            area.anchorMax = new Vector2(1f - insets.z, 1f - insets.w);
            area.offsetMin = area.offsetMax = Vector2.zero;
        }

        /// <summary>A canvas over the water.</summary>
        public static Canvas CreateCanvas(string name, int order)
        {
            var canvas = new GameObject(name, typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            canvas.gameObject.AddComponent<ScreenFit>();
            return canvas;
        }

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.matchWidthOrHeight = 1f;
            Update();
        }

        void Update()
        {
            if (Mathf.Approximately(scale, Scale)) return;
            scale = Scale;
            scaler.referenceResolution = new Vector2(Width, Height) / scale;
        }
    }
}
