using UnityEngine;

namespace LightSnack
{
    /// <summary>A double flash from a captive. The chart remembers the last call until the rescue.</summary>
    public sealed class FamilySignal
    {
        const float First = 20f, Interval = 180f, Visible = 9f;
        const float Region = 32f;

        AudioSource voice;
        bool answered;
        float remaining = First;
        bool paused;

        public Cage Caller { get; private set; }
        float Age => Interval - remaining;

        public void Tick(bool playing, Vector2 player, float delta)
        {
            if (Caller != null && (!Caller.isActiveAndEnabled || Caller.IsOpen)) Caller = null;
            if (Caller == null && voice != null && voice.isPlaying) voice.Stop();
            bool waiting = !playing || GameSpeed.IsPaused;
            if (waiting != paused)
            {
                paused = waiting;
                if (voice != null)
                {
                    if (Caller == null) voice.Stop();
                    else if (paused) voice.Pause();
                    else voice.UnPause();
                }
            }
            if (waiting) return;
            remaining -= delta;
            if (remaining <= 0f)
            {
                remaining += Interval;
                Caller = Nearest(player);
                if (Caller == null) return;
                if (voice == null)
                {
                    var emitter = new GameObject("Family pulse");
                    emitter.transform.SetParent(DeepGame.Content, false);
                    voice = emitter.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 1f;
                    voice.dopplerLevel = 0f;
                    voice.minDistance = 3f;
                    voice.clip = GameContent.Get<AudioClip>("family_call");
                }
                Place(player);
                voice.Play();
                Caller.Flash();
                answered = false;
            }
            if (Caller == null || Age > voice.clip.length) return;
            Place(player);
            if (!answered && Age >= 0.9f)
            {
                Caller.Flash();
                answered = true;
            }
        }

        // Mirror the bearing close to the listener so even a call across the whole level is audible.
        void Place(Vector2 player)
        {
            Vector2 offset = (Vector2)Caller.transform.position - player;
            float pan = offset.x / Mathf.Max(12f, offset.magnitude);
            voice.volume = Settings.Sound * Mathf.Lerp(0.82f, 0.59f, Mathf.InverseLerp(15f, 200f, offset.magnitude));
            voice.transform.position = Camera.main.transform.TransformPoint(pan * 1.65f, 0f, 1f);
        }

        static Cage Nearest(Vector2 player)
        {
            Cage best = null;
            float distance = float.PositiveInfinity;
            foreach (Cage cage in Cage.All)
            {
                if (cage.IsOpen) continue;
                float squared = ((Vector2)cage.transform.position - player).sqrMagnitude;
                if (squared >= distance) continue;
                best = cage;
                distance = squared;
            }
            return best;
        }

        public void Draw(Hud hud, Vector2 view, bool map)
        {
            if (Caller == null || Caller.IsOpen || paused || !map && Age >= Visible) return;
            Vector2 place = Caller.transform.position;
            bool fog = map && !MapView.Current.HasSeen(place);
            // Centre the search area on a coarse grid. Never paint the exploration texture.
            if (fog) place = new Vector2(Mathf.Floor(place.x / Region) + 0.5f, Mathf.Floor(place.y / Region) + 0.5f) * Region;
            Vector2 point = hud.ToView(place);
            Vector2 middle = view * 0.5f;
            Vector2 ray = point - middle;
            Vector4 inset = ScreenFit.Insets;
            Vector2 room = middle - new Vector2(102f + view.x * (ray.x > 0f ? inset.z : inset.x),
                102f + view.y * (ray.y > 0f ? inset.w : inset.y));
            float beyond = Mathf.Max(Mathf.Abs(ray.x) / Mathf.Max(1f, room.x), Mathf.Abs(ray.y) / Mathf.Max(1f, room.y));
            bool edge = Mathf.Abs(ray.x) > middle.x || Mathf.Abs(ray.y) > middle.y;
            Vector2 shift = beyond > 1f ? middle + ray / beyond - point : Vector2.zero;
            if (edge && Controls.UsesTouch && TouchControls.Current != null)
            {
                // Slide along the same edge, keeping the arrow on the original bearing.
                Vector2 along = Mathf.Abs(ray.x) > room.x * beyond - 0.1f ? Vector2.up : Vector2.right;
                Vector2 arrowOffset = ray.normalized * 58f;
                for (int i = 0; i <= 20; i++)
                {
                    Vector2 slide = along * ((i + 1) / 2 * (i % 2 == 1 ? 20f : -20f));
                    Vector2 p = point + shift + slide;
                    if (p.x < view.x * inset.x + 96f || p.x > view.x * (1f - inset.z) - 96f ||
                        p.y < view.y * inset.y + 96f || p.y > view.y * (1f - inset.w) - 96f) continue;
                    if (TouchControls.Current.CoversMark(p, 42f) || TouchControls.Current.CoversMark(p + arrowOffset, 27f)) continue;
                    shift += slide;
                    break;
                }
            }
            if (!map && !edge) shift.y += ray.y > room.y - 78f ? -78f : 78f;

            Color light = Caller.LightColour;
            float opacity = map ? 1f : Mathf.Clamp01(Visible - Age);
            light.a = opacity;
            float wave = Mathf.Repeat(Age / (Age < 1.8f ? 0.9f : 1.8f), 1f);
            float diameter = fog && !edge ? Mathf.Max(120f, 24f * view.y / Camera.main.orthographicSize) : 102f;
            Color ripple = light;
            ripple.a *= 0.48f * (1f - wave);
            hud.Mark("slot", place, diameter * (0.57f + 0.43f * wave), ripple, shift);
            hud.Mark("dot", place, 58f, new Color(0.02f, 0.06f, 0.09f, 0.86f * opacity), shift);
            hud.Mark("icon_heart", place, 42f + 9f * (1f - wave), light, shift);
            if (!edge) return;
            var arrow = hud.Mark("icon_arrow", place, 38f, light, shift + ray.normalized * 58f);
            arrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(ray.y, ray.x) * Mathf.Rad2Deg);
        }
    }
}
