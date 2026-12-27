using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A loose piece of a skeleton. The player bites it to hold it in the mouth, and can spit it out again.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class Spittable : MonoBehaviour
    {
        static readonly List<Spittable> loose = new();

        /// <summary>All that are not in a mouth.</summary>
        public static IReadOnlyList<Spittable> Loose => loose;

        public Rigidbody2D Body { get; private set; }
        public Vector2 Position => transform.position;
        /// <summary>It has been spat out and is still fast.</summary>
        public bool IsFlying => TryGetComponent(out Thrown flight) && flight.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => loose.Clear();

        void Awake() => Body = GetComponent<Rigidbody2D>();
        void OnEnable() => loose.Add(this);
        void OnDisable() => loose.Remove(this);

        /// <summary>Lets each piece of a skeleton be picked up.</summary>
        public static void AddTo(GameObject skeleton)
        {
            foreach (Rigidbody2D bone in skeleton.GetComponentsInChildren<Rigidbody2D>())
                if (!bone.TryGetComponent<Spittable>(out _)) bone.gameObject.AddComponent<Spittable>();
        }
    }
}
