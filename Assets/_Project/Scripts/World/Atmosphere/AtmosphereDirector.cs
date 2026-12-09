using System.Collections.Generic;
using Echoheart.Audio;
using Echoheart.Core;
using Echoheart.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Echoheart.World
{
    /// <summary>
    /// Drop the Atmosphere prefab into any scene. It finds the player, camera and sun by itself, blends the moods of
    /// the zones around the player, and applies them: light, fog, sky, colour grade, rays, wind, particles and sound.
    /// Everything it changes is put back when it is switched off.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class AtmosphereDirector : MonoBehaviour
    {
        [Header("Moods")]
        [Tooltip("Used wherever no AtmosphereZone applies.")]
        [SerializeField] private AtmosphereMood _baseMood;
        [Tooltip("Takes over while a boss fight is running.")]
        [SerializeField] private AtmosphereMood _bossFightMood;
        [Tooltip("Optional: the look behind the title screen, wherever its camera happens to be.")]
        [SerializeField] private AtmosphereMood _titleMood;
        [SerializeField, Min(0.1f)] private float _blendSeconds = 2.5f;

        [Header("The Heart (story colour)")]
        [Tooltip("Added to saturation until the Island Heart is restored.")]
        [SerializeField, Range(-50f, 0f)] private float _mutedSaturation = -8f;
        [Tooltip("Added to saturation once it is restored.")]
        [SerializeField, Range(0f, 60f)] private float _restoredSaturation = 25f;

        [Header("What this prefab may change")]
        [SerializeField] private bool _controlSun = true;
        [SerializeField] private bool _controlFog = true;
        [SerializeField] private bool _controlSky = true;
        [SerializeField] private bool _controlCamera = true;
        [SerializeField] private Material _skyMaterial;

        [Header("Helpers on this prefab (each may be removed)")]
        [SerializeField] private AtmosphereParticles _particles;
        [SerializeField] private SunShafts _shafts;
        [SerializeField] private CloudShadows _clouds;
        [SerializeField] private AtmosphereAmbience _ambience;
        [SerializeField] private FoliageWind _wind;

        private readonly Dictionary<AtmosphereMood, float> _weights = new Dictionary<AtmosphereMood, float>();
        private readonly Dictionary<AtmosphereMood, float> _targets = new Dictionary<AtmosphereMood, float>();
        private readonly List<AtmosphereMood> _known = new List<AtmosphereMood>();

        private GameState _state = GameState.Title;
        private bool _fighting, _restored, _snap = true;
        private bool _onTitle; // only once the game says so: a scene without menus never counts as the title
        private float _fightWeight, _restoredWeight;

        private Transform _player;
        private Camera _camera;
        private Light _sun;
        private WorldAudioV15 _audio;
        private WorldParticlesV15 _worldParticles;

        private Volume _volume;
        private VolumeProfile _profile;
        private ColorAdjustments _color;
        private WhiteBalance _balance;
        private SplitToning _split;
        private Vignette _vignette;
        private Bloom _bloom;
        private LensDistortion _lens;
        private Material _sky;

        // Original scene settings, restored on disable.
        private bool _oldFog;
        private FogMode _oldFogMode;
        private Color _oldFogColor, _oldAmbientSky, _oldAmbientEquator, _oldAmbientGround, _oldSunColor;
        private float _oldFogStart, _oldFogEnd, _oldSunIntensity;
        private Quaternion _oldSunRotation;
        private AmbientMode _oldAmbientMode;
        private Material _oldSky;

        /// <summary>How much each mood currently contributes (adds up to 1).</summary>
        public IReadOnlyDictionary<AtmosphereMood, float> Weights => _weights;

        /// <summary>The director in the scene, so developer tools can reach it without a Find.</summary>
        public static AtmosphereDirector Current { get; private set; }

        /// <summary>When set, this mood is shown everywhere (blended in), ignoring zones and boss fights. Null = normal.</summary>
        public AtmosphereMood Forced { get; set; }

        /// <summary>Every mood this scene can show: the base, fight and title moods and each zone's.</summary>
        /// <summary>Jumps to the mood of the current position at once instead of blending, for a hidden teleport.</summary>
        public void Snap() => _snap = true;

        public List<AtmosphereMood> AllMoods()
        {
            var list = new List<AtmosphereMood>();
            void Add(AtmosphereMood m) { if (m != null && !list.Contains(m)) list.Add(m); }
            Add(_baseMood); Add(_bossFightMood); Add(_titleMood);
            foreach (AtmosphereZone zone in AtmosphereZone.All) { Add(zone.Mood); Add(zone.FightMood); }
            return list;
        }

        private void OnEnable()
        {
            if (_baseMood == null) { Debug.LogError("Atmosphere needs a base mood.", this); enabled = false; return; }
            Current = this;
            GameEvents.StateChanged += HandleState;
            GameEvents.RetryRequested += HandleRetry;
            GameEvents.BossEncounterStarted += HandleFight;
            GameEvents.BossDefeated += HandleFightOver;
            GameEvents.GameCompleted += HandleRestored;

            _oldFog = RenderSettings.fog;
            _oldFogMode = RenderSettings.fogMode;
            _oldFogColor = RenderSettings.fogColor;
            _oldFogStart = RenderSettings.fogStartDistance;
            _oldFogEnd = RenderSettings.fogEndDistance;
            _oldAmbientMode = RenderSettings.ambientMode;
            _oldAmbientSky = RenderSettings.ambientSkyColor;
            _oldAmbientEquator = RenderSettings.ambientEquatorColor;
            _oldAmbientGround = RenderSettings.ambientGroundColor;
            _oldSky = RenderSettings.skybox;
            _sun = RenderSettings.sun != null ? RenderSettings.sun : FindSun();
            if (_sun != null)
            {
                _oldSunColor = _sun.color;
                _oldSunIntensity = _sun.intensity;
                _oldSunRotation = _sun.transform.rotation;
            }
            if (_controlSky && _skyMaterial != null)
            {
                _sky = new Material(_skyMaterial);
                RenderSettings.skybox = _sky;
            }
            BuildVolume();
            _snap = true;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            Forced = null;
            GameEvents.StateChanged -= HandleState;
            GameEvents.RetryRequested -= HandleRetry;
            GameEvents.BossEncounterStarted -= HandleFight;
            GameEvents.BossDefeated -= HandleFightOver;
            GameEvents.GameCompleted -= HandleRestored;
            if (_profile == null) return;

            if (_controlFog)
            {
                RenderSettings.fog = _oldFog;
                RenderSettings.fogMode = _oldFogMode;
                RenderSettings.fogColor = _oldFogColor;
                RenderSettings.fogStartDistance = _oldFogStart;
                RenderSettings.fogEndDistance = _oldFogEnd;
            }
            RenderSettings.ambientMode = _oldAmbientMode;
            RenderSettings.ambientSkyColor = _oldAmbientSky;
            RenderSettings.ambientEquatorColor = _oldAmbientEquator;
            RenderSettings.ambientGroundColor = _oldAmbientGround;
            if (_sky != null)
            {
                RenderSettings.skybox = _oldSky;
                Destroy(_sky);
            }
            if (_sun != null && _controlSun)
            {
                _sun.color = _oldSunColor;
                _sun.intensity = _oldSunIntensity;
                _sun.transform.rotation = _oldSunRotation;
            }
            AtmosphereLook.Clear();
            if (_audio != null) _audio.SetAreaMix(1f, 1f);
            if (_worldParticles != null) _worldParticles.AmbientMotes = true;
            if (_volume != null) Destroy(_volume.gameObject);
            Destroy(_profile);
        }

        private static Light FindSun()
        {
            foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional) return light;
            return null;
        }

        private void BuildVolume()
        {
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
            _color = _profile.Add<ColorAdjustments>(true);
            _balance = _profile.Add<WhiteBalance>(true);
            _split = _profile.Add<SplitToning>(true);
            _vignette = _profile.Add<Vignette>(true);
            _vignette.smoothness.Override(0.45f);
            _bloom = _profile.Add<Bloom>(true);
            _bloom.scatter.Override(0.62f);
            _lens = _profile.Add<LensDistortion>(true);

            var go = new GameObject("Atmosphere grade");
            go.transform.SetParent(transform, false);
            _volume = go.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f; // above any plain scene volume
            _volume.sharedProfile = _profile;
        }

        private void HandleState(GameState state)
        {
            if (state == GameState.Title || (state == GameState.Playing && _state == GameState.Complete))
            {
                _restored = false;
                _fighting = false;
                _snap = true;
            }
            _state = state;
            _onTitle = state == GameState.Title;
        }

        private void HandleRetry(RetryScope scope)
        {
            _fighting = false;
            _snap = true;
        }

        private void HandleFight() => _fighting = true;
        private void HandleFightOver() => _fighting = false;
        private void HandleRestored() => _restored = true;

        private void Bind()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera != null && _controlCamera)
            {
                UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            if (_player == null)
            {
                var motor = FindFirstObjectByType<PlayerMotor>();
                if (motor != null) _player = motor.transform;
            }
            if (_audio == null) _audio = FindFirstObjectByType<WorldAudioV15>();
            if (_worldParticles == null) _worldParticles = FindFirstObjectByType<WorldParticlesV15>();
            if (_worldParticles != null) _worldParticles.AmbientMotes = false; // the moods bring their own
        }

        private Vector3 Focus()
        {
            // On the title screen the camera looks at the world from afar; follow what it sees from, not the player.
            if (_onTitle && _camera != null) return _camera.transform.position;
            if (_player != null) return _player.position;
            return _camera != null ? _camera.transform.position : transform.position;
        }

        private void Blend(Vector3 focus, float deltaTime)
        {
            _targets.Clear();
            float remaining = 1f;
            AtmosphereMood fight = _bossFightMood;
            float strongest = 0f;
            AtmosphereMood only = Forced != null ? Forced : _onTitle ? _titleMood : null;
            if (Forced != null) fight = null;
            if (only != null)
            {
                _targets[only] = 1f;
                remaining = 0f;
            }
            foreach (AtmosphereZone zone in AtmosphereZone.All)
            {
                if (remaining <= 0f) break;
                if (zone.Mood == null) continue;
                float take = zone.Weight(focus) * remaining;
                if (take <= 0f) continue;
                if (zone.FightMood != null && take > strongest)
                {
                    strongest = take;
                    fight = zone.FightMood;
                }
                _targets.TryGetValue(zone.Mood, out float had);
                _targets[zone.Mood] = had + take;
                remaining -= take;
            }
            _targets.TryGetValue(_baseMood, out float baseHad);
            _targets[_baseMood] = baseHad + remaining;

            _fightWeight = Mathf.MoveTowards(_fightWeight, _fighting ? 1f : 0f, deltaTime / 1.2f);
            if (_snap) _fightWeight = _fighting ? 1f : 0f;

            foreach (AtmosphereMood mood in _targets.Keys)
                if (!_weights.ContainsKey(mood)) _weights[mood] = 0f;
            if (fight != null && !_weights.ContainsKey(fight)) _weights[fight] = 0f;

            _known.Clear();
            _known.AddRange(_weights.Keys);
            float ease = _snap ? 1f : 1f - Mathf.Exp(-deltaTime * 3f / _blendSeconds);
            float total = 0f;
            foreach (AtmosphereMood mood in _known)
            {
                _targets.TryGetValue(mood, out float target);
                if (fight != null)
                    target = target * (1f - _fightWeight) + (mood == fight ? _fightWeight : 0f);
                float next = Mathf.Lerp(_weights[mood], target, ease);
                _weights[mood] = next < 0.001f && target <= 0f ? 0f : next;
                total += _weights[mood];
            }
            if (total > 0f)
                foreach (AtmosphereMood mood in _known) _weights[mood] /= total;
            _snap = false;
        }

        private void LateUpdate()
        {
            Bind();
            float deltaTime = Time.unscaledDeltaTime;
            Vector3 focus = Focus();
            Blend(focus, deltaTime);

            Color sunColor = default, skyLight = default, horizonLight = default, groundLight = default, fog = default;
            Color top = default, horizon = default, bottom = default, cloud = default, filter = default;
            Color shadows = default, highlights = default, rayColor = default;
            float sunIntensity = 0f, fogStart = 0f, fogEnd = 0f, cloudAmount = 0f, exposure = 0f, contrast = 0f;
            float saturation = 0f, warmth = 0f, vignette = 0f, bloom = 0f, threshold = 0f, heat = 0f, rays = 0f;
            float wind = 0f, cloudShadow = 0f, music = 0f, worldAmbience = 0f;
            Quaternion sunRotation = Quaternion.identity;
            float turned = 0f;

            foreach (KeyValuePair<AtmosphereMood, float> pair in _weights)
            {
                AtmosphereMood m = pair.Key;
                float w = pair.Value;
                if (w <= 0f) continue;
                sunColor += m.SunColor * w; sunIntensity += m.SunIntensity * w;
                turned += w;
                sunRotation = Quaternion.Slerp(sunRotation, Quaternion.Euler(m.SunPitch, m.SunYaw, 0f), w / turned);
                skyLight += m.SkyLight * w; horizonLight += m.HorizonLight * w; groundLight += m.GroundLight * w;
                fog += m.FogColor * w; fogStart += m.FogStart * w; fogEnd += m.FogEnd * w;
                top += m.SkyTop * w; horizon += m.SkyHorizon * w; bottom += m.SkyBottom * w;
                cloud += m.CloudColor * w; cloudAmount += m.CloudAmount * w;
                exposure += m.Exposure * w; contrast += m.Contrast * w; saturation += m.Saturation * w;
                filter += m.ColorFilter * w; warmth += m.Warmth * w;
                shadows += m.ShadowTint * w; highlights += m.HighlightTint * w;
                vignette += m.Vignette * w; bloom += m.Bloom * w; threshold += m.BloomThreshold * w;
                heat += m.Heat * w; rays += m.RayStrength * w; rayColor += m.RayColor * w;
                wind += m.Wind * w; cloudShadow += m.CloudShadow * w;
                music += m.MusicLevel * w; worldAmbience += m.WorldAmbienceLevel * w;
            }

            _restoredWeight = Mathf.MoveTowards(_restoredWeight, _restored ? 1f : 0f, deltaTime / (_restored ? 2.2f : 0.1f));
            saturation += Mathf.Lerp(_mutedSaturation, _restoredSaturation, _restoredWeight);
            float flash = _restored ? Mathf.Sin(_restoredWeight * Mathf.PI) : 0f;

            // Heat: the picture never quite holds still.
            float time = Time.time;
            float shimmer = Mathf.Sin(time * 1.3f) * 0.6f + Mathf.Sin(time * 3.7f + 1.2f) * 0.4f;

            _color.postExposure.Override(exposure + heat * shimmer * 0.16f + flash * 0.5f);
            _color.contrast.Override(contrast);
            _color.saturation.Override(Mathf.Clamp(saturation, -100f, 100f));
            _color.colorFilter.Override(filter);
            _balance.temperature.Override(warmth + heat * shimmer * 4f);
            _split.shadows.Override(shadows);
            _split.highlights.Override(highlights);
            _vignette.intensity.Override(vignette);
            _bloom.intensity.Override(bloom + heat * 0.35f + flash * 1.5f);
            _bloom.threshold.Override(threshold);
            _lens.intensity.Override(heat * Mathf.Sin(time * 2.4f) * 0.05f);
            _lens.scale.Override(1f + heat * 0.02f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = skyLight;
            RenderSettings.ambientEquatorColor = horizonLight;
            RenderSettings.ambientGroundColor = groundLight;
            if (_controlFog)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = fog;
                RenderSettings.fogStartDistance = fogStart;
                RenderSettings.fogEndDistance = fogEnd;
            }
            if (_sun != null && _controlSun)
            {
                _sun.color = sunColor;
                _sun.intensity = sunIntensity;
                _sun.transform.rotation = sunRotation;
            }
            Vector3 towardSun = _sun != null ? -_sun.transform.forward : Vector3.up;
            if (_sky != null)
            {
                _sky.SetColor("_Top", top);
                _sky.SetColor("_Horizon", horizon);
                _sky.SetColor("_Bottom", bottom);
                _sky.SetColor("_CloudColor", cloud);
                _sky.SetFloat("_CloudAmount", cloudAmount);
                _sky.SetColor("_SunColor", sunColor);
                _sky.SetVector("_SunDirection", towardSun);
            }

            AtmosphereLook.Apply(_weights, _sky);
            if (_wind != null) _wind.Set(wind);
            if (_clouds != null) _clouds.Set(_sun, cloudShadow, wind);
            if (_shafts != null) _shafts.Set(focus, _camera, towardSun, rayColor, rays);
            if (_particles != null) _particles.Set(focus, _weights);
            bool quiet = _state == GameState.Paused || _state == GameState.Dead;
            if (_ambience != null) _ambience.Set(_weights, (_audio != null ? _audio.SfxVolume : 0.8f) * (quiet ? 0.3f : 1f));
            if (_audio != null) _audio.SetAreaMix(music, worldAmbience);
        }
    }
}
