// Painted sky: gradient, sun or moon, two layers of lit clouds, distant ridges, and for the night themes stars,
// nebula, aurora and falling stars. AtmosphereDirector sets every value from the active mood.
Shader "Echoheart/GradientSky"
{
    Properties
    {
        _Top ("Top", Color) = (0.25, 0.5, 0.85, 1)
        _Horizon ("Horizon", Color) = (0.7, 0.82, 0.88, 1)
        _Bottom ("Bottom", Color) = (0.35, 0.4, 0.42, 1)
        _CloudColor ("Cloud colour", Color) = (1, 0.98, 0.95, 1)
        _CloudAmount ("Cloud amount", Range(0, 1)) = 0.4
        _SunColor ("Sun colour", Color) = (1, 0.95, 0.85, 1)
        _SunDirection ("Sun direction", Vector) = (0.3, 0.7, -0.6, 0)
        _DiscSize ("Sun or moon size", Range(0.5, 6)) = 1
        _Ridges ("Distant ridges (alpha = amount)", Color) = (0.35, 0.45, 0.55, 0.7)
        _Stars ("Stars", Range(0, 1)) = 0
        _Aurora ("Aurora (alpha = amount)", Color) = (0.3, 1, 0.7, 0)
        _Nebula ("Nebula (alpha = amount)", Color) = (0.6, 0.3, 1, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _Bottom, _CloudColor, _SunColor, _Ridges, _Aurora, _Nebula;
                float4 _SunDirection;
                half _CloudAmount, _DiscSize, _Stars;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.direction = positionOS.xyz;
                return output;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 cell = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), f.x),
                            lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                return Noise(p) * 0.52 + Noise(p * 2.3 + 11.0) * 0.27 + Noise(p * 5.1 + 3.0) * 0.14 + Noise(p * 11.0 + 7.0) * 0.07;
            }

            float Stars(float3 direction, float scale, float rarity)
            {
                float3 p = direction * scale;
                float3 cell = floor(p);
                float seed = Hash(cell.xy + cell.z * 17.13);
                if (seed < rarity) return 0;
                float3 centre = cell + 0.5;
                float d = length(p - centre);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * (1.0 + seed * 4.0) + seed * 80.0);
                return smoothstep(0.42, 0.05, d) * twinkle * (0.4 + 2.2 * saturate((seed - rarity) / (1.0 - rarity)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float up = direction.y;
                float3 sunDirection = normalize(_SunDirection.xyz);
                half3 color = up >= 0
                    ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(up), 0.5))
                    : lerp(_Horizon.rgb, _Bottom.rgb, saturate(-up * 4.0));

                float toSun = saturate(dot(direction, sunDirection));
                // warm band along the horizon on the sun's side
                color += _SunColor.rgb * pow(toSun, 3.0) * pow(saturate(1.0 - abs(up) * 2.6), 2.0) * 0.30;

                if (_Nebula.a > 0.001 && up > -0.1)
                {
                    float2 uv = direction.xz / (abs(up) + 0.55) * 2.2;
                    float cloud = Fbm(uv + Fbm(uv * 1.7) * 1.6);
                    color += _Nebula.rgb * (pow(saturate((cloud - 0.42) * 2.4), 2.0) * _Nebula.a);
                    color += _Nebula.gbr * (pow(saturate((Fbm(uv * 0.8 + 31.0) - 0.5) * 2.6), 2.0) * _Nebula.a * 0.7);
                }
                if (_Stars > 0.001 && up > -0.02)
                {
                    float stars = Stars(direction, 90.0, 0.93) + Stars(direction, 190.0, 0.90) * 0.55;
                    color += half3(0.85, 0.90, 1.0) * stars * _Stars * saturate(up * 6.0 + 0.2);
                    // one falling star at a time
                    float slot = floor(_Time.y / 3.5);
                    float age = frac(_Time.y / 3.5) * 3.5;
                    float3 start = normalize(float3(Hash(float2(slot, 1)) - 0.5, 0.35 + Hash(float2(slot, 2)) * 0.5, Hash(float2(slot, 3)) - 0.5));
                    float3 travel = normalize(cross(start, float3(0.3, 1, 0.2))) * 0.55;
                    float3 head = normalize(start + travel * age);
                    float3 tail = normalize(start + travel * max(age - 0.22, 0.0));
                    float3 line_ = head - tail;
                    float along = saturate(dot(direction - tail, line_) / max(dot(line_, line_), 1e-5));
                    float d = length(direction - (tail + line_ * along));
                    color += half3(1.0, 0.95, 0.85) * smoothstep(0.0035, 0.0, d) * along * along * saturate(1.0 - age) * 4.0 * _Stars;
                }
                if (_Aurora.a > 0.001 && up > 0.02)
                {
                    float angle = atan2(direction.x, direction.z);
                    for (int i = 0; i < 3; i++)
                    {
                        float wave = Noise(float2(angle * (2.0 + i) + _Time.y * (0.05 + 0.02 * i), i * 7.0));
                        float base_ = 0.14 + 0.13 * i + wave * 0.18;
                        float curtain = smoothstep(base_ - 0.015, base_ + 0.02, up) * exp(-max(up - base_, 0.0) * 6.5);
                        float rays = 0.35 + 0.65 * Noise(float2(angle * 34.0 + i * 13.0 - _Time.y * 0.5, _Time.y * 0.12));
                        half3 tint = lerp(_Aurora.rgb, _Aurora.brg, saturate((up - base_) * 5.0));
                        color += tint * (curtain * rays * _Aurora.a * 0.85);
                    }
                }

                // sun or moon
                float disc = smoothstep(1.0 - 0.00055 * _DiscSize * _DiscSize, 1.0 - 0.00040 * _DiscSize * _DiscSize, toSun);
                float face = 1.0 - 0.28 * smoothstep(0.45, 0.7, Fbm(direction.xz * 38.0)) * saturate(_DiscSize - 1.5);
                color += _SunColor.rgb * (disc * face * 2.6 + pow(toSun, 220.0 / _DiscSize) * 0.45 + pow(toSun, 20.0) * 0.20 + pow(toSun, 4.0) * 0.07);

                if (up > 0.0 && _CloudAmount > 0.001)
                {
                    float2 drift = float2(_Time.y * 0.010, _Time.y * 0.003);
                    float edge = (1.0 - _CloudAmount) * 0.78;
                    for (int layer = 0; layer < 2; layer++)
                    {
                        float2 uv = direction.xz / (up + (layer == 0 ? 0.30 : 0.11)) * (layer == 0 ? 2.1 : 1.1) + drift * (layer == 0 ? 0.6 : 1.5) + layer * 23.0;
                        uv.x *= 0.72;
                        float n = Fbm(uv);
                        float cover = smoothstep(edge + 0.02, edge + 0.20, n) * saturate(up * 5.0);
                        if (cover <= 0.001) continue;
                        float toward = Fbm(uv + normalize(sunDirection.xz + 0.001) * 0.16);
                        float rim = saturate((n - toward) * 4.5);
                        half3 body = lerp(_CloudColor.rgb, _Top.rgb, 0.38 - 0.18 * layer);
                        half3 lit = _CloudColor.rgb * 1.08 + _SunColor.rgb * (0.16 + pow(toSun, 5.0) * 0.65);
                        half3 cloud = lerp(body, lit, rim);
                        color = lerp(color, cloud, cover * (layer == 0 ? 0.55 : 0.88));
                    }
                }

                if (_Ridges.a > 0.001 && up < 0.2)
                {
                    float angle = atan2(direction.x, direction.z);
                    for (int i = 0; i < 3; i++)
                    {
                        float2 p = float2(angle * (3.2 + i * 1.7) + i * 11.0, i * 3.0);
                        float height = 0.125 - i * 0.045 + (Noise(p) - 0.5) * 0.09 + (Noise(p * 3.7) - 0.5) * 0.025;
                        float inside = smoothstep(height + 0.0025, height - 0.0025, up);
                        half3 ridge = lerp(_Horizon.rgb, _Ridges.rgb, 0.40 + 0.30 * i);
                        ridge = lerp(ridge, _Horizon.rgb, saturate((height - up) * 9.0)); // mist pooled in the valleys
                        color = lerp(color, ridge, inside * _Ridges.a);
                    }
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
