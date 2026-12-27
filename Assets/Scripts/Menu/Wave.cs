using UnityEngine;
using UnityEngine.UI;

namespace LightSnack
{
    /// <summary>A line like the surface of the sea, which never lies still.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Wave : MaskableGraphic
    {
        const float Thickness = 4f, Height = 5f, Length = 46f, Step = 5f;

        float width;

        public static Wave Create(Transform parent, float width, Color colour)
        {
            var wave = new GameObject("Wave", typeof(RectTransform)).AddComponent<Wave>();
            wave.transform.SetParent(parent, false);
            wave.width = width;
            wave.color = colour;
            wave.raycastTarget = false;
            wave.rectTransform.sizeDelta = Vector2.zero;
            return wave;
        }

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            int count = Mathf.Max(2, Mathf.CeilToInt(width / Step));
            for (int i = 0; i <= count; i++)
            {
                float part = i / (float)count, x = part * width;
                float y = Mathf.Sin(x / Length * 2f * Mathf.PI + Time.unscaledTime * 1.7f) * Height;
                // Thin at both ends, as drawn with a brush.
                float half = Thickness * 0.5f * Mathf.Clamp01(Mathf.Min(part, 1f - part) * 9f + 0.25f);
                mesh.AddVert(new Vector3(x, y + half), color, Vector2.zero);
                mesh.AddVert(new Vector3(x, y - half), color, Vector2.zero);
                if (i == 0) continue;
                int n = mesh.currentVertCount;
                mesh.AddTriangle(n - 4, n - 2, n - 3);
                mesh.AddTriangle(n - 3, n - 2, n - 1);
            }
        }
    }
}
