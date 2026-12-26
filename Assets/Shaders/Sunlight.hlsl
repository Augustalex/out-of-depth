#ifndef LIGHT_SNACK_SUNLIGHT
#define LIGHT_SNACK_SUNLIGHT

float4 _Sun;           // xy: where the rays seem to come from, z: height of the surface, w: brightness
float4 _WaterAbsorb;   // rgb: how fast each colour is absorbed, per unit
float _WaterTime;

float Hash(float n)
{
    return frac(sin(n * 127.1) * 43758.5453);
}

float Noise(float x)
{
    float i = floor(x), f = frac(x);
    return lerp(Hash(i), Hash(i + 1), f * f * (3 - 2 * f));
}

// Where the sun ray through this point crossed the surface.
float SurfaceCrossing(float2 positionWS)
{
    return _Sun.x + (positionWS.x - _Sun.x) * (_Sun.y - _Sun.z) / max(_Sun.y - positionWS.y, 1);
}

// Waves on the surface focus the sun into beams. Close to 0 between them and above 1 in the brightest.
float Beams(float crossing, float depth)
{
    float t = _WaterTime;
    float wide = Noise(crossing * 0.13 + t * 0.045) * Noise(crossing * 0.21 - t * 0.06 + 40);
    float fine = Noise(crossing * 0.9 + t * 0.16 + 7) * Noise(crossing * 1.7 - t * 0.21 + 91);
    float beams = smoothstep(0.14, 0.6, wide) * lerp(1, fine * 3, 0.75);
    // Deeper down the beams have spread into each other.
    return lerp(beams, 0.25, saturate(depth * 0.0018));
}

float3 SunColour(float depth)
{
    return exp(-_WaterAbsorb.rgb * max(depth, 0) * 0.34) * _Sun.w;
}

#endif
