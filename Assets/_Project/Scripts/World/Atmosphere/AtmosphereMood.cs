using System;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>One kind of floating thing in an area: pollen, leaves, fireflies, snow, ash and so on.</summary>
    [Serializable]
    public sealed class MoodParticles
    {
        public string Name = "Motes";
        public Material Material;
        [Min(0f)] public float PerSecond = 10f;
        public Vector2 Size = new Vector2(0.04f, 0.08f);
        public Vector2 Lifetime = new Vector2(4f, 7f);
        public Color ColorA = Color.white;
        public Color ColorB = Color.white;
        [Tooltip("Steady drift in metres per second.")]
        public Vector3 Velocity = new Vector3(0.2f, 0f, 0f);
        [Min(0f)] public float Turbulence = 0.3f;
        [Tooltip("Width, height and depth of the spawn box that follows the player.")]
        public Vector3 Box = new Vector3(30f, 8f, 30f);
        [Tooltip("Height of the box centre above the player.")]
        public float Lift = 3f;
        [Tooltip("Degrees per second of tumbling, for leaves and flakes.")]
        public float Spin;
        [Tooltip("Stretch along the direction of travel, for blown sand.")]
        [Min(0f)] public float Stretch;
    }

    /// <summary>
    /// Everything that gives one area its character. Edit these assets to retune an area; no code changes needed,
    /// and changes made during Play mode are kept.
    /// </summary>
    [CreateAssetMenu(menuName = "Echoheart/Atmosphere Mood", fileName = "Mood_")]
    public sealed class AtmosphereMood : ScriptableObject
    {
        [Header("Sun")]
        public Color SunColor = new Color(1f, 0.95f, 0.85f);
        [Min(0f)] public float SunIntensity = 1.1f;
        [Range(5f, 90f)] public float SunPitch = 45f;
        public float SunYaw = 330f;

        [Header("Ambient light")]
        public Color SkyLight = new Color(0.55f, 0.65f, 0.78f);
        public Color HorizonLight = new Color(0.50f, 0.52f, 0.48f);
        public Color GroundLight = new Color(0.28f, 0.26f, 0.22f);

        [Header("Fog")]
        public Color FogColor = new Color(0.62f, 0.76f, 0.82f);
        [Min(0f)] public float FogStart = 50f;
        [Min(1f)] public float FogEnd = 280f;

        [Header("Sky")]
        public Color SkyTop = new Color(0.25f, 0.50f, 0.85f);
        public Color SkyHorizon = new Color(0.70f, 0.82f, 0.88f);
        public Color SkyBottom = new Color(0.35f, 0.40f, 0.42f);
        public Color CloudColor = new Color(1f, 0.98f, 0.95f);
        [Range(0f, 1f)] public float CloudAmount = 0.4f;

        [Header("Colour grade")]
        public float Exposure;
        [Range(-50f, 50f)] public float Contrast = 10f;
        [Range(-60f, 60f)] public float Saturation = 10f;
        public Color ColorFilter = Color.white;
        [Range(-60f, 60f)] public float Warmth;
        public Color ShadowTint = new Color(0.45f, 0.50f, 0.60f);
        public Color HighlightTint = new Color(0.60f, 0.53f, 0.43f);
        [Range(0f, 0.6f)] public float Vignette = 0.22f;
        [Min(0f)] public float Bloom = 1.1f;
        [Min(0f)] public float BloomThreshold = 1.05f;

        [Header("Heat shimmer (desert, lava)")]
        [Range(0f, 1f)] public float Heat;

        [Header("Sun rays")]
        [Range(0f, 1f)] public float RayStrength;
        public Color RayColor = new Color(1f, 0.90f, 0.62f);

        [Header("Wind and cloud shadows")]
        [Range(0f, 2f)] public float Wind = 0.6f;
        [Range(0f, 0.8f)] public float CloudShadow = 0.25f;

        [Header("Sound")]
        public AudioClip Ambience;
        [Range(0f, 1f)] public float AmbienceVolume = 0.35f;
        public AudioClip Detail;
        [Range(0f, 1f)] public float DetailVolume = 0.25f;
        [Tooltip("Multiplies the game's music in this area.")]
        [Range(0f, 1.5f)] public float MusicLevel = 1f;
        [Tooltip("Multiplies the game's built-in forest, water and mountain loops in this area.")]
        [Range(0f, 1.5f)] public float WorldAmbienceLevel = 1f;

        [Header("Painted surfaces")]
        [Tooltip("Strength of the brush-like colour patches on flat surfaces.")]
        [Range(0f, 1.5f)] public float Variation = 0.8f;
        [Tooltip("Colour added to the shadow side.")]
        public Color ShadowFill = new Color(0.02f, 0.05f, 0.10f);
        [Tooltip("Light catching the edges of shapes.")]
        public Color RimLight = new Color(0.30f, 0.26f, 0.16f);
        public Color SurfaceTint = new Color(0.5f, 0.5f, 0.5f, 0f);
        [Range(0f, 1f)] public float Snow;
        [Range(0f, 1f)] public float Scorch;
        [Range(0f, 1f)] public float LavaCracks;
        [Tooltip("Colour of sparkles; alpha is how many surfaces have them.")]
        public Color Glints = new Color(1f, 1f, 1f, 0f);

        [Header("Low mist and sun haze")]
        public Color MistColor = new Color(0.66f, 0.76f, 0.78f);
        public float MistTop = 7f;
        [Min(0.1f)] public float MistDepth = 7f;
        [Min(1f)] public float MistDistance = 60f;
        [Range(0f, 1f)] public float MistStrength = 0.35f;
        [Range(0f, 1f)] public float SunScatter = 0.12f;

        [Header("Grass")]
        [Tooltip("Colour the tips lean toward; alpha is how much.")]
        public Color GrassTips = new Color(0.8f, 0.9f, 0.3f, 0f);
        public Color GrassGlow = Color.black;
        [Range(0f, 2f)] public float GrassHeight = 1f;
        [Range(0f, 1f)] public float Flowers = 1f;

        [Header("Water")]
        public Color WaterShallow = new Color(0.10f, 0.66f, 0.68f);
        public Color WaterDeep = new Color(0.02f, 0.24f, 0.42f);
        [Range(0f, 1f)] public float Frozen;
        [Range(0f, 1f)] public float Molten;

        [Header("Horizon and night sky")]
        [Range(0.5f, 6f)] public float SunSize = 1f;
        [Tooltip("Distant ridge colour; alpha is how visible they are.")]
        public Color Ridges = new Color(0.26f, 0.40f, 0.52f, 0.85f);
        [Range(0f, 1f)] public float Stars;
        public Color Aurora = new Color(0.2f, 1f, 0.6f, 0f);
        public Color Nebula = new Color(0.5f, 0.2f, 0.9f, 0f);

        [Header("Particles")]
        public MoodParticles[] Particles = Array.Empty<MoodParticles>();
    }
}
