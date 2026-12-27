using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LightSnack
{
    /// <summary>
    /// Lights the water by tracing rays through it. Every point sends rays to the lamps, the sun and its
    /// surroundings, and whatever is drawn in the way blocks and colours the light.
    /// </summary>
    [DisallowMultipleRendererFeature("Water Light")]
    public sealed class WaterLightFeature : ScriptableRendererFeature
    {
        [Serializable]
        public sealed class Settings
        {
            [Range(180, 1080), Tooltip("Height of the traced image in pixels. The main cost")] public int resolution = 640;
            [Range(1f, 1.6f), Tooltip("Traces this much more than the view, so things just outside still cast shadows")]
            public float margin = 1.25f;

            [Header("Water")]
            [Tooltip("How fast each colour fades per unit. Red goes first, as in real water")]
            public Vector3 absorption = new(0.115f, 0.042f, 0.032f);
            [ColorUsage(false)] public Color tint = new(0.35f, 0.75f, 0.9f);
            [ColorUsage(false, true)] public Color ambient = new(0.006f, 0.012f, 0.02f);
            [Range(0f, 0.3f), Tooltip("How much the water itself lights up")] public float scattering = 0.085f;
            [Range(0f, 1f)] public float specks = 0.4f;
            [Range(0f, 2f), Tooltip("Strength of light that bounces off things")] public float bounce = 0.8f;

            [Header("Sun")]
            [Tooltip("World height of the surface")] public float surfaceHeight = 158f;
            [Range(0f, 4f)] public float sunBrightness = 1.5f;
            [Range(0f, 1f), Tooltip("Strength of the beams in the water")] public float beams = 0.32f;
        }

        /// <summary>What a level changes about the water.</summary>
        public sealed class Environment
        {
            public float SurfaceHeight;
            public float SunBrightness;
            public Color Tint;
        }

        /// <summary>The water of the level being played, or null for the open sea.</summary>
        public static Environment Surroundings { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetState()
        {
            Surroundings = null;
            Detail = 1f;
        }

        /// <summary>How finely the light is traced: 1 is as set, and less spares the battery.</summary>
        public static float Detail { get; set; } = 1f;

        [SerializeField] Shader shader;
        [SerializeField] Settings settings = new();

        Material material;
        WaterLightPass tracePass;
        WaterOverlayPass overlayPass;

        public override void Create()
        {
            if (shader == null) return;
            material = CoreUtils.CreateEngineMaterial(shader);
            tracePass = new WaterLightPass(material, settings) { renderPassEvent = RenderPassEvent.BeforeRendering };
            overlayPass = new WaterOverlayPass(material, settings)
            {
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing,
            };
            RenderPipelineManager.beginCameraRendering -= WidenCulling;
            RenderPipelineManager.beginCameraRendering += WidenCulling;
            RenderPipelineManager.endCameraRendering -= RestoreCulling;
            RenderPipelineManager.endCameraRendering += RestoreCulling;
        }

        protected override void Dispose(bool disposing)
        {
            RenderPipelineManager.beginCameraRendering -= WidenCulling;
            RenderPipelineManager.endCameraRendering -= RestoreCulling;
            tracePass?.Dispose();
            CoreUtils.Destroy(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null) return;
            renderer.EnqueuePass(tracePass);
            if (IsLit(renderingData.cameraData.camera)) renderer.EnqueuePass(overlayPass);
        }

        internal static bool IsLit(Camera camera) => camera.cameraType == CameraType.Game && camera.orthographic;

        /// <summary>The part of the world a camera sees, enlarged by a factor. x and y are the lower left corner.</summary>
        internal static Rect ViewArea(Camera camera, float margin)
        {
            var size = new Vector2(camera.orthographicSize * 2f * camera.aspect, camera.orthographicSize * 2f) * margin;
            return new Rect((Vector2)camera.transform.position - size * 0.5f, size);
        }

        internal static Matrix4x4 Projection(Camera camera, Rect area) => Matrix4x4.Ortho(-area.width * 0.5f, area.width * 0.5f,
            -area.height * 0.5f, area.height * 0.5f, camera.nearClipPlane, camera.farClipPlane);

        void WidenCulling(ScriptableRenderContext context, Camera camera)
        {
            if (IsLit(camera))
                camera.cullingMatrix = Projection(camera, ViewArea(camera, settings.margin)) * camera.worldToCameraMatrix;
        }

        static void RestoreCulling(ScriptableRenderContext context, Camera camera)
        {
            if (IsLit(camera)) camera.ResetCullingMatrix();
        }
    }
}
