// The air above the sea: a painted sky with clouds and a low sun or moon, the sea out to the horizon, and the edge of
// the water in front. Clear below the surface.
Shader "Light Snack/Sky"
{
    Properties
    {
        _Paint("Paint and its bumps", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "WaterLighting.hlsl"
            #include "Sunlight.hlsl"
            #include "Surface.hlsl"
            #include "LevelShape.hlsl"

            #define HORIZON 1.6
            #define SUN float2(14.5, 5.2)
            #define SUN_SIZE 1.9

            TEXTURE2D(_Paint);
            SAMPLER(sampler_Paint);
            half4 _RockColour;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 positionWS : TEXCOORD0;
            };

            Varyings Vertex(float3 positionOS : POSITION)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS.xy;
                return output;
            }

            float Hash2(float2 p)
            {
                float3 q = frac(p.xyx * 0.1031);
                q += dot(q, q.yzx + 33.33);
                return frac((q.x + q.y) * q.z);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + 1), f.x), f.y);
            }

            float Fbm(float2 p, int layers = 5)
            {
                float sum = 0, size = 0.5;
                for (int i = 0; i < layers; i++)
                {
                    sum += Noise2(p) * size;
                    p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6) + 17.7;
                    size *= 0.5;
                }
                return sum;
            }

            // Dawn, dusk or night, and anything in between.
            float3 Hour(float3 dawn, float3 dusk, float3 night)
            {
                float hour = _Sky.z * 2;
                return SRGBToLinear(hour < 1 ? lerp(dawn, dusk, hour) : lerp(dusk, night, hour - 1));
            }

            void AddClouds(inout float3 colour, float2 place, float shift, float2 stretch, float from, float to, float cover, float3 dark, float3 bright)
            {
                float band = smoothstep(from, from + 2.5, place.y) * smoothstep(to, to - 5, place.y);
                if (band <= 0) return;
                float2 q = (place + float2(shift, 0)) * stretch;
                float2 towardsSun = normalize(SUN - place) * stretch * 1.3;
                float thick = Fbm(q + Fbm(q * 0.7 + 5, 2) * 0.9);
                float next = Fbm(q + towardsSun + Fbm((q + towardsSun) * 0.7 + 5, 2) * 0.9);
                float amount = smoothstep(cover, cover + 0.10, thick * lerp(0.6, 1, band)) * band;
                // Thin in front of the sun.
                amount *= lerp(0.12, 1, smoothstep(SUN_SIZE * 0.8, SUN_SIZE * 2.6, length(SUN - place)));
                float lit = saturate(0.3 + (thick - next) * 5) * (0.45 + 0.55 * exp(-length(SUN - place) * 0.07));
                colour = lerp(colour, lerp(dark, bright, lit), amount * 0.85);
            }

            float3 Air(float2 place, float drift)
            {
                float up = place.y - HORIZON;
                float3 glow = Hour(float3(0.98, 0.72, 0.48), float3(0.84, 0.44, 0.34), float3(0.25, 0.38, 0.44));
                float3 low = Hour(float3(0.55, 0.50, 0.46), float3(0.47, 0.28, 0.37), float3(0.11, 0.21, 0.29));
                float3 middle = Hour(float3(0.20, 0.47, 0.51), float3(0.19, 0.22, 0.36), float3(0.05, 0.12, 0.20));
                float3 high = Hour(float3(0.07, 0.25, 0.33), float3(0.06, 0.10, 0.20), float3(0.02, 0.05, 0.10));
                float3 colour = lerp(glow, low, smoothstep(-0.5, 3.2, up));
                colour = lerp(colour, middle, smoothstep(1.5, 9, up));
                colour = lerp(colour, high, smoothstep(7, 21, up));

                float night = saturate(_Sky.z * 2 - 1);
                float2 cell = place * 1.4 + float2(drift * 0.1, 0), id = floor(cell);
                float2 spot = frac(cell) - 0.2 - 0.6 * float2(Hash2(id), Hash2(id + 31));
                float twinkle = 0.6 + 0.4 * sin(_WaterTime * (1 + Hash2(id + 3) * 2) + Hash2(id) * 40);
                colour += exp(-dot(spot, spot) * 900) * step(0.62, Hash2(id + 7)) * twinkle * saturate(_Sky.z * 1.6 - 0.5) * saturate(up * 0.15) * 0.8;

                float away = length(place - SUN);
                float3 shine = Hour(float3(1, 0.80, 0.52), float3(1, 0.55, 0.36), float3(0.78, 0.88, 0.86));
                colour += shine * (exp(-away * 0.30) * lerp(0.62, 0.12, night) + exp(-away * 0.09) * lerp(0.16, 0.05, night));
                float disc = smoothstep(SUN_SIZE + 0.05, SUN_SIZE - 0.05, away);
                float marks = lerp(1, 0.72 + 0.4 * Noise2(place * 0.9 + 3), night);
                colour = lerp(colour, shine * lerp(2.4, 1.0, night) * marks, disc);

                float3 dark = lerp(low, middle, 0.45) * 0.8;
                AddClouds(colour, place, drift * 0.25 + _WaterTime * 0.05, float2(0.055, 0.17), 3, 25, 0.47, lerp(middle, high, 0.4), lerp(middle, shine, 0.42));
                AddClouds(colour, place, drift * 0.12 + _WaterTime * 0.09 + 40, float2(0.07, 0.42), HORIZON - 1.5, 9, 0.44, dark, lerp(glow, shine, 0.5) * 0.9);
                return colour;
            }

            float3 Sea(float2 place)
            {
                // 0 at the horizon and 1 right behind the waves in front.
                float near = saturate(1 - place.y / HORIZON);
                float3 far = Hour(float3(0.55, 0.49, 0.42), float3(0.44, 0.27, 0.33), float3(0.12, 0.22, 0.28));
                float3 close = Hour(float3(0.10, 0.32, 0.36), float3(0.10, 0.15, 0.25), float3(0.03, 0.08, 0.13));
                float3 colour = lerp(far, close, pow(near, 0.6));
                float scale = 1 / (0.12 + near);
                float streak = Noise2(float2(place.x * 0.8 * scale + _WaterTime * 0.3, near * 26 + _WaterTime * 0.5));
                colour *= 0.85 + 0.3 * streak;
                float path = exp(-abs(place.x - SUN.x) / (1.3 + near * 5));
                float3 shine = Hour(float3(1, 0.78, 0.5), float3(1, 0.5, 0.32), float3(0.6, 0.75, 0.75));
                return colour + shine * path * smoothstep(0.45, 0.85, streak) * lerp(0.9, 0.35, _Sky.z);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 position = input.positionWS;
                float above = position.y - WaveHeight(position.x);
                if (above < -6) return 0;
                float3 shine = Hour(float3(0.95, 0.86, 0.70), float3(0.90, 0.60, 0.52), float3(0.45, 0.62, 0.66));
                float pixel = max(fwidth(position.y), 0.001);

                // What is far away moves along with the view, almost as much sideways and a bit up and down.
                float2 eye = _WorldSpaceCameraPos.xy;
                float2 place = float2(position.x - eye.x, position.y - _Sky.x + 0.35 * (_Sky.x + 9 - eye.y));
                half3 paint = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, (place + float2(eye.x * 0.15, 0)) / 23).rgb;
                float3 colour = place.y > HORIZON ? Air(place, eye.x) : Sea(place);
                colour *= 0.86 + 0.28 * paint.r;

                // Rock that reaches the surface goes on above it as an island.
                float inside = -SampleLevel(float2(position.x, _Sky.x - 1.5)).r;
                float land = min(inside * 0.7, 6) + (Fbm(float2(position.x * 0.45, 3)) - 0.5) * 2.4 * saturate(inside * 0.6);
                float rock = saturate((land - above) / pixel) * step(0, inside);
                float edge = exp(-max(land - above, 0) * 1.6);
                colour = lerp(colour, _RockColour.rgb * lerp(0.05, 0.05 + 0.4 * paint.r, edge) * lerp(1, 0.3, _Sky.z), rock);

                float air = saturate(above / pixel + 0.5);
                float lip = exp(-pow(above / 0.075, 2));
                // Daylight that gets just under the surface.
                float under = exp(min(above, 0) * 0.9) * 0.16 * lerp(1, 0.35, _Sky.z);
                colour = lerp(shine * 0.7, colour, air);
                float alpha = lerp(under, 1, air);
                colour = lerp(colour, shine * 1.05, lip * 0.75);
                alpha = max(alpha, lip * 0.75);
                return half4(colour, alpha);
            }
            ENDHLSL
        }
    }
}
