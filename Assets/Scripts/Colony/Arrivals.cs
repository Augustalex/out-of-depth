using LightSnack.Levels;
using UnityEngine;

namespace LightSnack.Colonies
{
    /// <summary>Where new fish may turn up. Never where the player can see it: they swim in from outside the view.</summary>
    public static class Arrivals
    {
        /// <summary>How far outside the view, so that not even a fin is seen.</summary>
        const float Margin = 5f;
        const float Furthest = 60f;
        const float Room = 2f;
        const int Tries = 12;

        /// <summary>
        /// Somewhere near a home, or as close to it as it can be without being seen. Returns false when the player keeps
        /// an eye on every way there.
        /// </summary>
        public static bool TryFind(Vector2 home, float radius, out Vector2 place)
        {
            LevelMap map = LevelMap.Current;
            for (int i = 0; i < Tries; i++)
            {
                float reach = Mathf.Lerp(radius, Furthest, i / (Tries - 1f));
                // Rooms are wider than they are high.
                Vector2 offset = Random.insideUnitCircle.normalized * (reach * Random.Range(0.5f, 1f));
                place = home + new Vector2(offset.x, offset.y * 0.5f);
                if (!CameraView.Contains(place, Margin) && map.IsOpen(place, Room) && map.CanSee(place, home, 1f)) return true;
            }
            place = home;
            return false;
        }
    }
}
