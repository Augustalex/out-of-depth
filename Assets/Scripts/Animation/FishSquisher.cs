using System;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Squash-and-stretch pop for dashing, attacking and eating.</summary>
    public sealed class FishSquisher : MonoBehaviour
    {
        public enum SquishActionType { Dash, Attack, Eat }

        [Serializable]
        public struct SquishSettings
        {
            public float duration;
            public float targetScaleX;
            public float targetScaleY;
            [Tooltip("0 is the normal shape and 1 the full squish. Uses a sine pulse when empty.")]
            public AnimationCurve scaleCurve;
        }

        [SerializeField] SquishSettings dashSettings = new() { duration = 0.3f, targetScaleX = 1.3f, targetScaleY = 0.7f };
        [SerializeField] SquishSettings attackSettings = new() { duration = 0.2f, targetScaleX = 0.8f, targetScaleY = 1.2f };
        [SerializeField] SquishSettings eatSettings = new() { duration = 0.5f, targetScaleX = 1.1f, targetScaleY = 0.9f };

        Vector3 originalScale;
        SquishSettings current;
        float elapsed;

        void Awake()
        {
            originalScale = transform.localScale;
            enabled = false;
        }

        void OnDisable() => transform.localScale = originalScale;

        public void TriggerSquish(SquishActionType action)
        {
            current = action switch
            {
                SquishActionType.Dash => dashSettings,
                SquishActionType.Attack => attackSettings,
                _ => eatSettings,
            };
            elapsed = 0f;
            enabled = current.duration > 0f;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= current.duration)
            {
                enabled = false;
                return;
            }

            float progress = elapsed / current.duration;
            float amount = current.scaleCurve is { length: >= 2 }
                ? current.scaleCurve.Evaluate(progress)
                : Mathf.Sin(progress * Mathf.PI);
            var squished = Vector3.Scale(originalScale, new Vector3(current.targetScaleX, current.targetScaleY, 1f));
            transform.localScale = Vector3.LerpUnclamped(originalScale, squished, amount);
        }
    }
}
