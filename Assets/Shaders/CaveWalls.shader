// What is seen behind the water in a level: rock walls further and further away, shaped after the cave itself, and
// open sea where there is no cave.
Shader "Light Snack/Cave Walls"
{
    Properties
    {
        _Paint("Paint and its bumps", 2D) = "gray" {}
        _Response("Brightness", Range(0, 3)) = 0.55
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WaterLighting.hlsl"
            #include "Sunlight.hlsl"
            #include "LevelShape.hlsl"

            TEXTURE2D(_Paint);
            SAMPLER(sampler_Paint);
            float _Response;
            half4 _RockColour;
            half4 _DeepColour;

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

            // One wall. Seen from the camera, it moves slower the further away it is, and its opening is wider.
            void AddWall(inout half3 colour, float2 position, float2 eye, float away, float opening, float shift, half3 light)
            {
                float2 there = eye + (position - eye) * away + shift * float2(3.1, 1.7);
                half3 paint = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, there / (17 * away) + shift).rgb;
                float free = SampleLevel(there).r - opening + (paint.r - 0.5) * 1.3;
                float wall = smoothstep(0.35, -0.35, free);
                float2 slope = LevelSlope(there, 3);
                float top = saturate(slope.y * 0.5 + 0.35 + (paint.r - 0.5) * 1.4);
                float rim = exp(-max(-free, 0) * 0.35);
                half3 rock = _RockColour.rgb * lerp(0.12, 0.55, top * paint.r * 1.5);
                // Water in between takes the light and the colour away.
                half3 seen = rock * light * lerp(0.4, 1, rim) * _Response / away;
                colour = lerp(colour, seen, wall);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 position = input.positionWS;
                float2 eye = _WorldSpaceCameraPos.xy;
                float2 level = SampleLevel(position);
                half3 light = SampleSoftWaterLight(position);
                float depth = max(_LevelSize.z - position.y, 0);

                // Open water, lighter towards the surface where daylight reaches.
                half3 sea = _DeepColour.rgb * (0.004 + 0.16 * level.g * exp(-depth * 0.013) * saturate(_Sun.w));
                half3 colour = sea + _DeepColour.rgb * light * 0.035;
                AddWall(colour, position, eye, 1.9, 7, 0.61, light * 0.7 + sea * 2);
                AddWall(colour, position, eye, 1.4, 3.4, 0.27, light + sea * 2);
                AddWall(colour, position, eye, 1.14, 1.1, 0.0, light * 1.25 + sea * 2);
                return half4(colour, 1);
            }
            ENDHLSL
        }
    }
}
