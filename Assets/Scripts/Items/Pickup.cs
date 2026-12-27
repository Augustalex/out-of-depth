using System.Collections.Generic;
using LightSnack.Levels;
using LightSnack.Water;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>A weapon lying about. The player takes it along just by swimming close. See <see cref="Collector"/>.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
    public sealed class Pickup : MonoBehaviour
    {
        const int PropsLayer = 6;
        /// <summary>So long after it was spat it is left alone.</summary>
        const float LeftAloneFor = 1.4f;

        /// <summary>Pebbles are not quite round, so that they come to rest.</summary>
        static readonly Vector2[] PebbleShape =
        {
            new(-0.6f, -0.1f), new(-0.3f, -0.55f), new(0.3f, -0.55f), new(0.66f, -0.1f), new(0.5f, 0.35f), new(0f, 0.55f), new(-0.48f, 0.34f),
        };

        static readonly List<Pickup> all = new();

        float freeAt;

        public static IReadOnlyList<Pickup> All => all;

        public ItemKind Kind { get; private set; }
        public Rigidbody2D Body { get; private set; }
        public Vector2 Position => transform.position;
        /// <summary>It has been spat out and is still fast.</summary>
        public bool IsFlying => TryGetComponent(out Thrown flight) && flight.enabled;
        public bool IsFree => Time.time >= freeAt && !IsFlying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => all.Clear();

        void Awake() => Body = GetComponent<Rigidbody2D>();
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public static Pickup Create(Transform parent, Vector2 place, string kind)
        {
            ItemKind item = ItemKind.Get(kind);
            if (item.IsPebble) return CreatePebble(parent, place);
            var pickup = MakeLoose(parent, item.Picture, LevelMap.Current.NearestOpen(place, 0.8f), item.Size, 3).AddComponent<Pickup>();
            pickup.Kind = item;
            return pickup;
        }

        public static Pickup CreatePebble(Transform parent, Vector2 place)
        {
            ItemKind kind = ItemKind.Get("pebble");
            var made = new GameObject(kind.Name) { layer = PropsLayer };
            // Before the picture, or else its outline is traced for nothing.
            made.AddComponent<PolygonCollider2D>().points = PebbleShape;
            Pictures.Dress(made, parent, GameContent.Get<Sprite>(kind.Picture), place, kind.Size * Random.Range(0.87f, 1.17f), 4).flipX = Random.value < 0.5f;
            var body = made.AddComponent<Rigidbody2D>();
            body.mass = 1.5f;
            body.gravityScale = 0.6f;
            body.linearDamping = 1.2f;
            body.angularDamping = 5f;
            body.rotation = Random.Range(-20f, 20f);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var pebble = made.AddComponent<Pickup>();
            pebble.Kind = kind;
            return pebble;
        }

        /// <summary>A pebble on its way into somebody's face.</summary>
        public static void Spit(Transform parent, Vector2 from, Shot shot, Vector2 velocity, Rigidbody2D by)
        {
            Pickup pebble = CreatePebble(parent, from);
            pebble.freeAt = Time.time + LeftAloneFor;
            Thrown.Launch(pebble.gameObject, shot, velocity, by, true);
        }

        /// <summary>A picture that drifts, sinks and can be pushed around.</summary>
        public static GameObject MakeLoose(Transform parent, string picture, Vector2 place, float size, int order)
        {
            GameObject made = Pictures.Add(parent, picture, place, size, order).gameObject;
            made.layer = PropsLayer;
            var body = made.AddComponent<Rigidbody2D>();
            body.gravityScale = 0.12f;
            body.mass = 1.5f;
            body.rotation = Random.Range(-25f, 25f);
            Vector2 bounds = made.GetComponent<SpriteRenderer>().sprite.bounds.size;
            made.AddComponent<CircleCollider2D>().radius = Mathf.Min(bounds.x, bounds.y) * 0.4f;
            made.AddComponent<WaterBody>();
            return made;
        }
    }
}
