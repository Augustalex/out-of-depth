using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Appears where the thumb lands, wherever that is, and comes along when the thumb goes too far. Pushed far out it
    /// asks for more speed, and a flick is a dash.
    /// </summary>
    public sealed class TouchStick
    {
        const float Radius = 104f;
        /// <summary>From its middle, as parts of the radius: doesn't count, swims at its normal speed, asks for more speed, and moves the stick along.</summary>
        const float DeadZone = 0.14f, FullSpeed = 0.6f, Far = 1.42f, Leash = 1.75f;
        const float LongestFlick = 0.2f, LeastFlick = 0.65f;
        /// <summary>The direction of a flick is kept, so that the fish knows where to dash (seconds).</summary>
        const float FlickMemory = 0.12f;

        readonly CanvasGroup group;
        readonly RectTransform root;
        readonly Image ring, reach, knob, glow, finger;
        Vector2 middle, thumb, home;
        float startedAt, flickedUntil, strength;
        Vector2 flick;
        bool isHeld;

        public TouchStick(Transform parent)
        {
            root = (RectTransform)new GameObject("Stick", typeof(RectTransform)).transform;
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            group = root.gameObject.AddComponent<CanvasGroup>();
            var centre = Vector2.one * 0.5f;
            glow = Hud.AddImage(root, "glow", centre, Vector2.zero, 230f, Color.clear);
            reach = Hud.AddImage(root, "slot", centre, Vector2.zero, Radius * 2f * Far + 60f, Color.clear);
            ring = Hud.AddImage(root, "slot", centre, Vector2.zero, Radius * 2f, Hud.Chalk);
            knob = Hud.AddImage(root, "dot", centre, Vector2.zero, 92f, Hud.Chalk);
            finger = Hud.AddImage(root, "icon_finger", centre, Vector2.zero, 110f, Color.clear);
        }

        /// <summary>Whether the thumb has gone far enough to swim faster.</summary>
        public bool IsFar { get; private set; }
        /// <summary>Where it waits.</summary>
        public Vector2 Home { set => home = value; }

        /// <summary>At most 1 long.</summary>
        public Vector2 Direction
        {
            get
            {
                if (!isHeld) return Time.unscaledTime < flickedUntil ? flick : Vector2.zero;
                Vector2 way = (thumb - middle) / Radius;
                return way.magnitude < DeadZone ? Vector2.zero : way.normalized * Mathf.InverseLerp(DeadZone, FullSpeed, way.magnitude);
            }
        }

        public void Begin(Vector2 at)
        {
            isHeld = true;
            middle = thumb = at;
            startedAt = Time.unscaledTime;
        }

        public void Move(Vector2 at)
        {
            thumb = at;
            Vector2 way = thumb - middle;
            // A little easier to stay fast than to become it.
            IsFar = way.magnitude > Radius * (IsFar ? Far - 0.15f : Far);
            if (way.magnitude > Radius * Leash) middle = thumb - way.normalized * (Radius * Leash);
        }

        /// <returns>Whether it was a flick.</returns>
        public bool End()
        {
            Vector2 way = thumb - middle;
            bool isFlick = isHeld && Time.unscaledTime - startedAt < LongestFlick && way.magnitude > Radius * LeastFlick;
            if (isFlick)
            {
                flick = way.normalized;
                flickedUntil = Time.unscaledTime + FlickMemory;
            }
            isHeld = IsFar = false;
            return isFlick;
        }

        public void LetGo()
        {
            isHeld = IsFar = false;
            flickedUntil = 0f;
        }

        /// <param name="isTaught">Shows a finger that does it.</param>
        public void Show(float deltaTime, bool isTaught)
        {
            strength = Mathf.MoveTowards(strength, isHeld ? 1f : 0f, deltaTime * (isHeld ? 12f : 5f));
            if (!isHeld && strength <= 0f) middle = home;
            root.anchoredPosition = middle;
            group.alpha = Mathf.Lerp(0.34f, 1f, strength);
            Vector2 offset = isHeld ? Vector2.ClampMagnitude(thumb - middle, Radius * Leash) : Vector2.MoveTowards(knob.rectTransform.anchoredPosition, Vector2.zero, deltaTime * 900f);
            float time = Time.unscaledTime;
            bool isShown = isTaught && !isHeld && strength <= 0f;
            if (isShown)
            {
                offset = new Vector2(Mathf.Sin(time * 2.1f), 0.45f * Mathf.Sin(time * 1.3f)) * (Radius * 0.8f);
                group.alpha = 0.85f;
            }
            finger.color = new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, isShown ? 1f : 0f);
            finger.rectTransform.anchoredPosition = offset + new Vector2(10f, -46f);
            knob.rectTransform.anchoredPosition = offset;
            knob.color = IsFar ? Hud.Gold : new Color(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.85f);
            glow.rectTransform.anchoredPosition = offset;
            glow.color = new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, IsFar ? 0.45f : 0f);
            ring.color = new Color(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.8f);
            float near = isHeld ? Mathf.InverseLerp(Radius * 0.9f, Radius * Far, offset.magnitude) : 0f;
            reach.color = new Color(Hud.Gold.r, Hud.Gold.g, Hud.Gold.b, 0.55f * near);
        }
    }
}
