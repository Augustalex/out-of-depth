// Plants that sway in the current. The further from the root, the more they move. They let light through.
Shader "Light Snack/Plant"
{
    Properties
    {
        _MainTex("Sprite", 2D) = "white" {}
        _Sway("How far the tip moves", Float) = 0.25
        _Tall("Height with full sway", Float) = 3
        _Emission("Glow of its own", Float) = 0
        _Response("Brightness", Range(0, 2)) = 1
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            #include "WaterLighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4 _Disturbance; // Where the player is, and how fast it swims.

            CBUFFER_START(UnityPerMaterial)
                float _Sway, _Tall, _Emission, _Response;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 colour : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 colour : COLOR;
                float2 uv : TEXCOORD0;
                float2 positionWS : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                float reach = abs(input.positionOS.y);
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                float3 world = TransformObjectToWorld(input.positionOS);
                float root = TransformObjectToWorld(float3(0, 0, 0)).x;
                float bend = pow(saturate(reach / _Tall), 1.5);
                float wave = sin(_Time.y * 0.9 + root * 0.35 - reach * 0.45) + 0.45 * sin(_Time.y * 1.9 + root * 0.8 - reach * 0.7);
                world.x += wave * bend * _Sway;
                float2 near = world.xy - _Disturbance.xy;
                world.x += bend * _Disturbance.z * 0.16 * exp(-dot(near, near) * 0.12);
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world.xy;
                output.uv = input.uv;
                output.colour = input.colour * unity_SpriteColor;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.colour;
                WaterLight light = SampleWaterLight(input.positionWS);
                float pulse = 0.8 + 0.2 * sin(_Time.y * 1.3 + input.positionWS.x * 0.4);
                colour.rgb = colour.rgb * light.colour * _Response + colour.rgb * _Emission * pulse;
                return colour;
            }
            ENDHLSL
        }
    }
}
