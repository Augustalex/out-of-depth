using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>A skull that rises from where a follower died, or a heart for one of the family. At the edge of the view if it was further away.</summary>
    public sealed class Farewells
    {
        const float Lasts = 2.4f, Rise = 2.6f, Size = 74f;
        const float Margin = 90f;

        readonly List<(Vector2 place, float since, bool isFamily)> places = new();

        public void Add(Vector2 place, bool isFamily) => places.Add((place, Time.time, isFamily));

        /// <summary>Call every frame.</summary>
        public void Show(Hud hud, Vector2 view)
        {
            places.RemoveAll(one => Time.time - one.since > Lasts);
            foreach ((Vector2 place, float since, bool isFamily) in places)
            {
                float t = (Time.time - since) / Lasts;
                Vector2 risen = place + Vector2.up * (1f + Rise * (1f - (1f - t) * (1f - t)));
                Vector2 seen = hud.ToView(risen);
                var inside = new Vector2(Mathf.Clamp(seen.x, Margin, view.x - Margin), Mathf.Clamp(seen.y, Margin, view.y - Margin));
                float pop = 1f + 0.9f * Mathf.Exp(-t * 14f);
                Color colour = Hud.Coral;
                colour.a = Mathf.Clamp01((1f - t) * 2.5f);
                hud.Mark(isFamily ? "icon_heart" : "icon_skull", risen, (isFamily ? 1.4f : 1f) * Size * pop, colour, inside - seen);
            }
        }
    }
}
