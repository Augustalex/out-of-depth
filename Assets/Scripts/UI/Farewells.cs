using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>A skull that rises from where a follower died. At the edge of the view if it was further away.</summary>
    public sealed class Farewells
    {
        const float Lasts = 2.4f, Rise = 2.6f, Size = 74f;
        const float Margin = 90f;

        readonly List<(Vector2 place, float since)> places = new();

        public void Add(Vector2 place) => places.Add((place, Time.time));

        /// <summary>Call every frame.</summary>
        public void Show(Hud hud, Vector2 view)
        {
            places.RemoveAll(one => Time.time - one.since > Lasts);
            foreach ((Vector2 place, float since) in places)
            {
                float t = (Time.time - since) / Lasts;
                Vector2 risen = place + Vector2.up * (1f + Rise * (1f - (1f - t) * (1f - t)));
                Vector2 seen = hud.ToView(risen);
                var inside = new Vector2(Mathf.Clamp(seen.x, Margin, view.x - Margin), Mathf.Clamp(seen.y, Margin, view.y - Margin));
                float pop = 1f + 0.9f * Mathf.Exp(-t * 14f);
                Color colour = Hud.Coral;
                colour.a = Mathf.Clamp01((1f - t) * 2.5f);
                hud.Mark("icon_skull", risen, Size * pop, colour, inside - seen);
            }
        }
    }
}
