// Cords and tentacles drawn as lines. Lit by the water, with some glow of their own.
Shader "Light Snack/Ribbon"
{
    Properties
    {
        [NoScaleOffset] _MainTex("Drawn from the top down", 2D) = "white" {}
        _Emission("Glow of its own", Float) = 0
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
            #include "WaterLighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float _Emission;
            CBUFFER_END

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 colour : COLOR; float2 positionWS : TEXCOORD1; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world.xy;
                // A line runs along x, and the picture hangs down.
                output.uv = float2(input.uv.y, 1 - input.uv.x);
                output.colour = input.colour;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.colour;
                WaterLight light = SampleWaterLight(input.positionWS);
                colour.rgb *= light.colour + _Emission;
                return colour;
            }
            ENDHLSL
        }
    }
}
