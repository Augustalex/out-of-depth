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
        [SerializeField, Tooltip("Length and height of the fish")] Vector2 bodySize = new(4.2f, 2.4f);
        [SerializeField, Tooltip("Hides when a stem is this close to the body, which puts it in the leaves")]
        float hideDistance = 0.45f;
        [SerializeField, Tooltip("Stays hidden until every stem is this far from the body")] float stayDistance = 1.45f;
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
            Vector2 reach = bodySize + Vector2.one * (2f * (IsHidden ? stayDistance : hideDistance));
            bool isInLeaves = Physics2D.OverlapCapsule(body.position, reach, CapsuleDirection2D.Horizontal,
                body.rotation, seaweedLayers) != null;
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
