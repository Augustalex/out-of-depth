using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Water
{
    /// <summary>
    /// Something that drifts in the water, such as seaweed or a lost shoe. Its drag comes from its real size and
    /// mass, so light, broad things follow the water and heavy, slim things cut through it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class WaterBody : MonoBehaviour
    {
        [SerializeField, Tooltip("1.2 is a round object seen from the side, 2 a flat plate and 0.1 a fish")]
        float dragCoefficient = 1.2f;

        Rigidbody2D body;
        float2 dragFactors;
        float angularDragFactor;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        void OnEnable() => WaterSimulation.Add(this);
        void OnDisable() => WaterSimulation.Remove(this);

        void Start()
        {
            Vector2 size = MeasureSize();
            dragFactors = new float2(
                Hydrodynamics.DragFactor(dragCoefficient, size.y, body.mass),
                Hydrodynamics.DragFactor(dragCoefficient, size.x, body.mass));
            // Turning drags the ends through the water, so it grows with the length. Unity turns in degrees.
            float length = Mathf.Max(size.x, size.y);
            angularDragFactor = math.radians(math.cmax(dragFactors) * length * 0.5f);
        }

        internal WaterSimulation.BodyState Read()
        {
            math.sincos(math.radians(body.rotation), out float sin, out float cos);
            return new WaterSimulation.BodyState
            {
                Position = body.position,
                Velocity = body.linearVelocity,
                Along = new float2(cos, sin),
                DragFactors = dragFactors,
                AngularVelocity = body.angularVelocity,
                AngularDragFactor = angularDragFactor,
            };
        }

        internal void Write(in WaterSimulation.BodyState state)
        {
            if (body.bodyType != RigidbodyType2D.Dynamic) return;
            body.linearVelocity = state.Velocity;
            body.angularVelocity = state.AngularVelocity;
        }

        Vector2 MeasureSize()
        {
            Vector3 scale = transform.lossyScale;
            Vector2 size = GetComponent<Collider2D>() switch
            {
                CapsuleCollider2D capsule => capsule.size,
                CircleCollider2D circle => Vector2.one * (circle.radius * 2f),
                BoxCollider2D box => box.size,
                _ => Vector2.one,
            };
            return new Vector2(size.x * Mathf.Abs(scale.x), size.y * Mathf.Abs(scale.y));
        }
    }
}
