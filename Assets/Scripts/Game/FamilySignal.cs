using UnityEngine;

namespace LightSnack
{
    /// <summary>A double flash from a captive. The chart remembers the last call until the rescue.</summary>
    public sealed class FamilySignal
    {
        const float First = 20f, Interval = 180f, Visible = 9f;
        const float Region = 32f;

        // A low sonar pulse made from the family's recognition sound, a bright bubble and two receding echoes.
        static readonly (float time, string clip, float pitch, float gain)[] pulses =
        {
            (0f, "recognise", 0.68f, 0.86f),
            (0.12f, "bubble", 0.56f, 0.24f),
            (0.82f, "recognise", 0.96f, 0.78f),
            (1.19f, "recognise", 0.92f, 0.32f),
            (1.61f, "recognise", 0.86f, 0.14f),
        };

        readonly AudioSource[] voices = new AudioSource[pulses.Length];
        float remaining = First;
        int next;
        bool paused;

        public Cage Caller { get; private set; }
        float Age => Interval - remaining;

        public void Tick(bool playing, Vector2 player, float delta)
        {
            if (Caller == null || !Caller.isActiveAndEnabled || Caller.IsOpen)
            {
                for (int i = 0; i < next; i++) voices[i].Stop();
                Caller = null;
                next = 0;
            }
            bool waiting = !playing || GameSpeed.IsPaused;
            if (waiting != paused)
            {
                paused = waiting;
                for (int i = 0; i < next; i++)
                    if (paused) voices[i].Pause();
                    else voices[i].UnPause();
            }
            if (waiting) return;
            remaining -= delta;
            if (remaining <= 0f)
            {
                remaining += Interval;
                Caller = Nearest(player);
                next = 0;
            }
            if (Caller == null || Age > 3f) return;

            // Keep the emitter within hearing range of the listener, even across a whole level.
            Vector2 offset = (Vector2)Caller.transform.position - player;
            Transform listener = Camera.main.transform;
            float pan = offset.x / Mathf.Max(12f, offset.magnitude);
            float gain = Settings.Sound * Mathf.Lerp(1f, 0.74f, Mathf.InverseLerp(15f, 200f, offset.magnitude));
            for (int i = 0; i < next; i++) Place(i);
            while (next < pulses.Length && Age >= pulses[next].time)
            {
                var pulse = pulses[next];
                if (pulse.clip == "recognise" && pulse.gain > 0.5f) Caller.Flash();
                if (voices[next] == null)
                {
                    var emitter = new GameObject("Family pulse");
                    emitter.transform.SetParent(DeepGame.Content, false);
                    var voice = voices[next] = emitter.AddComponent<AudioSource>();
                    voice.playOnAwake = false;
                    voice.spatialBlend = 1f;
                    voice.dopplerLevel = 0f;
                    voice.minDistance = 3f;
                    voice.clip = GameContent.Get<AudioClip>(pulse.clip);
                    voice.pitch = pulse.pitch;
                }
                Place(next);
                voices[next++].Play();
            }

            void Place(int i)
            {
                voices[i].volume = pulses[i].gain * gain;
                voices[i].transform.position = listener.TransformPoint(pan * 1.65f, 0f, 1f);
            }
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
            if (!map && !edge) shift.y += ray.y > room.y - 78f ? -78f : 78f;

            Color light = Caller.LightColour;
            float opacity = map ? 1f : Mathf.Clamp01(Visible - Age);
            light.a = opacity;
            float wave = Mathf.Repeat(Age / (Age < 1.64f ? 0.82f : 1.64f), 1f);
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
