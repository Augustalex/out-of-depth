// Every sprite in the game: lit by the light traced through the water, and blocking that light itself.
Shader "Light Snack/Water Sprite"
{
    Properties
    {
        _MainTex("Sprite", 2D) = "white" {}
        _Density("Light it blocks per unit", Range(0, 2)) = 0.3
        _Rim("Edge light", Range(0, 3)) = 0.9
        _RimWidth("Edge width", Range(0, 0.5)) = 0.10
        _Emission("Glow of its own", Float) = 0
        [Toggle(_BACKDROP)] _Backdrop("Far behind", Float) = 0
        _Response("Brightness", Range(0, 2)) = 1
        [Toggle(_BULGE)] _Bulge("Can bulge", Float) = 0
        [HideInInspector] _BulgeA("Centre, radius, strength", Vector) = (0,0,1,0)
        [HideInInspector] _BulgeB("Centre, radius, strength", Vector) = (0,0,1,0)
        [HideInInspector] _Color("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        #include "WaterLighting.hlsl"
        #pragma multi_compile_instancing
        #pragma multi_compile _ SKINNED_SPRITE
        #pragma shader_feature_local_fragment _BULGE

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _BulgeA, _BulgeB;
            float _Density, _Rim, _RimWidth, _Emission, _Response;
        CBUFFER_END

        struct Attributes
        {
            float3 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            half4 colour : COLOR;
            UNITY_SKINNED_VERTEX_INPUTS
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
            UNITY_SKINNED_VERTEX_COMPUTE(input);
            input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
            float3 positionWS = TransformObjectToWorld(input.positionOS);
            output.positionCS = TransformWorldToHClip(positionWS);
            output.positionWS = positionWS.xy;
            output.uv = input.uv;
            output.colour = input.colour * _Color * unity_SpriteColor;
            return output;
        }

        // Magnifies the drawing around a place, so it swells there. The sprite needs room around the drawing.
        float2 Swell(float2 uv, float4 bulge)
        {
            float2 offset = uv - bulge.xy;
            float near = saturate(1 - dot(offset, offset) / (bulge.z * bulge.z));
            return bulge.xy + offset * (1 - bulge.w * near * near);
        }

        float2 DrawnAt(float2 uv)
        {
            #if defined(_BULGE)
            return Swell(Swell(uv, _BulgeA), _BulgeB);
            #else
            return uv;
            #endif
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma shader_feature_local_fragment _BACKDROP

            // How much of the outline faces the light: the sprite is there, but not one step closer to the light.
            float FindRim(Varyings input, float2 direction, float alpha)
            {
                float2 worldX = ddx(input.positionWS), worldY = ddy(input.positionWS);
                float2 uvX = ddx(input.uv), uvY = ddy(input.uv);
                float area = worldX.x * worldY.y - worldX.y * worldY.x;
                float2 pixels = float2(direction.x * worldY.y - direction.y * worldY.x,
                    direction.y * worldX.x - direction.x * worldX.y) / (abs(area) > 1e-9 ? area : 1e-9);
                float2 step = (uvX * pixels.x + uvY * pixels.y) * _RimWidth;
                float outside = 1 - SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + step, 0).a;
                float further = 1 - SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, input.uv + step * 0.5, 0).a;
                return alpha * (outside + further) * 0.5;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                input.uv = DrawnAt(input.uv);
                half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 colour = sprite * input.colour;
                #if defined(_BACKDROP)
                colour.rgb *= SampleSoftWaterLight(input.positionWS) * _Response;
                #else
                WaterLight light = SampleWaterLight(input.positionWS);
                float rim = FindRim(input, light.direction, sprite.a);
                colour.rgb = colour.rgb * light.colour * _Response * (1 + rim * _Rim) + colour.rgb * _Emission;
                #endif
                return colour;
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

            // rgb: the light it reflects, a: how strongly it blocks (half the density, to fit in 0 to 1).
            half4 Fragment(Varyings input) : SV_Target
            {
                half4 colour = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, DrawnAt(input.uv)) * input.colour;
                float blocks = colour.a * saturate(_Density * 0.5);
                return half4(colour.rgb * blocks, blocks);
            }
            ENDHLSL
        }
    }
}
