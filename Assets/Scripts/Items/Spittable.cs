using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A loose thing that fits in the mouth and can be spat out again: a pebble, or a piece of a skeleton.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class Spittable : MonoBehaviour
    {
        const int PropsLayer = 6;

        /// <summary>Not quite round, so that it comes to rest.</summary>
        static readonly Vector2[] PebbleShape =
        {
            new(-0.6f, -0.1f), new(-0.3f, -0.55f), new(0.3f, -0.55f), new(0.66f, -0.1f), new(0.5f, 0.35f), new(0f, 0.55f), new(-0.48f, 0.34f),
        };

        static readonly List<Spittable> loose = new();

        /// <summary>All that are not in a mouth.</summary>
        public static IReadOnlyList<Spittable> Loose => loose;

        public bool IsPebble { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public Vector2 Position => transform.position;
        /// <summary>It has been spat out and is still fast.</summary>
        public bool IsFlying => TryGetComponent(out Thrown flight) && flight.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => loose.Clear();

        void Awake() => Body = GetComponent<Rigidbody2D>();
        void OnEnable() => loose.Add(this);
        void OnDisable() => loose.Remove(this);

        public static Spittable CreatePebble(Transform parent, Vector2 place)
        {
            GameObject made = Pictures.Add(parent, "item_pebble", place, Random.Range(0.5f, 0.68f), 4).gameObject;
            made.layer = PropsLayer;
            made.GetComponent<SpriteRenderer>().flipX = Random.value < 0.5f;
            var body = made.AddComponent<Rigidbody2D>();
            body.mass = 1.5f;
            body.gravityScale = 0.6f;
            body.linearDamping = 1.2f;
            body.angularDamping = 5f;
            body.rotation = Random.Range(-20f, 20f);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            made.AddComponent<PolygonCollider2D>().points = PebbleShape;
            var pebble = made.AddComponent<Spittable>();
            pebble.IsPebble = true;
            return pebble;
        }

        /// <summary>Lets each piece of a skeleton be picked up.</summary>
        public static void AddTo(GameObject skeleton)
        {
            foreach (Rigidbody2D bone in skeleton.GetComponentsInChildren<Rigidbody2D>())
                if (!bone.TryGetComponent<Spittable>(out _)) bone.gameObject.AddComponent<Spittable>();
        }
    }
}
