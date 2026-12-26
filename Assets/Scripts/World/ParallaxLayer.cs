using UnityEngine;

namespace LightSnack
{
    /// <summary>Follows the camera at a fraction of its speed. Runs late so the camera has already moved.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] Transform cameraTransform;
        [SerializeField] float parallaxMultiplier = 0.5f;
        [SerializeField] float parallaxMultiplierX = 1f;
        [SerializeField] float parallaxMultiplierY = 1f;

        Vector2 previousCameraPosition;

        void Start() => previousCameraPosition = cameraTransform.position;

        void LateUpdate()
        {
            Vector2 cameraPosition = cameraTransform.position;
            Vector2 movement = (cameraPosition - previousCameraPosition) * parallaxMultiplier;
            transform.position += new Vector3(movement.x * parallaxMultiplierX, movement.y * parallaxMultiplierY);
            previousCameraPosition = cameraPosition;
        }
    }
}
