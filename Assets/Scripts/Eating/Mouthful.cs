using UnityEngine;
using UnityEngine.Rendering;

namespace LightSnack
{
    /// <summary>
    /// Something on its way into a mouth. It is drawn between the back and the front of the mouth, stretches as it
    /// is sucked in, and follows the mouth wherever it swims.
    /// </summary>
    public sealed class Mouthful
    {
        const float Stretch = 0.35f;

        readonly Transform thing;
        readonly Transform mouth;
        readonly SortingGroup sorting;
        readonly Vector2 start;
        readonly float startAngle;
        readonly Vector3 fullSize;

        /// <param name="mouth">Its x axis points out of the mouth.</param>
        public Mouthful(Transform thing, Transform mouth, string sortingLayer, int order)
        {
            this.thing = thing;
            this.mouth = mouth;
            start = mouth.InverseTransformPoint(thing.position);
            startAngle = Mathf.DeltaAngle(0f, thing.eulerAngles.z);
            fullSize = thing.localScale;
            if (!thing.TryGetComponent(out sorting)) sorting = thing.gameObject.AddComponent<SortingGroup>();
            sorting.enabled = true;
            sorting.sortingLayerName = sortingLayer;
            sorting.sortingOrder = order;
        }

        public bool IsGone => thing == null;

        /// <summary>Moves it from where it was caught (0) to a place in the mouth (1).</summary>
        public void SuckIn(float progress, Vector2 place, float size)
        {
            float eased = progress * progress * (3f - 2f * progress);
            // The water rushes in faster and faster, so it starts slowly.
            Vector2 position = Vector2.Lerp(start, place, progress * progress);
            float stretch = 1f + Stretch * Mathf.Sin(progress * Mathf.PI);
            Place(position, Mathf.LerpAngle(startAngle, AngleOfMouth(), eased),
                Mathf.Lerp(1f, size, eased) * new Vector2(stretch, 1f / stretch));
        }

        /// <summary>Holds it at a place in the mouth.</summary>
        public void Hold(Vector2 place, float size, float wiggle = 0f) =>
            Place(place, AngleOfMouth() + wiggle, size * Vector2.one);

        public void Hide() => thing.gameObject.SetActive(false);

        /// <summary>Puts it back in the water, as it was.</summary>
        public void LetGo(Vector2 place)
        {
            sorting.enabled = false;
            thing.localScale = fullSize;
            thing.position = place;
            thing.gameObject.SetActive(true);
        }

        void Place(Vector2 position, float angle, Vector2 size)
        {
            Vector3 world = mouth.TransformPoint(position);
            world.z = 0f;
            thing.SetPositionAndRotation(world, Quaternion.Euler(0f, 0f, angle));
            thing.localScale = new Vector3(fullSize.x * size.x, fullSize.y * size.y, fullSize.z);
        }

        /// <summary>Lies along the mouth, whichever way is closest to upright.</summary>
        float AngleOfMouth()
        {
            Vector2 axis = mouth.TransformVector(Vector3.right);
            if (axis.x < 0f) axis = -axis;
            return Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
        }
    }
}
