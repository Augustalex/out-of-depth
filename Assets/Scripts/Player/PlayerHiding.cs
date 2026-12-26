using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightSnack
{
    /// <summary>
    /// Hides the player from predators while it is in seaweed, and dims its lights to show it.
    /// </summary>
    public sealed class PlayerHiding : MonoBehaviour
    {
        [SerializeField] LayerMask seaweedLayers;
        [SerializeField, Tooltip("Hides when the stem is this close to the middle of the fish")] float hideReach = 1.5f;
        [SerializeField, Tooltip("Stays hidden until the stem is this far away")] float stayReach = 2.5f;
        [SerializeField, Tooltip("Ignores shorter changes, so swaying seaweed doesn't flicker (seconds)")] float settleTime = 0.3f;

        [Header("Lights")]
        [SerializeField, Range(0f, 1f)] float hiddenBrightness = 0.35f;
        [SerializeField, Tooltip("Time to dim or light up fully (seconds)")] float dimDuration = 0.4f;

        Rigidbody2D body;
        Light2D[] lights;
        float[] fullIntensities;
        float brightness = 1f;
        float unsettledTime;

        public bool IsHidden { get; private set; }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            lights = GetComponentsInChildren<Light2D>(true);
            fullIntensities = System.Array.ConvertAll(lights, light => light.intensity);
        }

        void FixedUpdate()
        {
            // The stem is solid and swings back and forth when touched, so the leaves around it have to be enough.
            float reach = IsHidden ? stayReach : hideReach;
            bool isInLeaves = Physics2D.OverlapCircle(body.position, reach, seaweedLayers) != null;
            unsettledTime = isInLeaves == IsHidden ? 0f : unsettledTime + Time.fixedDeltaTime;
            if (unsettledTime < settleTime) return;

            IsHidden = !IsHidden;
            unsettledTime = 0f;
        }

        void Update()
        {
            float target = IsHidden ? hiddenBrightness : 1f;
            if (brightness == target) return;

            brightness = Mathf.MoveTowards(brightness, target, Time.deltaTime / dimDuration);
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = fullIntensities[i] * brightness;
        }
    }
}
