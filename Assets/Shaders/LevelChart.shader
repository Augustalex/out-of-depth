// The whole level as somebody would draw it with chalk: outlines, hatching inside the rock, and nothing where the
// player hasn't been.
Shader "Light Snack/Level Chart"
{
    Properties
    {
        _MainTex("Unused", 2D) = "white" {}
        _Chalk("Chalk", Color) = (0.914, 0.847, 0.827, 1)
        _Paper("Water", Color) = (0.075, 0.135, 0.175, 1)
        _Stone("Rock", Color) = (0.036, 0.066, 0.09, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_LevelShape);
            SAMPLER(sampler_LevelShape);
            TEXTURE2D(_Explored);
            SAMPLER(sampler_Explored);
            float4 _LevelSize;
            float4 _ChartView; // Centre, and half of the size, in the world.
            float4 _Chalk, _Paper, _Stone;

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                output.colour = input.colour;
                return output;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 world = _ChartView.xy + (input.uv * 2 - 1) * _ChartView.zw;
                float pixel = 2 * _ChartView.w / _ScreenParams.y;
                // An unsteady hand, redrawn a few times a second.
                float beat = floor(_Time.y * 4);
                float2 shaky = world + (float2(Noise(world * 0.13 + beat * 7.1), Noise(world * 0.13 + 40 + beat * 3.7)) - 0.5) * 1.1
                    + (float2(Noise(world * 0.05), Noise(world * 0.05 + 90)) - 0.5) * 3;
                float2 at = (shaky + 0.5) / _LevelSize.xy;
                float free = SAMPLE_TEXTURE2D_LOD(_LevelShape, sampler_LevelShape, at, 0).r;
                float inside = step(0, at.x) * step(at.x, 1) * step(0, at.y) * step(at.y, 1);
                free = lerp(-20, free, inside);

                float dust = Noise(world / pixel * 0.55) * 0.6 + Noise(world / pixel * 0.17) * 0.4;
                float open = smoothstep(-pixel, pixel, free);
                float3 colour = lerp(_Stone.rgb, _Paper.rgb, open);
                colour *= 0.94 + 0.12 * Noise(world * 0.07);

                // The outline, thicker where the chalk was pressed harder.
                float press = 1.6 + 1.6 * Noise(world * 0.09 + 13);
                float ink = 1 - smoothstep(press * pixel, (press + 1.4) * pixel, abs(free));
                // Hatching just inside the rock.
                float hatch = abs(frac((world.x + world.y) / (pixel * 11) + Noise(world * 0.2) * 0.3) - 0.5) * 2;
                float band = saturate(1 + free / (pixel * 26)) * step(free, 0);
                ink = max(ink, smoothstep(0.76, 0.95, hatch) * band * 0.5);
                // Ripples along the surface.
                float ripple = abs(world.y - _LevelSize.z - sin(world.x * 0.35 + _Time.y) * 0.6);
                ink = max(ink, (1 - smoothstep(pixel * 1.5, pixel * 3, ripple)) * open);
                ink *= smoothstep(0.12, 0.5, dust + 0.12);
                colour = lerp(colour, _Chalk.rgb, ink * 0.9);
                if (world.y > _LevelSize.z + 0.5) colour = lerp(colour, _Paper.rgb * 1.6, 0.6);

                float seen = SAMPLE_TEXTURE2D(_Explored, sampler_Explored, (world + 0.5) / _LevelSize.xy).r * inside;
                float edge = smoothstep(0.25, 0.6, seen + (Noise(world * 0.25) - 0.5) * 0.3);
                float3 unknown = _Stone.rgb * (0.75 + 0.3 * Noise(world * 0.05));
                colour = lerp(unknown, colour, edge);
                float2 corner = input.uv * 2 - 1;
                colour *= 1 - 0.35 * dot(corner * corner, corner * corner) * 0.5;
                return half4(colour, input.colour.a);
            }
            ENDHLSL
        }
    }
}
