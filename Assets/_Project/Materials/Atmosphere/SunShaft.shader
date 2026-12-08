// One soft additive beam of light with moving streaks. SunShafts places and tints them.
Shader "Echoheart/SunShaft"
{
    Properties
    {
        _Color ("Colour (alpha = strength)", Color) = (1, 0.9, 0.62, 0.3)
        _Seed ("Seed", Float) = 0
        _SoftDistance ("Soft blend into surfaces", Float) = 2.5
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Seed;
                float _SoftDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float eyeDepth : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.uv = input.uv;
                output.eyeDepth = -positions.positionVS.z;
                output.fog = ComputeFogFactor(positions.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.uv.x;
                float side = saturate(1.0 - abs(x * 2.0 - 1.0));
                side = side * side * (3.0 - 2.0 * side);
                float time = _Time.y * 0.12;
                float streaks = 0.55 + 0.3 * sin(x * 17.0 + _Seed + time * 3.0) + 0.15 * sin(x * 41.0 - _Seed * 2.0 - time * 5.0);
                float vertical = smoothstep(0.0, 0.22, input.uv.y) * (1.0 - smoothstep(0.55, 1.0, input.uv.y));

                float2 screen = input.positionCS.xy / _ScaledScreenParams.xy;
                float scene = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams);
                float soft = saturate((scene - input.eyeDepth) / _SoftDistance);

                half alpha = _Color.a * side * streaks * vertical * soft;
                // Fade toward black in fog, because the beam is added on top of the scene.
                half3 color = MixFogColor(_Color.rgb, half3(0, 0, 0), input.fog);
                return half4(color, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
