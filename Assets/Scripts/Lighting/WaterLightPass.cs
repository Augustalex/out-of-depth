using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace LightSnack
{
    /// <summary>Traces the light and hands it to the shaders that draw sprites. See WaterLightTrace.shader.</summary>
    sealed class WaterLightPass : ScriptableRenderPass, IDisposable
    {
        const int MaxLights = 8;
        const float SunDistance = 75f;
        const float SunOffset = 42f;

        static class Ids
        {
            public static readonly int TraceArea = Shader.PropertyToID("_TraceArea");
            public static readonly int PreviousTraceArea = Shader.PropertyToID("_PreviousTraceArea");
            public static readonly int TraceTexel = Shader.PropertyToID("_TraceTexel");
            public static readonly int TracedLightOn = Shader.PropertyToID("_TracedLightOn");
            public static readonly int TracedLight = Shader.PropertyToID("_TracedLight");
            public static readonly int TracedDirection = Shader.PropertyToID("_TracedDirection");
            public static readonly int TracedLightSoft = Shader.PropertyToID("_TracedLightSoft");
            public static readonly int Occluders = Shader.PropertyToID("_Occluders");
            public static readonly int Current = Shader.PropertyToID("_Current");
            public static readonly int CurrentDirection = Shader.PropertyToID("_CurrentDirection");
            public static readonly int History = Shader.PropertyToID("_History");
            public static readonly int HistoryDirection = Shader.PropertyToID("_HistoryDirection");
            public static readonly int LightCount = Shader.PropertyToID("_LightCount");
            public static readonly int LightPlaces = Shader.PropertyToID("_LightPlaces");
            public static readonly int LightColours = Shader.PropertyToID("_LightColours");
            public static readonly int Ambient = Shader.PropertyToID("_Ambient");
            public static readonly int BounceStrength = Shader.PropertyToID("_BounceStrength");
            public static readonly int WaterAbsorb = Shader.PropertyToID("_WaterAbsorb");
            public static readonly int WaterTime = Shader.PropertyToID("_WaterTime");
            public static readonly int Sun = Shader.PropertyToID("_Sun");
            public static readonly int Frame = Shader.PropertyToID("_Frame");
            public static readonly int KeepHistory = Shader.PropertyToID("_KeepHistory");
        }

        static readonly ShaderTagId OccluderTag = new("WaterOccluder");
        static readonly string[] BlockingLayers = { "FX", "Characters" };

        readonly Material material;
        readonly WaterLightFeature.Settings settings;
        readonly Vector4[] places = new Vector4[MaxLights];
        readonly Vector4[] colours = new Vector4[MaxLights];
        readonly float[] strengths = new float[MaxLights];
        readonly RTHandle[] light = new RTHandle[2];
        readonly RTHandle[] direction = new RTHandle[2];
        Camera historyCamera;
        Rect historyArea;
        int frame;

        public WaterLightPass(Material material, WaterLightFeature.Settings settings)
        {
            this.material = material;
            this.settings = settings;
        }

        public void Dispose()
        {
            for (int i = 0; i < 2; i++)
            {
                light[i]?.Release();
                direction[i]?.Release();
            }
        }

        sealed class OccluderData
        {
            public RendererListHandle Renderers;
            public Matrix4x4 View;
            public Matrix4x4 TraceProjection;
            public Matrix4x4 CameraProjection;
        }

        sealed class DrawData
        {
            public Material Material;
            public int Pass;
            public TextureHandle Occluders, Current, CurrentDirection, History, HistoryDirection;
        }

        sealed class SwitchData
        {
            public float On;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            var cameraData = frameData.Get<UniversalCameraData>();
            Camera camera = cameraData.camera;
            bool isLit = WaterLightFeature.IsLit(camera);
            using (var builder = graph.AddUnsafePass("Water Light Switch", out SwitchData data))
            {
                data.On = isLit ? 1f : 0f;
                builder.AllowPassCulling(false);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (SwitchData d, UnsafeGraphContext context) =>
                    context.cmd.SetGlobalFloat(Ids.TracedLightOn, d.On));
            }
            if (!isLit) return;

            Rect area = WaterLightFeature.ViewArea(camera, settings.margin);
            int height = Mathf.RoundToInt(settings.resolution * WaterLightFeature.Detail);
            int width = Mathf.Max(1, Mathf.RoundToInt(height * area.width / area.height));
            bool hasHistory = AllocateHistory(width, height) & historyCamera == camera & frame > 0;
            int previous = frame & 1, current = 1 - previous;
            SetValues(camera, area, width, height, hasHistory);

            TextureHandle occluders = DrawOccluders(graph, frameData.Get<UniversalRenderingData>(), camera, area, width, height);
            var description = new TextureDesc(width, height)
            {
                name = "Traced Light", format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            TextureHandle noisy = graph.CreateTexture(description);
            description.name = "Traced Direction";
            description.format = GraphicsFormat.R16G16_SFloat;
            TextureHandle noisyDirection = graph.CreateTexture(description);
            description.name = "Soft Traced Light";
            description.format = GraphicsFormat.R16G16B16A16_SFloat;
            description.width = Mathf.Max(1, width / 3);
            description.height = Mathf.Max(1, height / 3);
            TextureHandle soft = graph.CreateTexture(description);

            TextureHandle history = graph.ImportTexture(light[previous]);
            TextureHandle historyDirection = graph.ImportTexture(direction[previous]);
            TextureHandle result = graph.ImportTexture(light[current]);
            TextureHandle resultDirection = graph.ImportTexture(direction[current]);

            using (var builder = graph.AddRasterRenderPass("Trace Water Light", out DrawData data))
            {
                data.Material = material;
                data.Pass = 0;
                Read(builder, data.Occluders = occluders);
                Read(builder, data.History = history);
                builder.SetRenderAttachment(noisy, 0);
                builder.SetRenderAttachment(noisyDirection, 1);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (DrawData d, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(Ids.Occluders, d.Occluders);
                    context.cmd.SetGlobalTexture(Ids.History, d.History);
                    Draw(d, context.cmd);
                });
            }

            using (var builder = graph.AddRasterRenderPass("Steady Water Light", out DrawData data))
            {
                data.Material = material;
                data.Pass = 1;
                Read(builder, data.Current = noisy);
                Read(builder, data.CurrentDirection = noisyDirection);
                Read(builder, data.History = history);
                Read(builder, data.HistoryDirection = historyDirection);
                builder.SetRenderAttachment(result, 0);
                builder.SetRenderAttachment(resultDirection, 1);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (DrawData d, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(Ids.Current, d.Current);
                    context.cmd.SetGlobalTexture(Ids.CurrentDirection, d.CurrentDirection);
                    context.cmd.SetGlobalTexture(Ids.History, d.History);
                    context.cmd.SetGlobalTexture(Ids.HistoryDirection, d.HistoryDirection);
                    Draw(d, context.cmd);
                });
                builder.SetGlobalTextureAfterPass(result, Ids.TracedLight);
                builder.SetGlobalTextureAfterPass(resultDirection, Ids.TracedDirection);
            }

            using (var builder = graph.AddRasterRenderPass("Soften Water Light", out DrawData data))
            {
                data.Material = material;
                data.Pass = 2;
                Read(builder, data.Current = result);
                builder.SetRenderAttachment(soft, 0);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (DrawData d, RasterGraphContext context) =>
                {
                    context.cmd.SetGlobalTexture(Ids.Current, d.Current);
                    Draw(d, context.cmd);
                });
                builder.SetGlobalTextureAfterPass(soft, Ids.TracedLightSoft);
                // Sprites read it through a global, which the graph can't see.
                builder.AllowPassCulling(false);
            }

            historyCamera = camera;
            historyArea = area;
            frame++;
        }

        static void Read(IRasterRenderGraphBuilder builder, TextureHandle texture) => builder.UseTexture(texture);

        static void Draw(DrawData data, RasterCommandBuffer commands) =>
            commands.DrawProcedural(Matrix4x4.identity, data.Material, data.Pass, MeshTopology.Triangles, 3);

        /// <summary>Draws everything that blocks light, seen from the same place as the traced area.</summary>
        TextureHandle DrawOccluders(RenderGraph graph, UniversalRenderingData renderingData, Camera camera, Rect area,
            int width, int height)
        {
            TextureHandle occluders = graph.CreateTexture(new TextureDesc(width, height)
            {
                name = "Water Occluders", format = GraphicsFormat.R8G8B8A8_UNorm, clearBuffer = true, clearColor = Color.clear,
                filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, useMipMap = true, autoGenerateMips = true,
            });

            short first = short.MaxValue, last = short.MinValue;
            foreach (string layer in BlockingLayers)
            {
                var value = (short)SortingLayer.GetLayerValueFromName(layer);
                first = Math.Min(first, value);
                last = Math.Max(last, value);
            }
            var drawing = new DrawingSettings(OccluderTag, new SortingSettings(camera) { criteria = SortingCriteria.CommonTransparent });
            var filtering = new FilteringSettings(RenderQueueRange.all) { sortingLayerRange = new SortingLayerRange(first, last) };

            using var builder = graph.AddRasterRenderPass("Draw Water Occluders", out OccluderData data);
            data.Renderers = graph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawing, filtering));
            data.View = camera.worldToCameraMatrix;
            data.TraceProjection = WaterLightFeature.Projection(camera, area);
            data.CameraProjection = camera.projectionMatrix;
            builder.UseRendererList(data.Renderers);
            builder.SetRenderAttachment(occluders, 0);
            builder.AllowGlobalStateModification(true);
            builder.SetRenderFunc(static (OccluderData d, RasterGraphContext context) =>
            {
                context.cmd.SetViewProjectionMatrices(d.View, d.TraceProjection);
                context.cmd.DrawRendererList(d.Renderers);
                context.cmd.SetViewProjectionMatrices(d.View, d.CameraProjection);
            });
            return occluders;
        }

        void SetValues(Camera camera, Rect area, int width, int height, bool hasHistory)
        {
            Rect before = hasHistory ? historyArea : area;
            Shader.SetGlobalVector(Ids.TraceArea, new Vector4(area.x, area.y, area.width, area.height));
            Shader.SetGlobalVector(Ids.WaterAbsorb, settings.absorption);
            Shader.SetGlobalFloat(Ids.WaterTime, Time.time);
            // Seen from below, the beams fan out from a sun that follows the viewer, as a distant sun does.
            WaterLightFeature.Environment around = WaterLightFeature.Surroundings;
            float surface = around?.SurfaceHeight ?? settings.surfaceHeight;
            Shader.SetGlobalVector(Ids.Sun, new Vector4(camera.transform.position.x + SunOffset,
                surface + SunDistance, surface, settings.sunBrightness * (around?.SunBrightness ?? 1f)));

            material.SetVector(Ids.PreviousTraceArea, new Vector4(before.x, before.y, before.width, before.height));
            material.SetVector(Ids.TraceTexel, new Vector4(1f / width, 1f / height, area.height / height));
            material.SetFloat(Ids.Frame, frame % 64);
            material.SetFloat(Ids.KeepHistory, hasHistory ? 1f : 0f);
            material.SetVector(Ids.Ambient, settings.ambient);
            material.SetFloat(Ids.BounceStrength, settings.bounce);

            int count = 0;
            foreach (WaterLamp lamp in WaterLamp.Active)
            {
                Vector4 colour = lamp.Light;
                float strength = colour.x + colour.y + colour.z;
                if (strength <= 0.001f || !Reaches(lamp, area)) continue;

                // The ones that matter most to the picture, when there are more than fit.
                strength *= lamp.Range / (5f + Vector2.Distance(lamp.Position, area.center));
                int slot = count;
                if (count < MaxLights) count++;
                else
                {
                    slot = Weakest();
                    if (strengths[slot] >= strength) continue;
                }
                Vector2 position = lamp.Position;
                places[slot] = new Vector4(position.x, position.y, lamp.Size, lamp.Range);
                colours[slot] = colour;
                strengths[slot] = strength;
            }
            material.SetInteger(Ids.LightCount, count);
            material.SetVectorArray(Ids.LightPlaces, places);
            material.SetVectorArray(Ids.LightColours, colours);
        }

        int Weakest()
        {
            int weakest = 0;
            for (int i = 1; i < MaxLights; i++)
                if (strengths[i] < strengths[weakest]) weakest = i;
            return weakest;
        }

        static bool Reaches(WaterLamp lamp, Rect area)
        {
            Vector2 position = lamp.Position;
            var closest = new Vector2(Mathf.Clamp(position.x, area.xMin, area.xMax), Mathf.Clamp(position.y, area.yMin, area.yMax));
            return Vector2.SqrMagnitude(position - closest) < lamp.Range * lamp.Range;
        }

        /// <returns>False when the images are new and hold nothing useful.</returns>
        bool AllocateHistory(int width, int height)
        {
            if (light[0]?.rt != null && light[0].rt.width == width && light[0].rt.height == height) return true;
            Dispose();
            for (int i = 0; i < 2; i++)
            {
                light[i] = RTHandles.Alloc(width, height, GraphicsFormat.R16G16B16A16_SFloat, filterMode: FilterMode.Bilinear,
                    wrapMode: TextureWrapMode.Clamp, name: $"Water Light {i}");
                direction[i] = RTHandles.Alloc(width, height, GraphicsFormat.R16G16_SFloat, filterMode: FilterMode.Bilinear,
                    wrapMode: TextureWrapMode.Clamp, name: $"Water Light Direction {i}");
            }
            return false;
        }
    }

    /// <summary>Draws the lit water in front of the scene: glow, sun beams and drifting specks.</summary>
    sealed class WaterOverlayPass : ScriptableRenderPass
    {
        static readonly int ViewArea = Shader.PropertyToID("_ViewArea");
        static readonly int WaterTint = Shader.PropertyToID("_WaterTint");
        static readonly int Scattering = Shader.PropertyToID("_Scattering");
        static readonly int BeamStrength = Shader.PropertyToID("_BeamStrength");
        static readonly int SpeckStrength = Shader.PropertyToID("_SpeckStrength");

        readonly Material material;
        readonly WaterLightFeature.Settings settings;

        public WaterOverlayPass(Material material, WaterLightFeature.Settings settings)
        {
            this.material = material;
            this.settings = settings;
        }

        sealed class DrawData
        {
            public Material Material;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
        {
            Rect view = WaterLightFeature.ViewArea(frameData.Get<UniversalCameraData>().camera, 1f);
            material.SetVector(ViewArea, new Vector4(view.x, view.y, view.width, view.height));
            material.SetVector(WaterTint, (WaterLightFeature.Surroundings?.Tint ?? settings.tint).linear);
            material.SetFloat(Scattering, settings.scattering);
            material.SetFloat(BeamStrength, settings.beams);
            material.SetFloat(SpeckStrength, settings.specks);

            using var builder = graph.AddRasterRenderPass("Draw Lit Water", out DrawData data);
            data.Material = material;
            builder.SetRenderAttachment(frameData.Get<UniversalResourceData>().activeColorTexture, 0);
            builder.UseAllGlobalTextures(true);
            builder.SetRenderFunc(static (DrawData d, RasterGraphContext context) =>
                context.cmd.DrawProcedural(Matrix4x4.identity, d.Material, 3, MeshTopology.Triangles, 3));
        }
    }
}
