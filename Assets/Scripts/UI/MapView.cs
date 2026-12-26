using LightSnack.Levels;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>
    /// Takes over from the camera when it is zoomed far out: the water fades into a chalk drawing of the level, with
    /// only the parts where the player has been.
    /// </summary>
    public sealed class MapView : MonoBehaviour
    {
        /// <summary>Half the height of the view where the drawing starts to show, and where it is all there is.</summary>
        public const float FadeFrom = 27f;
        public const float FadeTo = 34f;
        const int Cell = 4;
        const float SightRange = 30f;
        const float RevealInterval = 0.25f;

        static readonly int Explored = Shader.PropertyToID("_Explored");
        static readonly int View = Shader.PropertyToID("_ChartView");

        RawImage sheet;
        Texture2D seen;
        int width;
        int height;
        float nextReveal;

        public static MapView Current { get; private set; }

        /// <summary>From 0, the water, to 1, the drawing.</summary>
        public float Shown { get; private set; }
        public bool IsMap => Shown > 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Current = null;

        public static MapView Create(Transform canvas)
        {
            var view = new GameObject("Map", typeof(RectTransform)).AddComponent<MapView>();
            view.transform.SetParent(canvas, false);
            Stretch((RectTransform)view.transform);
            view.sheet = view.gameObject.AddComponent<RawImage>();
            view.sheet.raycastTarget = false;
            view.sheet.material = GameContent.Get<Material>("Level Chart");
            view.sheet.enabled = false;
            Current = view;
            return view;
        }

        public static void Stretch(RectTransform area)
        {
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
        }

        /// <summary>A new level, of which nothing has been seen.</summary>
        public void Begin(LevelMap map)
        {
            if (seen != null) Destroy(seen);
            width = map.Points.x / Cell + 1;
            height = map.Points.y / Cell + 1;
            seen = new Texture2D(width, height, TextureFormat.R8, false, true) { wrapMode = TextureWrapMode.Clamp };
            NativeArray<byte> pixels = seen.GetPixelData<byte>(0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = 0;
            seen.Apply(false);
            Shader.SetGlobalTexture(Explored, seen);
        }

        void OnDestroy()
        {
            if (seen != null) Destroy(seen);
            if (Current == this) Current = null;
        }

        /// <summary>Whether the player has been near a place.</summary>
        public bool HasSeen(Vector2 place)
        {
            int x = (int)(place.x / Cell), y = (int)(place.y / Cell);
            return seen != null && x >= 0 && y >= 0 && x < width && y < height && seen.GetPixelData<byte>(0)[y * width + x] > 100;
        }

        public void Reveal(LevelMap map, Vector2 from)
        {
            if (Time.time < nextReveal || seen == null) return;
            nextReveal = Time.time + RevealInterval;
            NativeArray<byte> pixels = seen.GetPixelData<byte>(0);
            bool hasChanged = false;
            int reach = Mathf.CeilToInt(SightRange / Cell);
            int cx = (int)(from.x / Cell), cy = (int)(from.y / Cell);
            for (int y = Mathf.Max(0, cy - reach); y <= Mathf.Min(height - 1, cy + reach); y++)
            for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(width - 1, cx + reach); x++)
            {
                int at = y * width + x;
                if (pixels[at] == 255) continue;
                Vector2 place = new Vector2(x + 0.5f, y + 0.5f) * Cell;
                float distance = Vector2.Distance(place, from);
                if (distance > SightRange) continue;
                // Rock is drawn when what is next to it is in sight.
                Vector2 open = map.Distance(place) < 1f ? place + map.AwayFromRock(place) * Mathf.Clamp(1.5f - map.Distance(place), 0f, 6f) : place;
                if (!map.CanSee(from, open, 0f)) continue;
                pixels[at] = 255;
                hasChanged = true;
            }
            if (hasChanged) seen.Apply(false);
        }

        void LateUpdate()
        {
            Camera eye = Camera.main;
            if (eye == null || seen == null) return;
            float size = eye.orthographicSize;
            Shown = LevelMap.Current == null ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FadeFrom, FadeTo, size));
            sheet.enabled = Shown > 0f;
            sheet.color = new Color(1f, 1f, 1f, Shown);
            Shader.SetGlobalVector(View, new Vector4(eye.transform.position.x, eye.transform.position.y, size * eye.aspect, size));
        }
    }
}
