using Echoheart.Audio;
using Echoheart.Core;
using Echoheart.Player;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Puts the player into swimming where the water is deep enough, and makes the splashes and swim sounds.
    /// Shallow rivers are only waded through.
    /// </summary>
    [DefaultExecutionOrder(-20)] // decide before the motor moves
    public sealed class Merged4Swim : MonoBehaviour
    {
        [SerializeField] private Merged4Water _water;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private WorldAudioV15 _audio;
        [SerializeField] private Material _splashMaterial;
        [Tooltip("Soft stroke sounds, picked in turn.")]
        [SerializeField] private AudioClip[] _strokes;
        [SerializeField] private AudioClip _splash;
        [SerializeField, Range(0f, 1f)] private float _strokeVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _splashVolume = 0.55f;
        [Tooltip("Swimming starts at this water depth and stops below the exit depth.")]
        [SerializeField] private float _enterDepth = 0.8f;
        [SerializeField] private float _exitDepth = 0.68f;
        [SerializeField] private float _strokeSeconds = 0.8f;

        private ParticleSystem _drops, _rings;
        private AudioSource _voice;
        private int _stroke;
        private bool _swimming, _wading;
        private float _nextStroke, _nextWake, _surface;

        private void Awake()
        {
            _drops = Build("Water drops", 0.6f, 1.6f, ParticleSystemRenderMode.Billboard);
            _rings = Build("Water rings", 0f, 0f, ParticleSystemRenderMode.HorizontalBillboard);
            var grow = _rings.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.25f, 1f, 1f));
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
        }

        private void Update()
        {
            if (_water == null || _motor == null || Time.timeScale <= 0f) return;
            Vector3 position = _motor.transform.position;

            bool over = _water.TrySurface(position.x, position.z, out float surface);
            float depth = 0f;
            if (over && Physics.Raycast(new Vector3(position.x, surface + 0.05f, position.z), Vector3.down,
                    out RaycastHit bed, 20f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                depth = surface - bed.point.y;
            // Feet well under the surface: a bridge or a jump over the water does not count.
            bool inWater = over && position.y < surface - 0.15f;
            bool swim = inWater && depth > (_swimming ? _exitDepth : _enterDepth) && position.y < surface - 0.35f;
            _motor.SetSwimming(swim, surface);
            swim = _motor.IsSwimming;
            if (over) _surface = surface;

            float speed = new Vector2(_motor.Velocity.x, _motor.Velocity.z).magnitude;
            Vector3 top = new Vector3(position.x, _surface + 0.03f, position.z);
            if (inWater != _wading)
            {
                float force = Mathf.Clamp01(0.45f + Mathf.Abs(_motor.Velocity.y) * 0.1f + speed * 0.05f);
                if (_surface - position.y < 2f) Splash(top, force);
                _wading = inWater;
            }
            else if (swim != _swimming) Splash(top, 0.7f);
            _swimming = swim;

            if (inWater && speed > 0.8f && Time.time >= _nextWake)
            {
                Vector3 ahead = _motor.Velocity.normalized * (swim ? 0.45f : 0f);
                Emit(_drops, top + ahead, _motor.IsSwimSprinting ? 12 : swim ? 6 : 3, 0.12f, 2f, 0.35f);
                Emit(_rings, top, 1, 1.3f, 0f, 0.7f);
                _nextWake = Time.time + (_motor.IsSwimSprinting ? 0.12f : 0.24f);
            }
            if (swim && Time.time >= _nextStroke)
            {
                if (speed > 0.8f && _strokes != null && _strokes.Length > 0) Play(_strokes[_stroke++ % _strokes.Length], _strokeVolume);
                else Emit(_rings, top, 1, 1.6f, 0f, 1.1f);
                _nextStroke = Time.time + (_motor.IsSwimSprinting ? _strokeSeconds * 0.65f : _strokeSeconds);
            }
        }

        private void Splash(Vector3 at, float force)
        {
            Emit(_drops, at, Mathf.RoundToInt(45f * force), 0.16f, 5.5f * force, 0.7f);
            Emit(_rings, at, 1, 2.8f * force, 0f, 0.8f);
            Emit(_rings, at, 1, 1.6f * force, 0f, 0.55f);
            Play(_splash, _splashVolume * force);
        }

        // One voice at a time at the player's effects volume, with a little pitch change so it never repeats exactly.
        private void Play(AudioClip clip, float volume)
        {
            if (clip == null || _voice == null) return;
            _voice.pitch = Random.Range(0.92f, 1.08f);
            _voice.PlayOneShot(clip, volume * (_audio != null ? _audio.SfxVolume : 0.8f));
        }

        private void Emit(ParticleSystem system, Vector3 at, int count, float size, float speed, float seconds)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 spread = Random.insideUnitCircle;
                var one = new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(spread.x, 0f, spread.y) * (speed > 0f ? 0.3f : 0f),
                    velocity = speed > 0f ? new Vector3(spread.x * 0.5f, Random.Range(0.4f, 1f), spread.y * 0.5f) * speed : Vector3.zero,
                    startSize = size * Random.Range(0.7f, 1.25f),
                    startLifetime = seconds * Random.Range(0.75f, 1.15f),
                    startColor = speed > 0f ? new Color(0.9f, 0.98f, 1f, 0.95f) : new Color(0.85f, 0.97f, 1f, 0.5f),
                };
                system.Emit(one, 1);
            }
        }

        private ParticleSystem Build(string label, float gravity, float stretch, ParticleSystemRenderMode mode)
        {
            var holder = new GameObject(label);
            holder.transform.SetParent(transform, false);
            var system = holder.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            main.maxParticles = 300;
            main.playOnAwake = false;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = _splashMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            system.Play();
            return system;
        }
    }
}
