using UnityEngine;

namespace LightSnack
{
    /// <summary>Fades a sprite out, then despawns it.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FadeOutOverTime : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float minFadeTime = 1f;
        [SerializeField, Min(0.01f)] float maxFadeTime = 3f;

        SpriteRenderer spriteRenderer;
        float fadeSpeed;
        float alpha;

        void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        void OnEnable()
        {
            fadeSpeed = 1f / Random.Range(minFadeTime, maxFadeTime);
            SetAlpha(1f);
        }

        void Update()
        {
            SetAlpha(alpha - fadeSpeed * Time.deltaTime);
            if (alpha <= 0f) GlobalItemSpawner.Despawn(gameObject);
        }

        void SetAlpha(float value)
        {
            alpha = Mathf.Max(0f, value);
            Color color = spriteRenderer.color;
            color.a = alpha;
            spriteRenderer.color = color;
        }
    }
}
