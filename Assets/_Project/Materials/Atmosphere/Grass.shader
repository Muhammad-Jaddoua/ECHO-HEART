// Instanced grass and flowers: matches the painted ground at the root, glows at the tips, rolls in wind gusts and
// parts around characters. GrassField draws it.
Shader "Echoheart/Grass"
{
    Properties
    {
        _BaseColor ("Colour", Color) = (0.3, 0.55, 0.15, 1)
        _Flower ("Is flower", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+5" }
        Cull Off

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
            #pragma multi_compile_fog
            #include "EchoPaint.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Flower;
            CBUFFER_END

            float4 _EchoWindDirection;
            float _EchoWindStrength;
            float4 _EchoBenders[8];
            half4 _EchoGrass;        // rgb: tint of the tips, a: how strongly it applies
            half4 _EchoGrassGlow;    // light the tips give off at night
            float _EchoGrassHeight;
            float _EchoGrassRange;
            float _EchoFlowers;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 root : TEXCOORD1;
                float3 data : TEXCOORD2;  // height fraction, petal marker, gust
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                float height = input.uv.y;

                float fade = saturate((_EchoGrassRange - distance(root, GetCameraPositionWS())) / 14.0);
                float grow = _EchoGrassHeight * fade;
                if (_Flower > 0.5) grow = fade * step(frac(root.x * 7.31 + root.z * 3.17), _EchoFlowers);
                world = root + (world - root) * float3(saturate(grow * 4.0), grow, saturate(grow * 4.0));

                float3 wind = float3(_EchoWindDirection.x, 0, _EchoWindDirection.z);
                float gust = EchoNoise(float3(root.x * 0.09 - wind.x * _Time.y * 0.8, 0, root.z * 0.09 - wind.z * _Time.y * 0.8));
                gust = smoothstep(0.35, 0.75, gust);
                float phase = dot(root.xz, float2(1.7, 2.3));
                float sway = sin(_Time.y * 2.2 + phase) * 0.5 + sin(_Time.y * 4.1 + phase * 1.9) * 0.22;
                float3 offset = wind * ((sway + gust * 2.6) * _EchoWindStrength * 0.8);

                for (int i = 0; i < 8; i++)
                {
                    float3 away = root - _EchoBenders[i].xyz;
                    if (abs(away.y) > 2.0) continue;
                    away.y = 0;
                    float distance_ = length(away);
                    float near = saturate(1.0 - distance_ / (max(_EchoBenders[i].w, 0.01) * 1.15));
                    offset += (away / max(distance_, 0.05)) * (near * 0.55);
                    offset.y -= near * 0.18;
                }

                float bend = height * height * saturate(grow * 2.0);
                world += offset * bend;
                world.y -= dot(offset.xz, offset.xz) * bend * 0.35;

                output.positionWS = world;
                output.root = root;
                output.data = float3(height, input.uv.x, gust);
                output.positionCS = TransformWorldToHClip(world);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float height = input.data.x;
                float3 up = float3(0, 1, 0);
                half3 ground = _Flower > 0.5 ? half3(0.12, 0.28, 0.06) : _BaseColor.rgb;
                // Sampled at the root so each blade picks up the same patches as the ground under it.
                half3 albedo = EchoSurface(ground, input.root, up);
                half3 tip = albedo * half3(2.35, 2.10, 1.05) + half3(0.045, 0.060, 0.0);
                tip = lerp(tip, _EchoGrass.rgb, _EchoGrass.a);
                tip = lerp(tip, _EchoRegionGrass.rgb, _EchoRegionGrass.a * EchoRegionMask(input.root));
                albedo = lerp(albedo * 0.92, tip, height * height);
                albedo *= 1.0 + input.data.z * height * 0.28; // the pale wave a gust sends across a field
                half3 glow = _EchoGrassGlow.rgb * pow(height, 4.0) * (0.5 + 0.5 * input.data.z);

                if (input.data.y > 1.5)
                {
                    bool middle = input.data.y > 2.5;
                    albedo = middle ? half3(1.0, 0.72, 0.12) : _BaseColor.rgb;
                    glow = _BaseColor.rgb * (_EchoGrassGlow.r + _EchoGrassGlow.g + _EchoGrassGlow.b) * 0.5;
                }

                half3 color = EchoShade(albedo, input.positionWS, up, input.positionCS, input.fog, 0.75 * height);
                return half4(color + glow, 1);
            }
            ENDHLSL
        }
    }
}
