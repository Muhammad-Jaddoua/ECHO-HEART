using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Echoheart.World
{
    /// <summary>Slow cloud shadows drifting over the ground, drawn as a moving cookie on the sun.</summary>
    public sealed class CloudShadows : MonoBehaviour
    {
        private const int Resolution = 128;

        [SerializeField, Min(10f)] private float _patternMetres = 90f;
        [SerializeField, Min(0f)] private float _driftSpeed = 2.2f;
        [SerializeField] private Vector2 _driftDirection = new Vector2(1f, 0.35f);

        private Texture2D _texture;
        private Light _sun;
        private Texture _oldCookie;
        private float _baked = -1f;
        private Vector2 _offset;

        public void Set(Light sun, float strength, float wind)
        {
            if (sun == null) return;
            if (_sun != sun)
            {
                _sun = sun;
                _oldCookie = sun.cookie;
            }
            if (_texture == null || Mathf.Abs(strength - _baked) > 0.03f) Bake(strength);
            if (sun.cookie != _texture) sun.cookie = _texture;

            UniversalAdditionalLightData data = sun.GetUniversalAdditionalLightData();
            data.lightCookieSize = Vector2.one * _patternMetres;
            _offset += _driftDirection.normalized * (_driftSpeed * Mathf.Max(0.2f, wind) * Time.deltaTime);
            _offset = new Vector2(Mathf.Repeat(_offset.x, _patternMetres), Mathf.Repeat(_offset.y, _patternMetres));
            data.lightCookieOffset = _offset;
        }

        private void Bake(float strength)
        {
            if (_texture == null)
                _texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "CloudShadows" };
            var pixels = new Color32[Resolution * Resolution];
            for (int y = 0; y < Resolution; y++)
            for (int x = 0; x < Resolution; x++)
            {
                float u = x / (float)Resolution, v = y / (float)Resolution;
                float noise = Tiling(u, v, 3f) * 0.65f + Tiling(u, v, 7f) * 0.35f;
                float cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.62f, noise));
                byte light = (byte)(255f * (1f - strength * cloud));
                pixels[y * Resolution + x] = new Color32(light, light, light, light);
            }
            _texture.SetPixels32(pixels);
            _texture.Apply();
            _baked = strength;
        }

        // Cross-fades four offset samples so the pattern repeats without a seam.
        private static float Tiling(float u, float v, float scale)
        {
            float a = Mathf.PerlinNoise(u * scale, v * scale);
            float b = Mathf.PerlinNoise((u - 1f) * scale, v * scale);
            float c = Mathf.PerlinNoise(u * scale, (v - 1f) * scale);
            float d = Mathf.PerlinNoise((u - 1f) * scale, (v - 1f) * scale);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        private void OnDisable()
        {
            if (_sun != null) _sun.cookie = _oldCookie;
            _sun = null;
        }

        private void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }
    }
}
