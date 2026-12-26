using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Swims a few happy circles and ends where it started.</summary>
    public sealed class HappyAnimation : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] float animationDuration = 2f;
        [SerializeField] float circleRadius = 1f;
        [SerializeField] int numberOfCircles = 2;

        readonly List<Rigidbody2D> pausedBodies = new();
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
            PausePhysics();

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

        void PausePhysics()
        {
            foreach (Rigidbody2D body in GetComponentsInChildren<Rigidbody2D>())
            {
                if (!body.simulated) continue;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.simulated = false;
                pausedBodies.Add(body);
            }
        }

        void Finish()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            transform.SetPositionAndRotation(startPosition, startRotation);
            foreach (Rigidbody2D body in pausedBodies)
                if (body != null)
                    body.simulated = true;
            pausedBodies.Clear();
        }
    }
}
