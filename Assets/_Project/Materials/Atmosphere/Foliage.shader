// Lit plant shader: sways with the wind, shakes when something brushes it and bends around characters.
// The globals it reads are written by FoliageWind and FoliageRustle.
Shader "Echoheart/Foliage"
{
    Properties
    {
        _BaseMap ("Base map", 2D) = "white" {}
        _BaseColor ("Base colour", Color) = (1,1,1,1)
        _BackLight ("Light through leaves", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BackLight;
        CBUFFER_END

        #define ECHO_SHAKES 24
        #define ECHO_BENDERS 8
        float4 _EchoWindDirection;
        float _EchoWindStrength;
        float4 _EchoShakes[ECHO_SHAKES];
        float _EchoShakeStrengths[ECHO_SHAKES];
        float4 _EchoBenders[ECHO_BENDERS];

        float3 SwayedPosition(float3 positionOS)
        {
            float3 world = TransformObjectToWorld(positionOS);
            float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
            // Roots stay put; the higher a vertex the more it moves.
            float height = saturate(world.y - root.y);
            if (height <= 0.001) return world;

            float3 wind = float3(_EchoWindDirection.x, 0, _EchoWindDirection.z);
            float phase = dot(root.xz, wind.xz) * 0.35 + dot(root.xz, float2(0.13, 0.21));
            float gust = 0.65 + 0.35 * sin(_Time.y * 0.45 + dot(root.xz, wind.xz) * 0.06);
            float sway = sin(_Time.y * 1.9 - phase) * 0.7 + sin(_Time.y * 3.4 - phase * 1.7) * 0.3;
            float3 offset = wind * ((sway + 0.45) * gust * _EchoWindStrength);
            offset.xz += float2(sin(_Time.y * 5.1 + world.x * 3.0), cos(_Time.y * 4.3 + world.z * 3.0)) * _EchoWindStrength * 0.18;

            for (int i = 0; i < ECHO_SHAKES; i++)
            {
                if (_EchoShakeStrengths[i] <= 0) continue;
                float age = _Time.y - _EchoShakes[i].w;
                if (age < 0 || age > 1.6) continue;
                float3 away = root - _EchoShakes[i].xyz;
                if (abs(away.y) > 1.5) continue;
                away.y = 0;
                float distance = length(away);
                float near = saturate(1.5 - distance);
                if (near <= 0) continue;
                float wobble = exp(-age * 3.2) * sin(age * 22.0);
                offset += (away / max(distance, 0.05)) * (wobble * near * _EchoShakeStrengths[i] * 0.3);
                offset.x += sin(age * 31.0 + world.z * 6.0) * exp(-age * 3.2) * near * 0.05;
            }

            for (int j = 0; j < ECHO_BENDERS; j++)
            {
                float3 away = world - _EchoBenders[j].xyz;
                if (abs(away.y) > 2.0) continue;
                away.y = 0;
                float distance = length(away);
                float radius = max(_EchoBenders[j].w, 0.01);
                float near = saturate(1.0 - distance / radius);
                offset += (away / max(distance, 0.05)) * (near * 0.45);
                offset.y -= near * 0.2;
            }

            return world + offset * height;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "EchoPaint.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                output.positionWS = SwayedPosition(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                float3 normal = normalize(input.normalWS);
                half3 albedo = EchoSurface(base, input.positionWS, normal);
                // A little light comes through leaves when you look toward the sun.
                half3 color = EchoShade(albedo, input.positionWS, normal, input.positionCS, input.fog, _BackLight);
                return half4(color, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 Vert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return TransformWorldToHClip(SwayedPosition(input.positionOS.xyz));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                output.positionCS = TransformWorldToHClip(SwayedPosition(input.positionOS.xyz));
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0);
            }
            ENDHLSL
        }
    }
}
