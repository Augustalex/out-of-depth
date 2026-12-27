using Unity.Cinemachine;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Zooms out with speed, plus manual zoom.</summary>
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] CinemachineCamera virtualCamera;
        [SerializeField] Rigidbody2D playerRigidbody;

        [Header("Zoom")]
        [SerializeField] float baseOrthographicSize = 10f;
        [SerializeField] float minOrthographicSize = 8f;
        [SerializeField] float maxOrthographicSize = 30f;
        [SerializeField, Tooltip("Change in size per scroll step")] float zoomStep = 0.5f;
        [SerializeField] float zoomSmoothTime = 0.15f;

        [Header("Zoom from speed")]
        [SerializeField] float velocityZoomFactor = 1f;
        [SerializeField] float maxVelocityZoom = 10f;
        [SerializeField] float velocityZoomSmoothTime = 0.5f;

        // From here on each step is bigger.
        const float FarSize = 14f;
        const float MapZoomTime = 0.45f;

        float manualZoom;
        float mapSize;
        float mapZoomUntil;
        float speedZoom;
        float speedZoomVelocity;
        float zoomVelocity;

        /// <summary>The furthest it zooms out by hand.</summary>
        public float MaxSize
        {
            get => maxOrthographicSize;
            set => maxOrthographicSize = value;
        }

        /// <summary>Holds the view at a size, or lets go of it at 0.</summary>
        public float Hold { get; set; }
        /// <summary>Keeps the view at least this big, for things that need room.</summary>
        public float AtLeast { get; set; }
        public float Size => virtualCamera.Lens.OrthographicSize;
        public bool IsShowingMap => mapSize > 0f;

        /// <summary>The size that the view goes back to when nothing holds it.</summary>
        public float Resting => Mathf.Max(Wanted, AtLeast);

        /// <summary>Holds the view at a size right away, without zooming there.</summary>
        public void Place(float size)
        {
            Hold = size;
            virtualCamera.Lens.OrthographicSize = size;
            zoomVelocity = 0f;
        }

        /// <summary>Zooms all the way out to the map, or back in to where it was.</summary>
        public void ToggleMap(float size)
        {
            // Zoomed out by hand counts as looking at the map.
            bool isOut = mapSize > 0f || Wanted > MapView.FadeTo;
            if (isOut && mapSize <= 0f) manualZoom = 0f;
            mapSize = isOut ? 0f : size;
            mapZoomUntil = Time.time + MapZoomTime * 4f;
        }

        /// <summary>Its size at rest.</summary>
        float Base => baseOrthographicSize * ScreenFit.ViewScale;

        float Wanted => Mathf.Clamp(Base + speedZoom + manualZoom, minOrthographicSize, maxOrthographicSize);

        /// <summary>Zooms one step in for positive scroll and one step out for negative.</summary>
        public void Zoom(float scroll)
        {
            if (Mathf.Approximately(scroll, 0f)) return;
            float unzoomed = Base + speedZoom;
            if (mapSize > 0f)
            {
                manualZoom = mapSize - unzoomed;
                mapSize = 0f;
            }
            float step = zoomStep * Mathf.Max(1f, (unzoomed + manualZoom) / FarSize);
            manualZoom = Mathf.Clamp(manualZoom - Mathf.Sign(scroll) * step,
                minOrthographicSize - unzoomed, maxOrthographicSize - unzoomed);
        }

        void Update()
        {
            // Nothing can be smoothed while time stands still.
            if (Time.deltaTime <= 0f) return;
            float targetSpeedZoom = Mathf.Min(playerRigidbody.linearVelocity.magnitude * velocityZoomFactor, maxVelocityZoom);
            speedZoom = Mathf.SmoothDamp(speedZoom, targetSpeedZoom, ref speedZoomVelocity, velocityZoomSmoothTime);

            float target = Hold > 0f ? Hold : mapSize > 0f ? mapSize : Mathf.Max(Wanted, AtLeast);
            float time = Hold > 0f ? 1f : Time.time < mapZoomUntil ? MapZoomTime : zoomSmoothTime;
            virtualCamera.Lens.OrthographicSize =
                Mathf.SmoothDamp(virtualCamera.Lens.OrthographicSize, target, ref zoomVelocity, time);
        }
    }
}
