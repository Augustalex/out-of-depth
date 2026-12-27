using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Something that shines in the water. Its light is traced by <see cref="WaterLightFeature"/>.</summary>
    public sealed class WaterLamp : MonoBehaviour
    {
        static readonly List<WaterLamp> active = new();
        static readonly int Emission = Shader.PropertyToID("_Emission");

        [SerializeField] Color colour = Color.white;
        [SerializeField] float intensity = 1f;
        [SerializeField, Tooltip("Size of the glowing part. Bigger gives softer shadows")] float size = 0.3f;
        [SerializeField, Tooltip("Its light has faded out at this distance")] float range = 25f;
        [SerializeField, Tooltip("Optional sprite that glows with the lamp")] SpriteRenderer glowingSprite;
        [SerializeField] float spriteGlow = 3f;

        MaterialPropertyBlock properties;
        float brightness = 1f;
        float boost = 1f;

        public static IReadOnlyList<WaterLamp> Active => active;

        /// <summary>The sprite that glows with it, if there is one.</summary>
        public SpriteRenderer Picture => glowingSprite;
        public Vector2 Position => transform.position;
        public float Size => size;
        public float Range => range;
        public Vector4 Light => (Vector4)colour.linear * (intensity * brightness * boost);

        /// <summary>Multiplies the light: 1 is normal and 0 is off.</summary>
        public float Brightness
        {
            get => brightness;
            set
            {
                if (Mathf.Approximately(brightness, value)) return;
                brightness = value;
                UpdateSprite();
            }
        }

        /// <summary>Multiplies the brightness, for a while. Separate, so that hiding and shining don't fight over it.</summary>
        public float Boost
        {
            get => boost;
            set
            {
                if (Mathf.Approximately(boost, value)) return;
                boost = value;
                UpdateSprite();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => active.Clear();

        void OnEnable()
        {
            active.Add(this);
            UpdateSprite();
        }

        void OnDisable() => active.Remove(this);

        /// <summary>Sets up a lamp made from code.</summary>
        public void Configure(Color newColour, float newIntensity, float newSize, float newRange)
        {
            colour = newColour;
            intensity = newIntensity;
            size = newSize;
            range = newRange;
        }

        /// <summary>Shines just like another one, from a picture of its own.</summary>
        public void Copy(WaterLamp other, SpriteRenderer picture)
        {
            Configure(other.colour, other.intensity, other.size, other.range);
            glowingSprite = picture;
            spriteGlow = other.spriteGlow;
            UpdateSprite();
        }

        void UpdateSprite()
        {
            if (glowingSprite == null) return;
            properties ??= new MaterialPropertyBlock();
            glowingSprite.GetPropertyBlock(properties);
            properties.SetFloat(Emission, spriteGlow * brightness * boost);
            glowingSprite.SetPropertyBlock(properties);
        }
    }
}
