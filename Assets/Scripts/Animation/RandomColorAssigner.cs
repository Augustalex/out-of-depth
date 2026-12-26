using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace LightSnack
{
    /// <summary>Gives the fish a random pair of body and detail colors.</summary>
    public sealed class RandomColorAssigner : MonoBehaviour
    {
        [Serializable]
        public sealed class ColorPair
        {
            public string primaryHexCode;
            public string secondaryHexCode;
        }

        [SerializeField] List<ColorPair> colorPairs = new();
        [SerializeField] bool randomizeAlpha;
        [SerializeField, Range(0f, 1f)] float minAlpha = 0.5f;
        [SerializeField, Range(0f, 1f)] float maxAlpha = 1f;
        [SerializeField] SpriteRenderer[] primaryRenderers;
        [SerializeField] SpriteRenderer[] secondaryRenderers;

        void Awake()
        {
            if (colorPairs.Count == 0) return;
            ColorPair pair = colorPairs[Random.Range(0, colorPairs.Count)];
            float alpha = randomizeAlpha ? Random.Range(minAlpha, maxAlpha) : 1f;
            Paint(primaryRenderers, pair.primaryHexCode, alpha);
            Paint(secondaryRenderers, pair.secondaryHexCode, alpha);
        }

        void Paint(SpriteRenderer[] renderers, string hexCode, float alpha)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hexCode.Trim().TrimStart('#'), out Color color))
            {
                Debug.LogWarning($"{name} has an invalid color code: '{hexCode}'", this);
                return;
            }
            if (randomizeAlpha) color.a = alpha;
            foreach (SpriteRenderer target in renderers)
                if (target != null)
                    target.color = color;
        }
    }
}
