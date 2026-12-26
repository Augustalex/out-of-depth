using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Picks one random sprite and shows it on this renderer, extra renderers and masks.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class RandomSpriteAssigner : MonoBehaviour
    {
        [SerializeField] List<Sprite> availableSprites = new();
        [SerializeField] List<SpriteRenderer> additionalRenderers = new();
        [SerializeField] List<SpriteMask> masks = new();

        void Awake()
        {
            if (availableSprites.Count == 0) return;
            Sprite sprite = availableSprites[Random.Range(0, availableSprites.Count)];
            if (sprite == null) return;

            GetComponent<SpriteRenderer>().sprite = sprite;
            foreach (SpriteRenderer target in additionalRenderers)
                if (target != null)
                    target.sprite = sprite;
            foreach (SpriteMask mask in masks)
                if (mask != null)
                    mask.sprite = sprite;
        }
    }
}
