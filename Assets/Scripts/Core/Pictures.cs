using UnityEngine;

namespace LightSnack
{
    /// <summary>Puts single pictures in the water, lit like everything else.</summary>
    public static class Pictures
    {
        public static SpriteRenderer Add(Transform parent, Sprite picture, Vector2 place, float size, int order,
            string material = "Water Sprite", string layer = "Characters")
        {
            return Dress(new GameObject(picture.name), parent, picture, place, size, order, material, layer);
        }

        /// <summary>Turns something that is already there into a picture.</summary>
        public static SpriteRenderer Dress(GameObject thing, Transform parent, Sprite picture, Vector2 place, float size, int order,
            string material = "Water Sprite", string layer = "Characters")
        {
            var drawn = thing.AddComponent<SpriteRenderer>();
            drawn.transform.SetParent(parent, false);
            drawn.transform.position = place;
            drawn.transform.localScale = Vector3.one * size;
            drawn.sprite = picture;
            drawn.sharedMaterial = GameContent.Get<Material>(material);
            drawn.sortingLayerName = layer;
            drawn.sortingOrder = order;
            return drawn;
        }

        public static SpriteRenderer Add(Transform parent, string picture, Vector2 place, float size, int order,
            string material = "Water Sprite", string layer = "Characters") =>
            Add(parent, GameContent.Get<Sprite>(picture), place, size, order, material, layer);
    }
}
