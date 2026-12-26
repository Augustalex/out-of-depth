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

        float manualZoom;
        float speedZoom;
        float speedZoomVelocity;
        float zoomVelocity;

        /// <summary>Zooms one step in for positive scroll and one step out for negative.</summary>
        public void Zoom(float scroll)
        {
            if (Mathf.Approximately(scroll, 0f)) return;
            float unzoomed = baseOrthographicSize + speedZoom;
            manualZoom = Mathf.Clamp(manualZoom - Mathf.Sign(scroll) * zoomStep,
                minOrthographicSize - unzoomed, maxOrthographicSize - unzoomed);
        }

        void Update()
        {
            float targetSpeedZoom = Mathf.Min(playerRigidbody.linearVelocity.magnitude * velocityZoomFactor, maxVelocityZoom);
            speedZoom = Mathf.SmoothDamp(speedZoom, targetSpeedZoom, ref speedZoomVelocity, velocityZoomSmoothTime);

            float target = Mathf.Clamp(baseOrthographicSize + speedZoom + manualZoom, minOrthographicSize, maxOrthographicSize);
            virtualCamera.Lens.OrthographicSize =
                Mathf.SmoothDamp(virtualCamera.Lens.OrthographicSize, target, ref zoomVelocity, zoomSmoothTime);
        }
    }
}
