using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>The bulb of the fish, on a line from above. It swings over to whatever is picked.</summary>
    public sealed class MenuBulb
    {
        const float Pull = 150f, Drag = 17f, Size = 84f;
        /// <summary>From the middle of the picture up to where the line is tied.</summary>
        const float Neck = 38f;

        readonly RectTransform root, line;
        readonly Image bulb, glow;
        readonly CanvasGroup group;
        Vector2 place, speed;
        float swing, swingSpeed;
        bool isOut;

        public MenuBulb(Transform parent)
        {
            root = (RectTransform)new GameObject("Bulb", typeof(RectTransform)).transform;
            root.SetParent(parent, false);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            glow = Hud.AddImage(root, "glow", Vector2.one * 0.5f, Vector2.zero, 460f, Color.clear);
            Image thread = Hud.AddImage(root, "dot", Vector2.one * 0.5f, Vector2.zero, 1f, new Color(Hud.Chalk.r, Hud.Chalk.g, Hud.Chalk.b, 0.6f));
            thread.sprite = null;
            thread.preserveAspect = false;
            line = thread.rectTransform;
            line.pivot = new Vector2(0.5f, 0f);
            bulb = Hud.AddImage(root, "angler_bulb", Vector2.one * 0.5f, Vector2.zero, Size, Color.white);
        }

        /// <param name="target">Where to hang, or null to be pulled up out of sight.</param>
        /// <param name="top">The height of the upper edge.</param>
        public void Move(Vector2? target, float top, float deltaTime)
        {
            deltaTime = Mathf.Min(deltaTime, 0.04f);
            Vector2 wanted = target ?? new Vector2(place.x, top + 160f);
            if (target is { } first && !isOut)
            {
                isOut = true;
                place = new Vector2(first.x, top + 60f);
                speed = Vector2.zero;
            }
            speed += ((wanted - place) * Pull - speed * Drag) * deltaTime;
            place += speed * deltaTime;
            if (target == null && place.y > top + 100f) isOut = false;
            // Heavy, so it lags behind and swings back.
            swingSpeed += (-speed.y * 0.55f - speed.x * 0.9f - swing * 60f - swingSpeed * 5f) * deltaTime;
            swing += swingSpeed * deltaTime;
            float angle = Mathf.Clamp(swing, -34f, 34f) + Mathf.Sin(Time.unscaledTime * 1.6f) * 3f;

            group.alpha = Mathf.MoveTowards(group.alpha, target != null ? 1f : 0f, deltaTime * 6f);
            Quaternion turn = Quaternion.Euler(0f, 0f, angle);
            bulb.rectTransform.anchoredPosition = place;
            bulb.rectTransform.localRotation = turn * Quaternion.Euler(0f, 0f, 180f);
            glow.rectTransform.anchoredPosition = place;
            float flicker = Mathf.PerlinNoise1D(Time.unscaledTime * 5f) * 0.06f;
            glow.color = new Color(1f, 0.85f, 0.5f, 0.3f + flicker);
            Vector2 neck = place + (Vector2)(turn * Vector3.up) * Neck;
            var hook = new Vector2(place.x + Mathf.Sin(Time.unscaledTime * 0.7f) * 6f, top + 10f);
            Vector2 way = hook - neck;
            line.anchoredPosition = neck;
            line.sizeDelta = new Vector2(3f, Mathf.Max(0f, way.magnitude));
            line.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, way));
        }
    }
}
