// Lines and rings that shine by themselves.
Shader "Light Snack/Glow Line"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Blend SrcAlpha One, Zero One

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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

            half4 Fragment(Varyings input) : SV_Target
            {
                half across = 1 - abs(input.uv.y * 2 - 1);
                return half4(input.colour.rgb * 1.4, input.colour.a * smoothstep(0, 0.9, across));
            }
            ENDHLSL
        }
    }
}
