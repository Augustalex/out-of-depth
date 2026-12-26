// Draws the pieces of the big fish. A flat drawing becomes two shells, pushed apart by its shape map, and the
// trunk is also bent along the spine.
Shader "Light Snack/Big Fish Skin"
{
    Properties
    {
        [HideInInspector] _MainTex("Colour", 2D) = "white" {}
        [HideInInspector] _ShapeTex("Shape", 2D) = "black" {}
        _Inside("Inside colour", Color) = (0.05, 0.012, 0.012, 1)
        _Wrap("Soft light", Range(0, 1)) = 0.25
        _Rim("Edge light", Range(0, 4)) = 1.4
        _Density("Light it blocks per unit", Range(0, 2)) = 0.45
        [Toggle(_BENT)] _Bent("Bend along the spine", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "WaterLighting.hlsl"
        #pragma shader_feature_local_vertex _BENT

        #define SPINE_SAMPLES 32
        #define NECK float2(1.30, 0.12)
        #define BODY_LENGTH 3.80

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);
        TEXTURE2D(_ShapeTex);
        SAMPLER(sampler_ShapeTex);
        half4 _Inside;
        float _Wrap, _Rim, _Thickness, _Density;
        float4 _SpineCentres[SPINE_SAMPLES];
        float4 _SpineUps[SPINE_SAMPLES];
        float4 _Lump; // Place along the body, size and glow of something swallowed.

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            float3 forward : TEXCOORD1;
            float3 up : TEXCOORD2;
            float3 across : TEXCOORD3;
            float2 positionWS : TEXCOORD4;
            float3 lump : TEXCOORD5; // How close, how far above or below the middle, and how much of it can show.
        };

        // The fish sorts its own pieces by depth. They are squeezed into a thin slice at the very back, so
        // sprites drawn later still cover the fish as usual.
        float4 ToClip(float3 positionWS)
        {
            float4 clip = TransformWorldToHClip(positionWS);
            float depth = saturate(0.5 + positionWS.z / 120.0);
            #if UNITY_REVERSED_Z
            clip.z = lerp(0.02, 0.001, depth) * clip.w;
            #else
            clip.z = lerp(0.96, 0.998, depth) * clip.w;
            #endif
            return clip;
        }

        Varyings Vertex(Attributes input)
        {
            Varyings output;
            float side = input.positionOS.z;
            float bulge = SAMPLE_TEXTURE2D_LOD(_ShapeTex, sampler_ShapeTex, input.uv, 0).r * _Thickness * side;
            float scale = length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20));

            output.lump = 0;
            #if defined(_BENT)
            float along = (NECK.x - input.positionOS.x) / BODY_LENGTH;
            float away = (along - _Lump.x) / 0.085;
            // Nothing shows at the neck, which sits behind the head.
            float behindHead = smoothstep(0.03, 0.14, along);
            float swell = exp(-away * away) * behindHead;
            output.lump = float3(away, (input.positionOS.y - NECK.y) / 0.2, behindHead);
            input.positionOS.y = NECK.y + (input.positionOS.y - NECK.y) * (1 + _Lump.y * swell);
            bulge *= 1 + _Lump.y * swell;
            float distance = (NECK.x - input.positionOS.x) / BODY_LENGTH * (SPINE_SAMPLES - 1);
            int i = clamp((int)floor(distance), 0, SPINE_SAMPLES - 2);
            float t = distance - i;
            float3 centre = lerp(_SpineCentres[i].xyz, _SpineCentres[i + 1].xyz, t);
            output.forward = normalize(_SpineCentres[i].xyz - _SpineCentres[i + 1].xyz);
            output.up = normalize(lerp(_SpineUps[i].xyz, _SpineUps[i + 1].xyz, saturate(t)));
            output.across = cross(output.forward, output.up);
            float3 positionWS = centre + (output.up * (input.positionOS.y - NECK.y) + output.across * bulge) * scale;
            #else
            float3 positionWS = TransformObjectToWorld(float3(input.positionOS.xy, bulge));
            output.forward = normalize(TransformObjectToWorldDir(float3(1, 0, 0)));
            output.up = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
            output.across = normalize(TransformObjectToWorldDir(float3(0, 0, 1)));
            #endif
            output.across *= side;
            output.positionCS = ToClip(positionWS);
            output.uv = input.uv;
            output.positionWS = positionWS.xy;
            return output;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(colour.a - 0.08);

                float3 shape = SAMPLE_TEXTURE2D(_ShapeTex, sampler_ShapeTex, input.uv).rgb;
                float2 slope = shape.gb * 2 - 1;
                float3 surface = float3(slope, sqrt(saturate(1 - dot(slope, slope))));
                float3 normal = normalize(input.forward * surface.x + input.up * surface.y + input.across * surface.z);
                // Surfaces seen from behind are the inside of the head. Flat pieces have no inside.
                bool isInside = shape.r * _Thickness > 0.02 && normal.z > 0.05;
                if (isInside) colour.rgb = _Inside.rgb;
                normal.z = -abs(normal.z);
                float3 towardsViewer = float3(normal.xy, -normal.z);

                WaterLight light = SampleWaterLight(input.positionWS);
                float3 lit = ShadeInWater(light, towardsViewer, _Wrap);
                // Light from behind the edge catches the wet skin.
                float edge = pow(saturate(1 - towardsViewer.z), 3) * saturate(dot(normal.xy, light.direction) + 0.15);
                colour.rgb = colour.rgb * lit + light.colour * edge * _Rim * 0.12 * !isInside;
                // The light of a swallowed bulb shines through the skin.
                float inThroat = _Lump.z * input.lump.z * exp(-1.6 * dot(input.lump.xy, input.lump.xy));
                colour.rgb += inThroat * float3(1.0, 0.36, 0.10) * (0.35 + colour.rgb * 2);
                return colour;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "WaterOccluder" }
            Blend One OneMinusSrcAlpha
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float blocks = colour.a * saturate(_Density * 0.5);
                return half4(colour.rgb * blocks, blocks);
            }
            ENDHLSL
        }
    }
}
