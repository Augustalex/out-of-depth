#ifndef LIGHT_SNACK_WATER_LIGHTING
#define LIGHT_SNACK_WATER_LIGHTING

// The light traced through the water this frame, one value per point on screen. See WaterLightFeature.
TEXTURE2D(_TracedLight);
SAMPLER(sampler_TracedLight);
TEXTURE2D(_TracedDirection);
SAMPLER(sampler_TracedDirection);
float _TracedLightOn;

struct WaterLight
{
    float3 colour;
    float2 direction; // Towards the light. Shorter than 1 when light comes from many sides.
};

WaterLight SampleWaterLight(float2 screenUV)
{
    WaterLight light;
    light.colour = SAMPLE_TEXTURE2D_LOD(_TracedLight, sampler_TracedLight, screenUV, 0).rgb;
    light.direction = SAMPLE_TEXTURE2D_LOD(_TracedDirection, sampler_TracedDirection, screenUV, 0).xy;
    if (_TracedLightOn < 0.5)
    {
        // Nothing traces light in the editor's scene view, so show things plainly there.
        light.colour = 1;
        light.direction = 0;
    }
    return light;
}

// normal.z points at the viewer. Light also wraps around a little, because water scatters it.
float3 ShadeInWater(WaterLight light, float3 normal, float wrap)
{
    float focus = saturate(length(light.direction));
    float2 side = light.direction / max(focus, 1e-3);
    float facing = saturate((dot(normal, normalize(float3(side, 0.55))) + wrap) / (1 + wrap));
    return light.colour * lerp(1, facing * 1.45, focus);
}

float2 ScreenUV(float4 positionCS)
{
    float2 uv = positionCS.xy / _ScaledScreenParams.xy;
    return uv;
}

#endif
