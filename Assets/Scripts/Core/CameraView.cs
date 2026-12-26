using UnityEngine;

namespace LightSnack
{
    /// <summary>The world area the main camera sees. Used to skip work for things nobody can see.</summary>
    public static class CameraView
    {
        static Camera camera;

        public static Rect Area { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            camera = null;
            Area = default;
        }

        public static void Refresh()
        {
            if (camera == null) camera = Camera.main;
            if (camera == null) return;

            float halfHeight = camera.orthographicSize;
            var halfSize = new Vector2(halfHeight * camera.aspect, halfHeight);
            Area = new Rect((Vector2)camera.transform.position - halfSize, halfSize * 2f);
        }

        public static bool Contains(Vector2 point, float margin = 0f) =>
            point.x >= Area.xMin - margin && point.x <= Area.xMax + margin &&
            point.y >= Area.yMin - margin && point.y <= Area.yMax + margin;
    }
}
