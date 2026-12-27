using LightSnack.Levels;
using UnityEngine;

namespace LightSnack
{
    /// <summary>The air above the sea. See Sky.shader.</summary>
    [DefaultExecutionOrder(1100)] // After the camera.
    public sealed class Sky : MonoBehaviour
    {
        /// <summary>The waves reach this far below the surface, with the light under them.</summary>
        const float Below = 6f;

        static readonly int Place = Shader.PropertyToID("_Sky");
        static readonly int Waves = Shader.PropertyToID("_SkyRipple");
        static readonly int ShaftPlace = Shader.PropertyToID("_Shaft");

        static Sky current;

        MeshRenderer drawn;
        Camera view;

        /// <summary>Height of the water's surface.</summary>
        public float Surface { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            current = null;
            Shader.SetGlobalVector(Place, Vector4.zero);
            Shader.SetGlobalVector(ShaftPlace, Vector4.zero);
        }

        /// <param name="night">0 at dawn, 0.5 at dusk and 1 at night.</param>
        public static Sky Create(Transform parent, float surface, float night)
        {
            var sky = new GameObject("Sky").AddComponent<Sky>();
            sky.transform.SetParent(parent, false);
            sky.Surface = surface;
            current = sky;
            sky.view = Camera.main;
            sky.gameObject.AddComponent<MeshFilter>().sharedMesh = TerrainView.CreateSheet();
            sky.drawn = sky.gameObject.AddComponent<MeshRenderer>();
            sky.drawn.sharedMaterial = GameContent.Get<Material>("Sky");
            // In front of everything that lives in the water.
            sky.drawn.sortingLayerName = "Light";
            sky.drawn.sortingOrder = -100;
            Shader.SetGlobalVector(Place, new Vector4(surface, 1f, night, 0f));
            Shader.SetGlobalVector(Waves, Vector4.zero);
            Shader.SetGlobalVector(ShaftPlace, Vector4.zero);
            return sky;
        }

        /// <summary>Makes a way from the surface down to a level that has none.</summary>
        public void OpenShaft(Vector2 mouth) => Shader.SetGlobalVector(ShaftPlace, new Vector4(mouth.x, mouth.y, Surface, 1f));

        /// <summary>The middle of the shaft at a height, as in LevelShape.hlsl.</summary>
        public static float ShaftMiddle(Vector2 mouth, float surface, float height)
        {
            float up = height - mouth.y;
            return mouth.x + Mathf.Sin(up * 0.075f) * 3f * Mathf.SmoothStep(0f, 1f, up * 0.04f) * Mathf.SmoothStep(0f, 1f, (surface - height) * 0.04f);
        }

        /// <summary>Waves around something that falls in.</summary>
        public void Ripple(float x, float height) => Shader.SetGlobalVector(Waves, new Vector4(x, height, Time.time, 0f));

        void LateUpdate()
        {
            float half = view.orthographicSize;
            Vector2 eye = view.transform.position;
            drawn.enabled = eye.y + half > Surface - Below;
            transform.position = eye;
            transform.localScale = new Vector3(half * 2.02f * view.aspect, half * 2.02f, 1f);
        }

        void OnDestroy()
        {
            // The next level may have one of its own already.
            if (current == this) ResetState();
        }
    }
}
