using System;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack
{
    /// <summary>
    /// Solid pieces along the big fish's spine, so its long body shoves things aside where it is drawn. They are
    /// moved by the spine and can't hurt. Only the head bites.
    /// </summary>
    public sealed class BodySegments
    {
        // How far along the body each piece sits, and half its height, as fractions of the drawing.
        static readonly (float Along, float Radius)[] Layout =
        {
            (0.17f, 0.27f), (0.34f, 0.25f), (0.51f, 0.24f), (0.68f, 0.20f), (0.84f, 0.14f),
        };
        const float Spacing = 0.17f;

        readonly Rigidbody2D[] bodies = new Rigidbody2D[Layout.Length];
        readonly CapsuleCollider2D[] colliders = new CapsuleCollider2D[Layout.Length];
        readonly GameObject root;
        readonly CapsuleCollider2D head;
        readonly float scale;

        public BodySegments(Component owner, CapsuleCollider2D head, float scale)
        {
            this.head = head;
            this.scale = scale;
            // Not children of the fish: a moving parent would drag them along outside the physics step.
            root = new GameObject($"{owner.name} Body");
            for (int i = 0; i < Layout.Length; i++)
            {
                var segment = new GameObject($"Segment {i}") { layer = owner.gameObject.layer };
                segment.transform.SetParent(root.transform);
                bodies[i] = segment.AddComponent<Rigidbody2D>();
                bodies[i].bodyType = RigidbodyType2D.Kinematic;
                bodies[i].excludeLayers = LayerMask.GetMask("Props");
                colliders[i] = segment.AddComponent<CapsuleCollider2D>();
                colliders[i].direction = CapsuleDirection2D.Horizontal;
                Physics2D.IgnoreCollision(colliders[i], head);
            }
        }

        public void Destroy() => UnityEngine.Object.Destroy(root);

        public void Place(Spine spine)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                float3 position = spine.Sample(Layout[i].Along * spine.Length, 1f);
                bodies[i].position = new Vector2(position.x, position.y);
                bodies[i].linearVelocity = Vector2.zero;
                colliders[i].size = new Vector2(Spacing * spine.Length * 1.2f, 2f * Layout[i].Radius * scale);
            }
        }

        public void Move(Spine spine, Func<float, float> wave, Vector3 headForward, float pitch)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                float distance = Layout[i].Along * spine.Length;
                float reach = Spacing * spine.Length * 0.5f;
                float3 centre = spine.Sample(distance, 1f);
                float3 along = spine.Sample(distance - reach, 1f) - spine.Sample(distance + reach, 1f);
                float slope = math.degrees(math.atan2(along.y, math.abs(along.x) + 0.01f)) * (along.x < 0f ? -1f : 1f);
                bodies[i].MovePosition(new Vector2(centre.x, centre.y + wave(distance)));
                bodies[i].MoveRotation(slope);
                // Seen end on during a turn, the body is only as wide as it is tall.
                Resize(colliders[i], math.abs(along.x) * 1.2f, 2f * Layout[i].Radius * scale);
            }

            float side = headForward.x < 0f ? -1f : 1f;
            head.transform.localRotation = Quaternion.Euler(0f, 0f, pitch * side);
            Resize(head, 1.42f * math.abs(headForward.x), 0.92f);
        }

        static void Resize(CapsuleCollider2D collider, float width, float height)
        {
            var size = new Vector2(Mathf.Max(width, height), height);
            // Changing a collider makes the engine rebuild it, so skip changes too small to matter.
            if (Vector2.SqrMagnitude(collider.size - size) > 0.0004f * height * height) collider.size = size;
        }
    }
}
