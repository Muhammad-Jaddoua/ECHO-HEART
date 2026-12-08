using Unity.Cinemachine;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Added to the Cinemachine camera at runtime. Moves the camera's position only, never its rotation, so aiming
    /// is unaffected.
    /// </summary>
    public sealed class CameraShake : CinemachineExtension
    {
        private float _strength, _duration, _frequency, _age;

        /// <summary>Starts a shake unless a stronger one is still running.</summary>
        public void Play(float strength, float duration, float frequency)
        {
            if (strength <= Current()) return;
            _strength = strength;
            _duration = duration;
            _frequency = frequency;
            _age = 0f;
        }

        private float Current()
        {
            if (_duration <= 0f || _age >= _duration) return 0f;
            float left = 1f - _age / _duration;
            return _strength * left * left;
        }

        private void Update() => _age += Time.deltaTime; // stands still while the game is paused

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Finalize) return;
            float amount = Current();
            if (amount <= 0f) return;
            float t = _age * _frequency;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0f) * (2f * amount);
            state.PositionCorrection += state.RawOrientation * offset;
        }
    }
}
