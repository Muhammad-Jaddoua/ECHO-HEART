using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Uneven firelight, so the grotto entrance reads as burning and draws the eye.</summary>
    public sealed class Merged4Flicker : MonoBehaviour
    {
        [SerializeField] private Light[] _lights;
        [SerializeField, Range(0f, 0.6f)] private float _amount = 0.28f;
        private float[] _base;

        private void Awake()
        {
            _base = new float[_lights.Length];
            for (int i = 0; i < _lights.Length; i++) _base[i] = _lights[i] != null ? _lights[i].intensity : 0f;
        }

        private void Update()
        {
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                float noise = Mathf.PerlinNoise(Time.time * 3.1f, i * 7.3f) - 0.5f;
                _lights[i].intensity = _base[i] * (1f + noise * 2f * _amount);
            }
        }
    }
}
