using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace LightSnack.Levels
{
    /// <summary>
    /// The rock of a level: colliders in pieces, and two sheets that follow the camera and draw the rock in front and
    /// the cave walls far behind from the level's shape.
    /// </summary>
    [DefaultExecutionOrder(1100)] // After the camera.
    public sealed class TerrainView : MonoBehaviour
    {
        /// <summary>The traced light looks a bit outside the view, so the rock has to reach there too.</summary>
        const float Margin = 1.7f;

        static readonly int Shape = Shader.PropertyToID("_LevelShape");
        static readonly int ShapeSize = Shader.PropertyToID("_LevelSize");
        static readonly int RockColour = Shader.PropertyToID("_RockColour");
        static readonly int WaterColour = Shader.PropertyToID("_DeepColour");
        static readonly int HasLevel = Shader.PropertyToID("_HasLevel");

        Transform front;
        Transform back;
        Transform eye;
        Camera view;
        LevelMap map;
        readonly Dictionary<int2, GameObject> pieces = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState() => Shader.SetGlobalFloat(HasLevel, 0f);

        public void Show(LevelMap map, LevelPlan plan, Material rock, Material walls)
        {
            this.map = map;
            Shader.SetGlobalTexture(Shape, map.Texture);
            Shader.SetGlobalVector(ShapeSize, new Vector4(map.Points.x, map.Points.y, map.Surface, 0f));
            Shader.SetGlobalColor(RockColour, plan.Rock);
            Shader.SetGlobalColor(WaterColour, plan.Water);
            Shader.SetGlobalFloat(HasLevel, 1f);

            view = Camera.main;
            eye = view.transform;
            Mesh sheet = CreateSheet();
            front = CreateSheetObject("Rock", sheet, rock, "Characters", 100);
            back = CreateSheetObject("Cave Walls", sheet, walls, "Background", 5);
            for (int y = 0; y < map.Points.y - 1; y += TerrainOutline.PieceSize)
            for (int x = 0; x < map.Points.x - 1; x += TerrainOutline.PieceSize)
                AddCollider(new int2(x, y));
        }

        void OnDestroy() => Shader.SetGlobalFloat(HasLevel, 0f);

        /// <summary>The height that daylight comes from, for the walls behind.</summary>
        public void ShowSurface(float height) => Shader.SetGlobalVector(ShapeSize, new Vector4(map.Points.x, map.Points.y, height, 0f));

        void LateUpdate()
        {
            if (front == null) return;
            var size = new Vector3(view.orthographicSize * 2f * view.aspect * Margin, view.orthographicSize * 2f * Margin, 1f);
            var centre = new Vector3(eye.position.x, eye.position.y, 0f);
            front.position = back.position = centre;
            front.localScale = back.localScale = size;
        }

        /// <summary>Makes the rock around a place solid in its new shape.</summary>
        public void Reshape(Vector2 centre, float radius)
        {
            int2 from = (int2)math.floor(((float2)centre - radius) / TerrainOutline.PieceSize) * TerrainOutline.PieceSize;
            for (int y = from.y; y <= centre.y + radius; y += TerrainOutline.PieceSize)
            for (int x = from.x; x <= centre.x + radius; x += TerrainOutline.PieceSize)
            {
                var corner = new int2(x, y);
                if (pieces.Remove(corner, out GameObject old)) Destroy(old);
                AddCollider(corner);
            }
        }

        void AddCollider(int2 corner)
        {
            var loops = TerrainOutline.Trace(map, corner);
            if (loops.Count == 0) return;
            var piece = new GameObject($"Rock {corner.x} {corner.y}");
            piece.transform.SetParent(transform, false);
            pieces[corner] = piece;
            var shape = piece.AddComponent<PolygonCollider2D>();
            shape.pathCount = loops.Count;
            for (int i = 0; i < loops.Count; i++) shape.SetPath(i, loops[i]);
        }

        Transform CreateSheetObject(string title, Mesh mesh, Material material, string layer, int order)
        {
            var sheet = new GameObject(title, typeof(MeshFilter), typeof(MeshRenderer));
            sheet.transform.SetParent(transform, false);
            sheet.GetComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = sheet.GetComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.sortingLayerName = layer;
            drawn.sortingOrder = order;
            return sheet.transform;
        }

        /// <summary>A square of one by one.</summary>
        internal static Mesh CreateSheet() => new()
        {
            name = "Sheet",
            vertices = new Vector3[] { new(-0.5f, -0.5f), new(-0.5f, 0.5f), new(0.5f, 0.5f), new(0.5f, -0.5f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
    }
}
