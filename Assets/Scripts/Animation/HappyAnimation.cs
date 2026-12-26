using System.Collections;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Swims a few happy circles and ends where it started.</summary>
    public sealed class HappyAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float animationDuration = 2f;
        [SerializeField] float circleRadius = 1f;
        [SerializeField] int numberOfCircles = 2;

        readonly PausedBodies physics = new();
        Vector3 startPosition;
        Quaternion startRotation;

        public bool IsPlaying { get; private set; }

        void OnDisable() => Finish();

        public void PlayAnimation()
        {
            if (!IsPlaying && isActiveAndEnabled) StartCoroutine(SwimInCircles());
        }

        IEnumerator SwimInCircles()
        {
            IsPlaying = true;
            startPosition = transform.position;
            startRotation = transform.rotation;
            physics.Pause(this);

            for (float elapsed = 0f; elapsed < animationDuration; elapsed += Time.deltaTime)
            {
                float angle = Mathf.SmoothStep(0f, 1f, elapsed / animationDuration) * numberOfCircles * 2f * Mathf.PI;
                // The circle starts and ends at the start position, so nothing jumps.
                var offset = new Vector3(Mathf.Sin(angle), 1f - Mathf.Cos(angle)) * circleRadius;
                transform.SetPositionAndRotation(startPosition + offset,
                    startRotation * Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
                yield return null;
            }
            Finish();
        }

        void Finish()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            transform.SetPositionAndRotation(startPosition, startRotation);
            physics.Resume();
        }
    }
}
