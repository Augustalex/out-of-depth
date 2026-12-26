using LightSnack.Levels;
using LightSnack.Water;
using UnityEngine;

namespace LightSnack.Items
{
    /// <summary>An item lying about. Swallow it to keep it in the stomach.</summary>
    public sealed class Pickup : MonoBehaviour
    {
        const int PropsLayer = 6;

        public ItemKind Kind { get; private set; }

        public static Pickup Create(Transform parent, Vector2 place, string kind)
        {
            ItemKind item = ItemKind.Get(kind);
            place = LevelMap.Current.NearestOpen(place, 0.8f);
            GameObject made = MakeLoose(parent, item.Picture, place, item.Size, 3);
            var pickup = made.AddComponent<Pickup>();
            pickup.Kind = item;
            made.AddComponent<Edible>().Resists = () =>
            {
                if (!Stomach.Current.IsFull) return false;
                Stomach.Current.Refuse();
                return true;
            };
            return pickup;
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
