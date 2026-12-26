using UnityEngine;

namespace LightSnack
{
    /// <summary>Draws a simulated fish: facing, tilt, fins and pupils. Skips all of it while off screen.</summary>
    public sealed class FishController : MonoBehaviour
    {
        const float OffscreenMargin = 6f;

        [SerializeField, Tooltip("Not used by fish with their own rig")] FishVisualController fishVisuals;

        FlutterDriver[] flutterDrivers;
        PupilController[] pupils;
        bool isVisible = true;

        void Awake()
        {
            flutterDrivers = GetComponentsInChildren<FlutterDriver>(true);
            pupils = GetComponentsInChildren<PupilController>(true);
        }

        public void Present(Vector2 position, Vector2 velocity)
        {
            SetVisible(CameraView.Contains(position, OffscreenMargin));
            if (!isVisible) return;

            if (fishVisuals != null) fishVisuals.UpdateVisuals(velocity);
            float speed = velocity.magnitude;
            foreach (FlutterDriver driver in flutterDrivers) driver.SetSpeed(speed);
        }

        void SetVisible(bool visible)
        {
            if (isVisible == visible) return;
            isVisible = visible;
            foreach (FlutterDriver driver in flutterDrivers) driver.enabled = visible;
            foreach (PupilController pupil in pupils) pupil.enabled = visible;
        }
    }
}
