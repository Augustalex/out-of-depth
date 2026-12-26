using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightSnack
{
    /// <summary>Eats everything edible inside the mouth.</summary>
    public sealed class Eater : MonoBehaviour
    {
        [SerializeField] CircleCollider2D mouthCollider;

        readonly List<Collider2D> hits = new();

        /// <summary>Raised for each thing eaten, before it is destroyed.</summary>
        public event Action<Edible> Ate;

        public Vector2 MouthPosition => mouthCollider.transform.TransformPoint(mouthCollider.offset);

        float MouthRadius
        {
            get
            {
                Vector3 scale = mouthCollider.transform.lossyScale;
                return mouthCollider.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            }
        }

        public void Bite()
        {
            Physics2D.OverlapCircle(MouthPosition, MouthRadius, ContactFilter2D.noFilter, hits);
            foreach (Collider2D hit in hits)
            {
                var edible = hit.GetComponentInParent<Edible>();
                if (edible != null && edible.TryEat()) Ate?.Invoke(edible);
            }
        }
    }
}
