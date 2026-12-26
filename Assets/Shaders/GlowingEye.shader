// A burning eye with a slit pupil, a heavy brow and a halo in the murky water. Brighter than white, so it blooms.
Shader "Light Snack/Glowing Eye"
{
    Properties
    {
        [HDR] _Core("Core", Color) = (6, 3.6, 0.9, 1)
        [HDR] _Edge("Edge", Color) = (4.2, 0.55, 0.05, 1)
        [HDR] _Halo("Halo", Color) = (0.30, 0.036, 0.006, 1)
        [HideInInspector] _Glow("Glow", Float) = 1
        [HideInInspector] _Squint("Squint", Float) = 0.2
        [HideInInspector] _Look("Look", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // The quad reaches this many eye sizes out, to make room for the halo.
            #define REACH 10.0

            float4 _Core, _Edge, _Halo, _Look;
            float _Glow, _Squint;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 place : TEXCOORD0;
            };

            Varyings Vertex(float3 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.place = uv * REACH;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.place;
                float radius = length(p);
                float pixel = fwidth(radius) + 0.02;

                // The brow slants down towards the snout, which reads as angry.
                float brow = 1 - _Squint * 1.6 - 0.55 * p.x - p.y;
                float lower = p.y + 0.80 - _Squint * 0.5 + 0.10 * p.x;
                float opening = saturate(brow / pixel * 0.7) * saturate(lower / pixel * 0.7);
                float ball = saturate((1 - radius) / pixel) * opening;

                float2 q = p - _Look.xy;
                float iris = saturate(1 - length(q) * 0.85);
                float slit = abs(q.x) + 0.10 * q.y * q.y - 0.13 * saturate(1.05 - abs(q.y));
                float pupil = saturate(slit / pixel);
                float3 colour = lerp(_Edge.rgb, _Core.rgb, iris * iris);
                float angle = atan2(q.y, q.x);
                colour *= 0.82 + 0.18 * sin(angle * 23) * sin(angle * 9 + 1.3);
                colour *= lerp(0.015, 1, pupil);

                float fall = max(radius - 0.6, 0);
                float halo = (exp(-fall * 1.1) * 1.4 + exp(-fall * 0.42) * 0.35) * smoothstep(REACH, REACH * 0.5, radius);
                halo *= lerp(0.55, 1, saturate(brow + 0.6));

                float shade = saturate((1.18 - radius) / 0.18) * 0.85 * saturate(_Glow * 2);
                float3 light = colour * ball * _Glow + _Halo.rgb * halo * _Glow * (1 - ball);
                return half4(light, shade);
            }
            ENDHLSL
        }
    }
}
