// The rock of a level, painted with strokes from the original rocks. Drawn on one sheet over the whole view, from
// the distance to the edge of the rock.
Shader "Light Snack/Terrain"
{
    Properties
    {
        _Paint("Paint and its bumps", 2D) = "gray" {}
        _PaintSize("World units for one tile", Float) = 21
        _Moss("Moss", Color) = (0.30, 0.44, 0.14, 1)
        _Response("Brightness", Range(0, 3)) = 1.15
        _Depth("How deep the light sinks in", Float) = 2.2
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WaterLighting.hlsl"
        #include "LevelShape.hlsl"

        TEXTURE2D(_Paint);
        SAMPLER(sampler_Paint);
        float _PaintSize, _Response, _Depth;
        half4 _Moss;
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

        // Distance into the rock, with the edge chipped by the paint. Too little to notice when bumping into it.
        float Depth(float2 positionWS, float paint)
        {
            return -SampleLevel(positionWS).r + (paint - 0.5) * 0.22;
        }

        half3 Paint(float2 positionWS)
        {
            return SAMPLE_TEXTURE2D(_Paint, sampler_Paint, positionWS / _PaintSize).rgb;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 position = input.positionWS;
                half3 paint = Paint(position);
                float depth = Depth(position, paint.r);
                float edge = max(fwidth(depth), 0.02);
                float alpha = saturate(depth / edge + 0.5);
                clip(alpha - 0.004);

                float2 outwards = LevelSlope(position, 0.8);
                float2 wide = LevelSlope(position, 2.5);
                float inside = max(depth, 0);
                // Light doesn't get into rock, so it is read from the water just outside and sinks in a little.
                float2 surface = position + normalize(outwards + 1e-4) * (inside + 0.45);
                WaterLight light = SampleWaterLight(surface);

                float2 bump = (paint.gb - 0.5) * 1.1;
                float roundness = exp(-inside * 0.55);
                float3 normal = normalize(float3(wide * roundness * 1.1 + bump, 0.75));
                float3 lit = ShadeInWater(light, normal, 0.35) * _Response;

                // As in the drawings: strokes of light green on top, dark underneath and black deep inside.
                float facingUp = saturate(wide.y * 0.75 + 0.45 + (paint.r - 0.5) * 0.9);
                float stroke = smoothstep(0.28, 0.75, paint.r * 0.75 + facingUp * 0.42 - inside * 0.035);
                half3 dark = _RockColour.rgb * half3(0.09, 0.13, 0.14);
                half3 colour = lerp(dark, _RockColour.rgb, stroke * lerp(0.3, 1, facingUp));
                float moss = saturate((wide.y - 0.42) * 3) * smoothstep(1.7, 0.1, inside + (paint.r - 0.5) * 2.2);
                colour = lerp(colour, _Moss.rgb * (0.45 + paint.r), moss * 0.85);

                float sink = exp(-inside / _Depth) * lerp(1, 0.75, saturate(inside));
                half3 shown = colour * lit * sink;
                // Never quite black near the edge, so passages can be made out in the dark.
                float outline = exp(-inside * 1.3);
                shown += _RockColour.rgb * outline * (0.010 + 0.016 * paint.r);
                return half4(shown, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "WaterOccluder" }
            Blend One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                float depth = -SampleLevel(input.positionWS).r;
                float alpha = saturate(depth / max(fwidth(depth), 0.05) + 0.5);
                float2 wide = LevelSlope(input.positionWS, 1.5);
                half3 colour = _RockColour.rgb * lerp(0.12, 0.5, saturate(wide.y * 0.7 + 0.4));
                return half4(colour * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
