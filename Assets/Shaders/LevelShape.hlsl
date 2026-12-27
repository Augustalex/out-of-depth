#ifndef LIGHT_SNACK_LEVEL_SHAPE
#define LIGHT_SNACK_LEVEL_SHAPE

// The level as a distance to the nearest rock (red, negative inside it) and how much daylight gets there (green).
// See LevelMap.cs.
TEXTURE2D(_LevelShape);
float4 _LevelSize; // xy: points in each direction, z: height of the surface
float _HasLevel;
float4 _Shaft;     // Behind the title, for a level without a sky. xy: where it comes down, z: the surface, w: 1 if there is one

// A way from the surface down to a level, wide at the top. Its middle is also in Sky.cs.
float2 SampleShaft(float2 positionWS)
{
    float up = positionWS.y - _Shaft.y;
    float part = saturate(up / (_Shaft.z - _Shaft.y));
    float middle = _Shaft.x + sin(up * 0.075) * 3 * smoothstep(0, 1, up * 0.04) * smoothstep(0, 1, (_Shaft.z - positionWS.y) * 0.04);
    float funnel = saturate((part - 0.6) / 0.4);
    float width = 5.6 + 2 * part + 46 * funnel * funnel * funnel;
    // Where the sides lie down, straight sideways is not the shortest way to them.
    float slant = 345 * funnel * funnel / (_Shaft.z - _Shaft.y);
    float open = up > 0 ? (width - abs(positionWS.x - middle)) / sqrt(1 + slant * slant) : width - length(positionWS - _Shaft.xy);
    open += 0.3 * pow(max(open, 0), 2) * funnel;
    open += 0.7 * sin(positionWS.y * 0.62 + positionWS.x * 0.35) + 0.4 * sin(positionWS.y * 1.35 - positionWS.x * 0.8);
    return float2(open, smoothstep(0.15, 1, part) * saturate(open * 0.8 + 0.6));
}

float2 SampleLevel(float2 positionWS)
{
    float2 level = SAMPLE_TEXTURE2D_LOD(_LevelShape, sampler_LinearClamp, (positionWS + 0.5) / _LevelSize.xy, 0).rg;
    if (_Shaft.w < 0.5) return level;
    // Over the top of the map it only gets further away.
    level.r -= max(positionWS.y - _LevelSize.y + 2, 0);
    return max(level, SampleShaft(positionWS));
}

float2 LevelSlope(float2 positionWS, float reach)
{
    return float2(
        SampleLevel(positionWS + float2(reach, 0)).r - SampleLevel(positionWS - float2(reach, 0)).r,
        SampleLevel(positionWS + float2(0, reach)).r - SampleLevel(positionWS - float2(0, reach)).r) / (2 * reach);
}

#endif
