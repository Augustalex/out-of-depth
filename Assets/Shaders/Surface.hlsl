#ifndef LIGHT_SNACK_SURFACE
#define LIGHT_SNACK_SURFACE

// Needs Sunlight.hlsl.
float4 _Sky;       // x: height of the surface, y: 1 when there is a sky above it, z: 0 at dawn to 1 at night
float4 _SkyRipple; // Something that fell in. x: where, y: how high the waves are, z: when

// Where the water ends.
float WaveHeight(float x)
{
    float t = _WaterTime;
    float height = 0.15 * sin(x * 0.55 + t * 1.1) + 0.08 * sin(x * 1.3 - t * 1.7 + 2) + 0.035 * sin(x * 2.9 + t * 2.3);
    float age = max(t - _SkyRipple.z, 0), away = abs(x - _SkyRipple.x);
    float reached = saturate((age * 7 - away) * 0.8);
    height += _SkyRipple.y * reached * exp(-age * 1.1 - away * 0.12) * sin(away * 1.7 - age * 9);
    return _Sky.x + height;
}

#endif
