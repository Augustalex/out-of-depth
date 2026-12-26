using UnityEngine;

namespace LightSnack
{
    /// <summary>Bobs a UI element up and down.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIFloater : MonoBehaviour
    {
        [SerializeField] float amplitude = 10f;
        [SerializeField] float frequency = 0.5f;

        RectTransform rectTransform;
        Vector2 startPosition;

        void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            startPosition = rectTransform.anchoredPosition;
        }

        void Update() => rectTransform.anchoredPosition =
            startPosition + Vector2.up * (Mathf.Sin(Time.time * frequency) * amplitude);
    }
}
