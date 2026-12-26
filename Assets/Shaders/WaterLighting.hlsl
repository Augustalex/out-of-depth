#ifndef LIGHT_SNACK_WATER_LIGHTING
#define LIGHT_SNACK_WATER_LIGHTING

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"

// The light that rays brought to each point in the water this frame. See WaterLightFeature.
TEXTURE2D(_TracedLight);     // rgb: light, a: how much of the sun gets through
TEXTURE2D(_TracedDirection); // xy: towards the light. Shorter than 1 when light comes from many sides
TEXTURE2D(_TracedLightSoft); // The same light for things far behind, where shadows are blurred

float4 _TraceArea;           // World position of the lower left corner, and the size, of the traced area
float _TracedLightOn;

struct WaterLight
{
    float3 colour;
    float2 direction;
};

float2 WorldToTrace(float2 positionWS)
{
    return (positionWS - _TraceArea.xy) / _TraceArea.zw;
}

WaterLight SampleWaterLight(float2 positionWS)
{
    WaterLight light;
    float2 uv = WorldToTrace(positionWS);
    light.colour = SAMPLE_TEXTURE2D_LOD(_TracedLight, sampler_LinearClamp, uv, 0).rgb;
    light.direction = SAMPLE_TEXTURE2D_LOD(_TracedDirection, sampler_LinearClamp, uv, 0).xy;
    if (_TracedLightOn < 0.5)
    {
        // Nothing traces light in the editor's scene view, so show things plainly there.
        light.colour = 1;
        light.direction = 0;
    }
    return light;
}

float3 SampleSoftWaterLight(float2 positionWS)
{
    float3 light = SAMPLE_TEXTURE2D_LOD(_TracedLightSoft, sampler_LinearClamp, WorldToTrace(positionWS), 0).rgb;
    return _TracedLightOn < 0.5 ? 1 : light;
}

// normal.z points at the viewer. Light also wraps around a little, because water scatters it.
float3 ShadeInWater(WaterLight light, float3 normal, float wrap)
{
    float focus = saturate(length(light.direction));
    float2 side = light.direction / max(focus, 1e-3);
    float facing = saturate((dot(normal, normalize(float3(side, 0.55))) + wrap) / (1 + wrap));
    return light.colour * lerp(1, facing * 1.45, focus);
}

#endif
