// Water with rolling ripples, sky reflection, sun glitter and shore foam. A mood can freeze it or turn it to lava.
// uv.x = 1 at the shore, as the island's water mesh is authored.
Shader "Echoheart/PaintedWater"
{
    Properties
    {
        _Foam ("Foam", Color) = (0.86, 0.98, 0.95, 1)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "EchoPaint.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Foam;
            CBUFFER_END

            half4 _EchoWaterShallow, _EchoWaterDeep, _EchoSkyTop, _EchoSkyHorizon;
            float _EchoFrozen, _EchoMolten;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float Ripple(float2 p, float time)
            {
                return EchoNoise(float3(p * 0.45 + float2(time * 0.22, time * 0.10), 0))
                     + EchoNoise(float3(p * 1.15 - float2(time * 0.18, -time * 0.31), 4)) * 0.5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float frozen = max(_EchoFrozen, _EchoRegionCover.y * EchoRegionMask(input.positionWS));
                float time = _Time.y * (1.0 - frozen);
                float h = Ripple(p, time);
                float3 normal = normalize(float3((h - Ripple(p + float2(0.35, 0), time)) * 0.55, 1.0,
                                                 (h - Ripple(p + float2(0, 0.35), time)) * 0.55));
                float shore = saturate(input.uv.x);
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = lerp(0.65, 1.0, sun.shadowAttenuation);

                half3 color = lerp(_EchoWaterDeep.rgb, _EchoWaterShallow.rgb, saturate(shore * 0.95 + (h - 0.75) * 0.28));
                float fresnel = 0.08 + 0.92 * pow(1.0 - saturate(dot(normal, view)), 4.0);
                float3 mirror = reflect(-view, normal);
                half3 sky = lerp(_EchoSkyHorizon.rgb, _EchoSkyTop.rgb, saturate(mirror.y * 1.8));
                color = lerp(color, sky, saturate(fresnel * 0.48));
                color *= shadow;

                float spec = saturate(dot(mirror, sun.direction));
                float glitter = step(0.80, EchoNoise(float3(p * 3.4 + time * 0.7, time * 1.6)));
                color += sun.color * ((pow(spec, 240.0) * 2.5 + pow(spec, 22.0) * glitter * 2.2) * sun.shadowAttenuation);

                // foam: a bright lip at the shore and two thin rings rolling in
                float wobble = (EchoNoise(float3(p * 0.9, time * 0.35)) - 0.5) * 0.12;
                float lip = smoothstep(0.86, 0.97, shore + wobble);
                float rings = smoothstep(0.93, 0.99, sin((shore + wobble) * 34.0 + time * 1.7)) * smoothstep(0.55, 0.88, shore);
                color = lerp(color, _Foam.rgb * shadow, saturate(lip * 0.85 + rings * 0.40) * (1.0 - _EchoMolten));

                if (frozen > 0.001)
                {
                    float crack = abs(EchoNoise(float3(p * 0.28 + EchoNoise(float3(p, 2)) * 0.5, 1)) - 0.5);
                    half3 ice = lerp(half3(0.34, 0.58, 0.74), half3(0.78, 0.89, 0.97), saturate(shore + EchoNoise(float3(p * 0.16, 5)) - 0.35));
                    ice *= sun.color * 0.55 * shadow + 0.45;
                    ice = lerp(ice, half3(0.93, 0.97, 1.0), smoothstep(0.020, 0.0, crack) * 0.8);
                    ice += sky * fresnel * 0.5 + sun.color * pow(spec, 60.0) * 0.8;
                    color = lerp(color, ice, frozen);
                }
                if (_EchoMolten > 0.001)
                {
                    float flow = _Time.y * 0.07;
                    float warp = EchoNoise(float3(p * 0.30 + flow, 0));
                    float vein = abs(EchoNoise(float3(p * 0.22 + warp * 1.4 - flow * 0.6, 3)) - 0.5);
                    float hot = smoothstep(0.16, 0.0, vein) + smoothstep(0.75, 1.0, shore) * 0.6;
                    half3 lava = lerp(half3(0.07, 0.025, 0.02), half3(1.1, 0.20, 0.02), saturate(hot));
                    lava += half3(3.0, 1.35, 0.2) * smoothstep(0.045, 0.0, vein) * (0.75 + 0.25 * sin(_Time.y * 1.3 + warp * 12.0));
                    color = lerp(color, lava, _EchoMolten);
                }

                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
