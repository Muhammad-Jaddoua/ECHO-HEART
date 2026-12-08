using System.Collections.Generic;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Blends the painted-look settings of the active moods and hands them to the shaders and the sky.</summary>
    internal static class AtmosphereLook
    {
        public static void Apply(IReadOnlyDictionary<AtmosphereMood, float> weights, Material sky)
        {
            Color shadow = default, rim = default, mist = default, surface = default, glints = default;
            Color tips = default, glow = default, shallow = default, deep = default, top = default, horizon = default;
            Color ridges = default, aurora = default, nebula = default;
            Vector4 mistShape = default;
            float variation = 0f, scatter = 0f, snow = 0f, scorch = 0f, lava = 0f, height = 0f, flowers = 0f;
            float frozen = 0f, molten = 0f, sunSize = 0f, stars = 0f;

            foreach (KeyValuePair<AtmosphereMood, float> pair in weights)
            {
                AtmosphereMood m = pair.Key;
                float w = pair.Value;
                if (w <= 0f) continue;
                variation += m.Variation * w; shadow += m.ShadowFill * w; rim += m.RimLight * w;
                mist += m.MistColor * w; mistShape += new Vector4(m.MistTop, m.MistDepth, m.MistDistance, m.MistStrength) * w;
                scatter += m.SunScatter * w; surface += m.SurfaceTint * w; snow += m.Snow * w; scorch += m.Scorch * w;
                lava += m.LavaCracks * w; glints += m.Glints * w; tips += m.GrassTips * w; glow += m.GrassGlow * w;
                height += m.GrassHeight * w; flowers += m.Flowers * w; shallow += m.WaterShallow * w; deep += m.WaterDeep * w;
                frozen += m.Frozen * w; molten += m.Molten * w; top += m.SkyTop * w; horizon += m.SkyHorizon * w;
                ridges += m.Ridges * w; aurora += m.Aurora * w; nebula += m.Nebula * w; sunSize += m.SunSize * w;
                stars += m.Stars * w;
            }

            Shader.SetGlobalFloat("_EchoVariation", variation);
            Shader.SetGlobalColor("_EchoShadowColor", shadow);
            Shader.SetGlobalColor("_EchoRimColor", rim);
            Shader.SetGlobalColor("_EchoMistColor", mist);
            Shader.SetGlobalVector("_EchoMist", mistShape);
            Shader.SetGlobalFloat("_EchoScatter", scatter);
            Shader.SetGlobalColor("_EchoSurfaceTint", surface);
            Shader.SetGlobalFloat("_EchoSnow", snow);
            Shader.SetGlobalFloat("_EchoScorch", scorch);
            Shader.SetGlobalFloat("_EchoLava", lava);
            Shader.SetGlobalColor("_EchoGlintColor", glints);
            Shader.SetGlobalColor("_EchoGrass", tips);
            Shader.SetGlobalColor("_EchoGrassGlow", glow);
            Shader.SetGlobalFloat("_EchoGrassHeight", height);
            Shader.SetGlobalFloat("_EchoFlowers", flowers);
            Shader.SetGlobalColor("_EchoWaterShallow", shallow);
            Shader.SetGlobalColor("_EchoWaterDeep", deep);
            Shader.SetGlobalFloat("_EchoFrozen", frozen);
            Shader.SetGlobalFloat("_EchoMolten", molten);
            Shader.SetGlobalColor("_EchoSkyTop", top);
            Shader.SetGlobalColor("_EchoSkyHorizon", horizon);

            if (sky == null) return;
            sky.SetColor("_Ridges", ridges);
            sky.SetColor("_Aurora", aurora);
            sky.SetColor("_Nebula", nebula);
            sky.SetFloat("_DiscSize", sunSize);
            sky.SetFloat("_Stars", stars);
        }

        /// <summary>Back to plain surfaces when the atmosphere is switched off.</summary>
        public static void Clear()
        {
            foreach (string name in new[] { "_EchoVariation", "_EchoScatter", "_EchoSnow", "_EchoScorch", "_EchoLava", "_EchoFrozen", "_EchoMolten" })
                Shader.SetGlobalFloat(name, 0f);
            foreach (string name in new[] { "_EchoShadowColor", "_EchoRimColor", "_EchoSurfaceTint", "_EchoGlintColor", "_EchoGrass", "_EchoGrassGlow" })
                Shader.SetGlobalColor(name, Color.clear);
            Shader.SetGlobalVector("_EchoMist", Vector4.zero);
        }
    }
}
