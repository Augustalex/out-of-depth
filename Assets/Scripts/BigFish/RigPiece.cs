using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightSnack
{
    /// <summary>One drawing of the big fish, with the shape that gives it volume. See Tools/bad_fish_rig_art.py.</summary>
    [Serializable]
    public sealed class RigPiece
    {
        const float PixelsPerUnit = 100f;
        const float DrawingSize = 500f;

        static readonly int Colour = Shader.PropertyToID("_MainTex");
        static readonly int Shape = Shader.PropertyToID("_ShapeTex");
        static readonly int Thickness = Shader.PropertyToID("_Thickness");

        [SerializeField] Texture2D colour;
        [SerializeField] Texture2D shape;
        [SerializeField, Tooltip("Where it is in the original drawing, in pixels from the top left")] RectInt area;
        [SerializeField, Tooltip("How far it bulges out to each side. 0 is flat")] float thickness;

        /// <summary>Creates the renderer. Vertices keep their place in the drawing, relative to the pivot.</summary>
        public MeshRenderer Create(string name, Transform parent, Vector2 pivot, Material material, int sortingLayer, int order)
        {
            var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(parent, false);
            piece.GetComponent<MeshFilter>().sharedMesh = BuildMesh(name, pivot);

            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingLayerID = sortingLayer;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var properties = new MaterialPropertyBlock();
            properties.SetTexture(Colour, colour);
            properties.SetTexture(Shape, shape);
            properties.SetFloat(Thickness, thickness);
            renderer.SetPropertyBlock(properties);
            return renderer;
        }

        /// <summary>Converts a pixel of the original drawing to units from its centre.</summary>
        public static Vector2 FromPixel(float x, float y) =>
            new Vector2(x - DrawingSize * 0.5f, DrawingSize * 0.5f - y) / PixelsPerUnit;

        Mesh BuildMesh(string name, Vector2 pivot)
        {
            // Two shells back to back, which the shader pushes apart. The z coordinate says which side it is.
            int sides = thickness > 0f ? 2 : 1;
            int columns = Mathf.Max(2, area.width / 4);
            int rows = Mathf.Max(2, area.height / 4);
            var vertices = new Vector3[(columns + 1) * (rows + 1) * sides];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[columns * rows * 6 * sides];
            int v = 0, t = 0;
            for (int side = 0; side < sides; side++)
            for (int row = 0; row <= rows; row++)
            for (int column = 0; column <= columns; column++, v++)
            {
                var uv = new Vector2((float)column / columns, (float)row / rows);
                Vector2 point = FromPixel(area.x + uv.x * area.width, area.y + (1f - uv.y) * area.height) - pivot;
                vertices[v] = new Vector3(point.x, point.y, side == 0 ? -1f : 1f);
                uvs[v] = uv;
                if (row == rows || column == columns) continue;
                int up = v + columns + 1;
                triangles[t++] = v;
                triangles[t++] = side == 0 ? up : v + 1;
                triangles[t++] = side == 0 ? v + 1 : up;
                triangles[t++] = v + 1;
                triangles[t++] = side == 0 ? up : up + 1;
                triangles[t++] = side == 0 ? up + 1 : up;
            }
            return new Mesh
            {
                name = name, vertices = vertices, uv = uvs, triangles = triangles,
                bounds = new Bounds(Vector3.zero, Vector3.one * 12f),
            };
        }
    }
}
