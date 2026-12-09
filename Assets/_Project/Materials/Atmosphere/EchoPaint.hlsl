// The shared "painted" look: colour patches on flat surfaces, soft two-tone light with coloured shadows, rim light,
// low mist, and the theme surfaces (snow, scorched rock, lava cracks, glints). AtmosphereDirector sets the globals;
// with all of them at zero this is close to plain lit shading.
#ifndef ECHO_PAINT_INCLUDED
#define ECHO_PAINT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float _EchoVariation;
half4 _EchoShadowColor;
half4 _EchoRimColor;
half4 _EchoMistColor;
float4 _EchoMist;        // x: top height, y: depth of the layer, z: distance to full strength, w: strength
float _EchoScatter;
half4 _EchoSurfaceTint;  // rgb: tint, a: how strongly it replaces the surface's own colour
float _EchoSnow;
float _EchoScorch;
float _EchoLava;
half4 _EchoGlintColor;   // rgb: colour, a: how many surfaces sparkle
// A world-space region with its own ground cover (SnowRegion sets these). Unlike the globals above, which follow the
// camera's mood, the region cover stays on the region's ground whether the camera is inside it or not.
float4 _EchoRegionBox;   // xy: min x/z, zw: max x/z
float4 _EchoRegionCover; // x: snow, y: frozen water, z: sparkles, w: fade distance past the box (0 = no region)
half4 _EchoRegionTint;   // like _EchoSurfaceTint, inside the region
half4 _EchoRegionGrass;  // like _EchoGrass, inside the region

float EchoHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float EchoNoise(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(lerp(EchoHash(i), EchoHash(i + float3(1, 0, 0)), f.x),
                     lerp(EchoHash(i + float3(0, 1, 0)), EchoHash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(EchoHash(i + float3(0, 0, 1)), EchoHash(i + float3(1, 0, 1)), f.x),
                     lerp(EchoHash(i + float3(0, 1, 1)), EchoHash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

// 1 inside the region, fading to 0 over the fade distance with a ragged edge; 0 when no region is set.
float EchoRegionMask(float3 positionWS)
{
    if (_EchoRegionCover.w <= 0.0) return 0.0;
    float2 outside = max(max(_EchoRegionBox.xy - positionWS.xz, positionWS.xz - _EchoRegionBox.zw), 0.0);
    float d = length(outside) + (EchoNoise(float3(positionWS.xz * 0.06, 2.0)) - 0.5) * _EchoRegionCover.w * 0.7;
    return 1.0 - smoothstep(0.0, _EchoRegionCover.w, d);
}

// Breaks one flat colour into brush-like patches, then applies the theme's ground cover.
half3 EchoSurface(half3 albedo, float3 positionWS, float3 normalWS)
{
    float broad = EchoNoise(positionWS * 0.11);
    float middle = EchoNoise(positionWS * 0.55 + 7.3);
    float fine = EchoNoise(positionWS * float3(2.6, 5.0, 2.6));
    float flat = saturate(normalWS.y);

    half3 color = albedo;
    color = lerp(color, color * half3(1.28, 1.14, 0.62), smoothstep(0.52, 0.80, broad) * _EchoVariation);
    color = lerp(color, color * half3(0.66, 0.90, 1.12), smoothstep(0.50, 0.22, broad) * _EchoVariation);
    color *= 1.0 + ((middle - 0.5) * 0.30 + (fine - 0.5) * 0.14) * _EchoVariation;
    // hard-edged dabs, like strokes of a loaded brush
    float dab = smoothstep(0.47, 0.53, EchoNoise(positionWS * float3(1.25, 2.2, 1.25) + broad * 3.0));
    color *= 1.0 + (dab - 0.5) * 0.20 * _EchoVariation;
    // Layered strata on walls and cliffs.
    float strata = EchoNoise(positionWS * float3(0.2, 1.9, 0.2));
    color *= 1.0 + (strata - 0.5) * 0.35 * (1.0 - flat) * _EchoVariation;

    float lum = dot(color, half3(0.3, 0.55, 0.15));
    color = lerp(color, lum * _EchoSurfaceTint.rgb * 2.2, _EchoSurfaceTint.a);
    float region = EchoRegionMask(positionWS);
    color = lerp(color, lum * _EchoRegionTint.rgb * 2.2, _EchoRegionTint.a * region);
    color = lerp(color, half3(0.085, 0.068, 0.065) * (0.55 + middle * 0.9), _EchoScorch);

    float snow = smoothstep(0.30, 0.80, normalWS.y + (middle - 0.5) * 0.55) * max(_EchoSnow, _EchoRegionCover.x * region);
    color = lerp(color, half3(0.74, 0.81, 0.92) * (0.88 + broad * 0.22), snow);
    return color;
}

// Light the surface produces itself: lava in the cracks, sparkles on snow or under the stars.
half3 EchoEmission(float3 positionWS, float3 normalWS)
{
    half3 emission = 0;
    if (_EchoLava > 0.001)
    {
        float2 p = positionWS.xz * 0.42 + positionWS.y * 0.17;
        float warp = EchoNoise(float3(p * 1.7, 3.0));
        float ridge = abs(EchoNoise(float3(p + warp * 0.9, 0.5)) - 0.5);
        float crack = 1.0 - smoothstep(0.004, 0.032, ridge);
        float patches = smoothstep(0.42, 0.68, EchoNoise(float3(p * 0.28, 9.0)));
        float pulse = 0.7 + 0.3 * sin(_Time.y * 1.4 + warp * 9.0);
        emission += half3(3.4, 0.85, 0.10) * (crack * patches * pulse * _EchoLava);
        emission += half3(0.20, 0.035, 0.0) * (smoothstep(0.09, 0.02, ridge) * patches * _EchoLava);
    }
    float regionGlints = _EchoRegionCover.z * EchoRegionMask(positionWS);
    half4 glint = regionGlints > _EchoGlintColor.a ? half4(0.85, 0.95, 1.0, regionGlints) : _EchoGlintColor;
    if (glint.a > 0.001)
    {
        float3 cell = floor(positionWS * 7.0);
        float seed = EchoHash(cell);
        if (seed > 1.0 - 0.016 * glint.a)
        {
            float3 inside = frac(positionWS * 7.0) - 0.5;
            float twinkle = pow(saturate(sin(_Time.y * (1.0 + seed * 3.0) + seed * 91.0)), 6.0);
            float near = saturate(1.0 - distance(positionWS, GetCameraPositionWS()) / 40.0);
            emission += glint.rgb * (twinkle * near * saturate(1.0 - dot(inside, inside) * 5.0) * 3.0);
        }
    }
    return emission;
}

// Soft two-tone sun, coloured shadow side, rim light, then fog and mist.
half3 EchoShade(half3 albedo, float3 positionWS, float3 normalWS, float4 positionCS, half fogFactor, half through)
{
    float3 normal = normalize(normalWS);
    float3 view = GetWorldSpaceNormalizeViewDir(positionWS);
    Light sun = GetMainLight(TransformWorldToShadowCoord(positionWS), positionWS, half4(1, 1, 1, 1));

    half3 ambient = SampleSH(normal);
    #if defined(_SCREEN_SPACE_OCCLUSION)
        AmbientOcclusionFactor occlusion = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
        ambient *= occlusion.indirectAmbientOcclusion;
    #endif

    float ndl = dot(normal, sun.direction);
    float broken = (EchoNoise(positionWS * 1.8) - 0.5) * 0.18 * _EchoVariation; // ragged brush edge to the light
    float lit = smoothstep(-0.02, 0.34, ndl + broken) * (0.82 + 0.18 * saturate(ndl));
    lit *= sun.shadowAttenuation * sun.distanceAttenuation;
    float towardSun = saturate(dot(-view, sun.direction));
    lit += through * pow(towardSun, 4.0) * sun.shadowAttenuation;

    half3 light = ambient * lerp(0.82, 1.10, normal.y * 0.5 + 0.5) + sun.color * lit;
    light += _EchoShadowColor.rgb * (1.0 - saturate(lit));
    half3 color = albedo * light;

    float fresnel = pow(1.0 - saturate(dot(normal, view)), 3.0);
    float notGround = 1.0 - saturate((normal.y - 0.75) * 4.0);
    color += _EchoRimColor.rgb * (fresnel * notGround * (0.35 + 0.65 * towardSun) * (0.4 + 0.6 * sun.shadowAttenuation));
    color += EchoEmission(positionWS, normal);

    color = MixFog(color, fogFactor);

    float away = distance(positionWS, GetCameraPositionWS());
    float mist = saturate((_EchoMist.x - positionWS.y) / max(_EchoMist.y, 0.01)) * saturate(away / max(_EchoMist.z, 1.0)) * _EchoMist.w;
    mist *= 0.7 + 0.6 * EchoNoise(positionWS * 0.07 + float3(_Time.y * 0.05, 0, _Time.y * 0.02));
    color = lerp(color, _EchoMistColor.rgb, saturate(mist));
    color += sun.color * (pow(towardSun, 6.0) * saturate(away / 90.0) * _EchoScatter);
    return color;
}
#endif
