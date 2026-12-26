using UnityEngine;

namespace LightSnack
{
    /// <summary>Stretches a sprite between two points.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class LineConnector : MonoBehaviour
    {
        [SerializeField] Transform startPoint;
        [SerializeField] Transform endPoint;

        Vector3 initialScale;
        float spriteWidth;

        void Awake()
        {
            initialScale = transform.localScale;
            spriteWidth = GetComponent<SpriteRenderer>().sprite.bounds.size.x;
        }

        void LateUpdate()
        {
            Vector2 start = startPoint.position;
            Vector2 line = (Vector2)endPoint.position - start;
            Vector3 middle = start + line * 0.5f;
            middle.z = transform.position.z;

            float angle = Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg;
            transform.SetPositionAndRotation(middle, Quaternion.Euler(0f, 0f, angle));
            transform.localScale = new Vector3(line.magnitude / spriteWidth, initialScale.y, initialScale.z);
        }
    }
}
