#ifndef LIGHT_SNACK_LEVEL_SHAPE
#define LIGHT_SNACK_LEVEL_SHAPE

// The level as a distance to the nearest rock (red, negative inside it) and how much daylight gets there (green).
// See LevelMap.cs.
TEXTURE2D(_LevelShape);
float4 _LevelSize; // xy: points in each direction, z: height of the surface
float _HasLevel;

float2 SampleLevel(float2 positionWS)
{
    return SAMPLE_TEXTURE2D_LOD(_LevelShape, sampler_LinearClamp, (positionWS + 0.5) / _LevelSize.xy, 0).rg;
}

float2 LevelSlope(float2 positionWS, float reach)
{
    return float2(
        SampleLevel(positionWS + float2(reach, 0)).r - SampleLevel(positionWS - float2(reach, 0)).r,
        SampleLevel(positionWS + float2(0, reach)).r - SampleLevel(positionWS - float2(0, reach)).r) / (2 * reach);
}

#endif
