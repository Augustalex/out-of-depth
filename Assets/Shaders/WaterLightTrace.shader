Shader "Hidden/Light Snack/Water Light Trace"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        #include "WaterLighting.hlsl"
        #include "Sunlight.hlsl"
        #include "Surface.hlsl"
        #include "LevelShape.hlsl"

        TEXTURE2D(_Occluders);
        TEXTURE2D(_Current);
        TEXTURE2D(_CurrentDirection);
        TEXTURE2D(_History);
        TEXTURE2D(_HistoryDirection);
        float4 _PreviousTraceArea;
        float4 _TraceTexel; // xy: one pixel in uv, z: one pixel in world units
        float _Frame;
        float _KeepHistory;

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
        };

        Varyings Vertex(uint id : SV_VertexID)
        {
            Varyings output;
            output.positionCS = GetFullScreenTriangleVertexPosition(id);
            output.uv = GetFullScreenTriangleTexCoord(id);
            return output;
        }

        struct Traced
        {
            float4 light : SV_Target0;
            float2 direction : SV_Target1;
        };
        ENDHLSL

        // 0: sends rays from every point in the water to the lamps, the sun and the things around it.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Trace
            #pragma target 3.5

            #define MAX_LIGHTS 8
            #define RAYS_PER_LIGHT 4
            #define LIGHT_STEPS 16
            #define SUN_STEPS 18
            #define BOUNCE_RAYS 6
            #define BOUNCE_STEPS 7
            #define SKY_LIGHT 0.16

            int _LightCount;
            float4 _LightPlaces[MAX_LIGHTS];  // xy: position, z: size of the lamp, w: how far it reaches
            float4 _LightColours[MAX_LIGHTS];
            float4 _Ambient;
            float _BounceStrength;

            float Density(float2 position, float lod)
            {
                return SAMPLE_TEXTURE2D_LOD(_Occluders, sampler_LinearClamp, WorldToTrace(position), lod).a * 2;
            }

            // A different value for every pixel and frame, spread evenly so that it averages out quickly.
            float Jitter(float2 pixel, float offset)
            {
                pixel += 5.588238 * fmod(_Frame + offset, 64);
                return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
            }

            // How much light survives the way there, by Beer and Lambert's law.
            float Transmittance(float2 from, float2 to, float skipAtEnd, int steps, float jitter)
            {
                float2 path = to - from;
                float length_ = length(path);
                float usable = max(length_ - skipAtEnd, 0);
                float stride = usable / steps;
                float2 step = path / max(length_, 1e-4) * stride;
                float lod = max(log2(stride / _TraceTexel.z) - 1, 0);
                float blocked = 0;
                for (int i = 0; i < steps; i++) blocked += Density(from + step * (i + jitter), lod);
                return exp(-blocked * stride);
            }

            Traced Trace(Varyings input)
            {
                float2 position = _TraceArea.xy + input.uv * _TraceArea.zw;
                float2 pixel = input.positionCS.xy;
                float3 total = _Ambient.rgb;
                float2 towards = 0;
                float weight = Luminance(_Ambient.rgb) + 1e-4;

                for (int l = 0; l < _LightCount; l++)
                {
                    float4 place = _LightPlaces[l];
                    float2 offset = place.xy - position;
                    float distance = length(offset);
                    if (distance > place.w) continue;

                    float2 direction = offset / max(distance, 1e-3);
                    float2 across = float2(-direction.y, direction.x);
                    float visible = 0;
                    // Rays to different parts of the lamp give soft shadows, wider further from what casts them.
                    for (int r = 0; r < RAYS_PER_LIGHT; r++)
                    {
                        float spot = (r + Jitter(pixel, r * 7 + l * 3)) / RAYS_PER_LIGHT * 2 - 1;
                        visible += Transmittance(position, place.xy + across * spot * place.z, place.z + 0.35,
                            LIGHT_STEPS, Jitter(pixel, r * 11 + l * 5 + 17));
                    }
                    visible /= RAYS_PER_LIGHT;

                    float edge = distance / place.w;
                    edge = saturate(1 - edge * edge * edge * edge);
                    float3 light = _LightColours[l].rgb * exp(-_WaterAbsorb.rgb * distance)
                        * (visible * edge * edge / (1 + distance * distance * 0.045));
                    float strength = Luminance(light);
                    total += light;
                    towards += direction * strength * saturate(distance * 2);
                    weight += strength;
                }

                // The sun: one ray up along the beam. Murky water spreads it a little, which softens the shadows.
                float2 sunDirection = normalize(_Sun.xy - position);
                float spread = (Jitter(pixel, 53) - 0.5) * 0.16;
                float2 sunRay = normalize(sunDirection + float2(sunDirection.y, -sunDirection.x) * spread);
                float depth = _Sun.z - position.y;
                float reach = min(26, max(depth, 0) / sunDirection.y);
                float sunVisible = Transmittance(position, position + sunRay * reach, 0, SUN_STEPS, Jitter(pixel, 29));
                // Rock higher up than what is on the screen shades too.
                float daylight = _HasLevel > 0.5 ? saturate(SampleLevel(position).g) : 1;
                sunVisible *= daylight;
                // Most of the light between the beams comes from the whole surface, so it gets around things.
                float sky = SKY_LIGHT * lerp(1, sunVisible, 0.55) * lerp(0.02, 1, daylight);
                float3 sun = SunColour(depth) * (sky + Beams(SurfaceCrossing(position), depth) * sunVisible);
                total += sun;
                towards += sunDirection * Luminance(sun);
                weight += Luminance(sun);

                // Light that bounced off something nearby and carries its colour.
                float3 bounced = 0;
                for (int b = 0; b < BOUNCE_RAYS; b++)
                {
                    float angle = (b + Jitter(pixel, b * 13 + 41)) / BOUNCE_RAYS * TWO_PI;
                    float2 direction;
                    sincos(angle, direction.y, direction.x);
                    float through = 1;
                    float travelled = 0.15 + 0.35 * Jitter(pixel, b * 5 + 3);
                    float stride = 0.45;
                    for (int s = 0; s < BOUNCE_STEPS; s++)
                    {
                        float2 at = position + direction * travelled;
                        float4 found = SAMPLE_TEXTURE2D_LOD(_Occluders, sampler_LinearClamp, WorldToTrace(at), s * 0.6);
                        float blocks = 1 - exp(-found.a * 2 * stride * 2.5);
                        float2 before = (at - _PreviousTraceArea.xy) / _PreviousTraceArea.zw;
                        float3 there = SAMPLE_TEXTURE2D_LOD(_History, sampler_LinearClamp, before, 0).rgb;
                        bounced += there * (found.rgb / max(found.a, 0.02)) * blocks * through * _KeepHistory;
                        through *= 1 - blocks;
                        travelled += stride;
                        stride *= 1.5;
                    }
                }
                total += min(bounced / BOUNCE_RAYS, 4) * _BounceStrength;

                if (_HasLevel > 0.5)
                {
                    // Nothing shines inside rock. Otherwise light would bounce back and forth in there for ever.
                    float buried = max(-SampleLevel(position).r - 0.2, 0);
                    total *= exp(-buried * 2.5);
                }

                Traced output;
                output.light = float4(total, sunVisible);
                output.direction = towards / weight;
                return output;
            }
            ENDHLSL
        }

        // 1: blends with earlier frames, which removes the noise. Old light that no longer fits is held back.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Accumulate

            Traced Accumulate(Varyings input)
            {
                float4 sum = 0, squares = 0;
                float2 direction = 0;
                float total = 0;
                for (int y = -1; y <= 1; y++)
                for (int x = -1; x <= 1; x++)
                {
                    float2 uv = input.uv + float2(x, y) * _TraceTexel.xy * 1.5;
                    float4 near = SAMPLE_TEXTURE2D_LOD(_Current, sampler_LinearClamp, uv, 0);
                    float share = exp(-0.5 * (x * x + y * y));
                    sum += near * share;
                    squares += near * near * share;
                    direction += SAMPLE_TEXTURE2D_LOD(_CurrentDirection, sampler_LinearClamp, uv, 0).xy * share;
                    total += share;
                }
                float4 mean = sum / total;
                float4 spread = sqrt(max(squares / total - mean * mean, 0)) * 1.25 + 0.004;
                direction /= total;

                float2 position = _TraceArea.xy + input.uv * _TraceArea.zw;
                float2 before = (position - _PreviousTraceArea.xy) / _PreviousTraceArea.zw;
                bool isKnown = all(before > 0) && all(before < 1);
                float keep = isKnown ? 0.88 * _KeepHistory : 0;
                float4 history = SAMPLE_TEXTURE2D_LOD(_History, sampler_LinearClamp, before, 0);
                history = clamp(history, mean - spread, mean + spread);
                float2 historyDirection = SAMPLE_TEXTURE2D_LOD(_HistoryDirection, sampler_LinearClamp, before, 0).xy;

                Traced output;
                output.light = lerp(mean, history, keep);
                output.direction = lerp(direction, historyDirection, keep);
                return output;
            }
            ENDHLSL
        }

        // 2: a wide blur for things far behind.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Soften

            half4 Soften(Varyings input) : SV_Target
            {
                float4 sum = 0;
                float total = 0;
                const float reach = 1.1; // World units
                for (int i = 0; i < 24; i++)
                {
                    float radius = sqrt((i + 0.5) / 24);
                    float2 offset;
                    sincos(i * 2.399963, offset.y, offset.x);
                    float share = exp(-radius * radius * 1.5);
                    sum += SAMPLE_TEXTURE2D_LOD(_Current, sampler_LinearClamp, input.uv + offset * radius * reach / _TraceArea.zw, 0) * share;
                    total += share;
                }
                return sum / total;
            }
            ENDHLSL
        }

        // 3: the water itself, in front of everything: glow around lamps, sun beams and drifting specks.
        Pass
        {
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Water

            float4 _ViewArea;
            float4 _WaterTint;
            float _Scattering;
            float _BeamStrength;
            float _SpeckStrength;

            float2 Hash2(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yzx + 33.33);
                return frac((q.xx + q.yz) * q.zy);
            }

            // Marine snow: one speck in some of the cells of a slowly drifting grid.
            float Specks(float2 position, float cell, float drift, float seed)
            {
                position += float2(sin(_WaterTime * 0.11 + seed) * 1.7, _WaterTime * drift);
                float2 grid = position / cell;
                float2 id = floor(grid);
                float2 random = Hash2(id + seed * 17.3);
                float2 wander = 0.18 * float2(sin(_WaterTime * 0.5 + random.x * 40), cos(_WaterTime * 0.4 + random.y * 40));
                float2 offset = (frac(grid) - 0.25 - random * 0.5 - wander) * cell;
                float size = lerp(0.018, 0.05, random.y);
                float speck = exp(-dot(offset, offset) / (size * size));
                return speck * step(0.45, frac(random.x * 7.7)) * lerp(0.4, 1, random.x);
            }

            half4 Water(Varyings input) : SV_Target
            {
                float2 position = _ViewArea.xy + input.uv * _ViewArea.zw;
                float2 uv = WorldToTrace(position);
                float4 traced = SAMPLE_TEXTURE2D_LOD(_TracedLight, sampler_LinearClamp, uv, 0);
                float3 soft = SAMPLE_TEXTURE2D_LOD(_TracedLightSoft, sampler_LinearClamp, uv, 0).rgb;

                float3 water = lerp(traced.rgb, soft, 0.35) * _WaterTint.rgb * _Scattering;

                float depth = _Sun.z - position.y;
                float beams = Beams(SurfaceCrossing(position), depth);
                water += SunColour(depth) * beams * traced.a * _BeamStrength;

                // Specks near and far drift past at different speeds.
                float2 centre = _ViewArea.xy + _ViewArea.zw * 0.5;
                float specks = Specks(position, 1.3, 0.05, 1)
                    + Specks(centre * 0.75 + (position - centre) * 1.15, 1.1, 0.035, 2) * 0.6
                    + Specks(centre * 0.5 + (position - centre) * 1.4, 0.9, 0.02, 3) * 0.35;
                water += min(traced.rgb, 3) * specks * _SpeckStrength;

                // No water in the air.
                if (_Sky.y > 0.5) water *= saturate((WaveHeight(position.x) - position.y) * 5);

                // A little noise hides the bands that dark gradients would show.
                float dither = frac(52.9829189 * frac(dot(input.positionCS.xy, float2(0.06711056, 0.00583715)))) - 0.5;
                water += dither / 255.0;
                return half4(max(water, 0), 0);
            }
            ENDHLSL
        }
    }
}
