using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Snow that belongs to a place instead of to the camera. The atmosphere moods tint the whole world for wherever the
    /// camera stands, so a snowy mood turned the entire island white and the snowfield looked bare from outside. This
    /// sets a world-space region the painted shaders read per pixel (snow cover, frosted grass, frozen water, sparkles)
    /// and runs a snowfall over the same area, so the snowfield reads as snowy from anywhere and nowhere else does.
    /// </summary>
    [ExecuteAlways]
    public sealed class SnowRegion : MonoBehaviour
    {
        private static readonly int BoxId = Shader.PropertyToID("_EchoRegionBox");
        private static readonly int CoverId = Shader.PropertyToID("_EchoRegionCover");
        private static readonly int TintId = Shader.PropertyToID("_EchoRegionTint");
        private static readonly int GrassId = Shader.PropertyToID("_EchoRegionGrass");

        [Header("Area (world X/Z)")]
        [SerializeField] private Vector2 _min = new Vector2(100f, -146f);
        [SerializeField] private Vector2 _max = new Vector2(182f, -30f);
        [Tooltip("Distance past the box over which the cover fades out.")]
        [SerializeField, Min(0.5f)] private float _fade = 26f;

        [Header("Ground cover")]
        [SerializeField, Range(0f, 1f)] private float _snow = 0.95f;
        [SerializeField, Range(0f, 1f)] private float _frozenWater = 1f;
        [SerializeField, Range(0f, 1f)] private float _sparkles = 0.7f;
        [SerializeField] private Color _surfaceTint = new Color(0.40f, 0.52f, 0.66f, 0.55f);
        [SerializeField] private Color _grassTips = new Color(0.76f, 0.88f, 1f, 0.85f);

        [Header("Snowfall")]
        [SerializeField] private Material _flakeMaterial;
        [SerializeField, Min(0f)] private float _flakesPerSecond = 1800f;
        [SerializeField] private float _fallBottom = 2f;
        [SerializeField] private float _fallTop = 40f;
        [Tooltip("Large faint puffs that drift through the area, so the snowfall still reads where single flakes are sub-pixel.")]
        [SerializeField, Min(0f)] private float _hazePerSecond = 45f;
        [SerializeField, Range(0f, 1f)] private float _hazeOpacity = 0.13f;

        private ParticleSystem _snowfall;
        private ParticleSystem _haze;

        private void OnEnable()
        {
            Apply();
            if (Application.isPlaying) BuildSnowfall();
        }

        private void OnValidate() => Apply();

        private void OnDisable()
        {
            Shader.SetGlobalVector(CoverId, Vector4.zero);
            Shader.SetGlobalColor(TintId, Color.clear);
            Shader.SetGlobalColor(GrassId, Color.clear);
            if (_snowfall != null) Destroy(_snowfall.gameObject);
            if (_haze != null) Destroy(_haze.gameObject);
        }

        private void Apply()
        {
            if (!isActiveAndEnabled) return;
            Shader.SetGlobalVector(BoxId, new Vector4(_min.x, _min.y, _max.x, _max.y));
            Shader.SetGlobalVector(CoverId, new Vector4(_snow, _frozenWater, _sparkles, _fade));
            Shader.SetGlobalColor(TintId, _surfaceTint);
            Shader.SetGlobalColor(GrassId, _grassTips);
        }

        private void BuildSnowfall()
        {
            if (_flakeMaterial == null || _snowfall != null) return;
            if (_flakesPerSecond > 0f)
            {
                // Falling flakes; the minimum screen size keeps distant ones ~3 px wide so the fall reads from the meadow.
                _snowfall = Layer("Snowfall (region)", _flakesPerSecond, new Vector2(7f, 10f), new Vector2(0.10f, 0.22f),
                                  new Color(1f, 1f, 1f, 0.95f), new Color(0.82f, 0.91f, 1f, 0.8f), _fallBottom, _fallTop,
                                  new Vector2(-1.4f, -0.8f), 0.0028f, 0.5f);
            }
            if (_hazePerSecond > 0f && _hazeOpacity > 0f)
            {
                // Snow-laden air: big faint puffs low over the ground, visible as a white veil from far away.
                _haze = Layer("Snow haze (region)", _hazePerSecond, new Vector2(14f, 18f), new Vector2(9f, 16f),
                              new Color(0.95f, 0.98f, 1f, _hazeOpacity), new Color(0.85f, 0.92f, 1f, _hazeOpacity * 0.7f),
                              _fallBottom, _fallBottom + 22f, new Vector2(-0.5f, -0.2f), 0f, 0.15f);
            }
        }

        private ParticleSystem Layer(string name, float perSecond, Vector2 lifetime, Vector2 size, Color colorA, Color colorB,
                                     float bottom, float top, Vector2 fallSpeed, float minScreenSize, float turbulence)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            // The fall reaches halfway into the fade band, so the edge of the snowfield also has snow in the air.
            Vector2 lo = _min - Vector2.one * (_fade * 0.5f), hi = _max + Vector2.one * (_fade * 0.5f);
            Vector2 centre = (lo + hi) * 0.5f, area = hi - lo;
            go.transform.position = new Vector3(centre.x, (bottom + top) * 0.5f, centre.y);
            go.transform.rotation = Quaternion.identity;

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 10f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(colorA, colorB);
            main.maxParticles = Mathf.CeilToInt(perSecond * lifetime.y * 1.05f);

            var emission = system.emission;
            emission.rateOverTime = perSecond;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(area.x, top - bottom, area.y);

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            velocity.y = new ParticleSystem.MinMaxCurve(fallSpeed.x, fallSpeed.y);
            velocity.z = new ParticleSystem.MinMaxCurve(0.1f, 0.3f);

            if (turbulence > 0f)
            {
                var noise = system.noise;
                noise.enabled = true;
                noise.strength = turbulence;
                noise.frequency = 0.25f;
                noise.quality = ParticleSystemNoiseQuality.Low;
            }

            // Particles spawn inside the volume, so fade them in and out instead of popping.
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var render = go.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = _flakeMaterial;
            render.renderMode = ParticleSystemRenderMode.Billboard;
            render.minParticleSize = minScreenSize;
            render.maxParticleSize = 2f;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            system.Play();
            return system;
        }
    }
}
