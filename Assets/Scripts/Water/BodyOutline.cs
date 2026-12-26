using System.Collections.Generic;
using UnityEngine;

namespace LightSnack.Water
{
    /// <summary>
    /// Gives an object a collider traced from its artwork in place of a rough circle or capsule. It sits on the
    /// root, so turning and squishing animations don't distort it.
    /// </summary>
    public sealed class BodyOutline : MonoBehaviour
    {
        [SerializeField, Tooltip("The sprite to trace")] SpriteRenderer source;
        [SerializeField, Tooltip("Rough colliders to turn off")] Collider2D[] replaces;
        [SerializeField, Tooltip("Optional. Mirrors the outline when the fish turns")] FishVisualController facing;
        [SerializeField, Tooltip("Largest allowed error in world units")] float tolerance = 0.03f;

        readonly List<Vector2> rightOutline = new();
        readonly List<Vector2> leftOutline = new();
        PolygonCollider2D outline;
        bool facesRight = true;

        // Not in Awake, because some fish pick a random sprite there.
        void Start()
        {
            Trace();
            if (rightOutline.Count < 3) return;

            foreach (Collider2D rough in replaces) rough.enabled = false;
            outline = gameObject.AddComponent<PolygonCollider2D>();
            outline.excludeLayers = replaces.Length > 0 ? replaces[0].excludeLayers : default;
            outline.pathCount = 1;
            facesRight = facing == null || facing.FacesRight;
            Apply();
        }

        void FixedUpdate()
        {
            if (facing == null || outline == null || facing.FacesRight == facesRight) return;
            facesRight = facing.FacesRight;
            Apply();
        }

        void Apply() => outline.SetPath(0, facesRight ? rightOutline : leftOutline);

        void Trace()
        {
            Sprite sprite = source.sprite;
            var traced = new List<Vector2>();
            var largest = new List<Vector2>();
            // Artwork can contain stray specks, which are traced as separate shapes.
            for (int i = 0; i < sprite.GetPhysicsShapeCount(); i++)
            {
                sprite.GetPhysicsShape(i, traced);
                if (Area(traced) > Area(largest)) largest = new List<Vector2>(traced);
            }

            var points = new List<Vector2>();
            float mirror = facing == null || facing.FacesRight ? 1f : -1f;
            foreach (Vector2 point in largest)
            {
                Vector2 local = transform.InverseTransformPoint(source.transform.TransformPoint(point));
                points.Add(new Vector2(local.x * mirror, local.y));
            }
            float scale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.01f);
            LineUtility.Simplify(points, tolerance / scale, rightOutline);
            foreach (Vector2 point in rightOutline) leftOutline.Add(new Vector2(-point.x, point.y));
            leftOutline.Reverse();
        }

        static float Area(List<Vector2> shape)
        {
            float area = 0f;
            for (int i = 0; i < shape.Count; i++)
            {
                Vector2 a = shape[i];
                Vector2 b = shape[(i + 1) % shape.Count];
                area += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(area) * 0.5f;
        }
    }
}
