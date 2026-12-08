using System.Collections;
using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Makes taking a hit unmistakable: a short freeze, a shake of the model and a white/red flash.
    /// Presentation only; damage and invulnerability stay in Health.
    /// </summary>
    public class PlayerHitFeedback : MonoBehaviour
    {
        [SerializeField] private Health _health;
        [SerializeField] private Transform _model;
        [SerializeField] private Material _white;
        [SerializeField] private Material _red;
        [SerializeField, Min(0f)] private float _freezeSeconds = 0.1f;
        [SerializeField, Range(0.01f, 1f)] private float _freezeTimeScale = 0.05f;
        [SerializeField, Min(0.01f)] private float _flashStepSeconds = 0.07f;
        [Tooltip("Steps alternate flash and normal, starting with white.")]
        [SerializeField, Min(1)] private int _flashSteps = 7;
        [SerializeField, Min(0f)] private float _shakeDistance = 0.12f;

        private Renderer[] _renderers;
        private Material[][] _original;
        private Vector3 _rest;
        private Coroutine _routine;
        private bool _frozen;

        private void Awake()
        {
            _renderers = System.Array.FindAll(_model.GetComponentsInChildren<Renderer>(true),
                r => r is SkinnedMeshRenderer || r is MeshRenderer);
            _original = new Material[_renderers.Length][];
            for (int i = 0; i < _renderers.Length; i++) _original[i] = _renderers[i].sharedMaterials;
            _rest = _model.localPosition;
        }

        private void OnEnable() => _health.Damaged += HandleDamaged;

        private void OnDisable()
        {
            _health.Damaged -= HandleDamaged;
            Finish();
        }

        private void HandleDamaged(DamageInfo info)
        {
            Finish();
            _routine = StartCoroutine(Flash());
        }

        private IEnumerator Flash()
        {
            // Never touch time while the game is paused or already slowed by something else.
            if (Mathf.Approximately(Time.timeScale, 1f))
            {
                Time.timeScale = _freezeTimeScale;
                _frozen = true;
            }

            float duration = _flashStepSeconds * _flashSteps;
            // Unscaled time, so the flash keeps going through the freeze.
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                int step = (int)(t / _flashStepSeconds);
                Paint(step % 2 != 0 ? null : step % 4 == 0 ? _white : _red);

                bool shaking = t < _freezeSeconds;
                float side = Time.frameCount % 2 == 0 ? _shakeDistance : -_shakeDistance;
                _model.localPosition = shaking ? _rest + Vector3.right * side : _rest;
                if (!shaking) Thaw();
                yield return null;
            }

            _routine = null;
            Finish();
        }

        private void Paint(Material flash)
        {
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                // World feedback leaves a colour override on the renderers that would hide the flash colour.
                _renderers[i].SetPropertyBlock(null);
                if (flash == null)
                {
                    _renderers[i].sharedMaterials = _original[i];
                    continue;
                }
                var all = new Material[_original[i].Length];
                for (int m = 0; m < all.Length; m++) all[m] = flash;
                _renderers[i].sharedMaterials = all;
            }
        }

        private void Thaw()
        {
            if (!_frozen) return;
            _frozen = false;
            // If a menu changed the time scale meanwhile, it owns it now.
            if (Mathf.Approximately(Time.timeScale, _freezeTimeScale)) Time.timeScale = 1f;
        }

        private void Finish()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            Thaw();
            if (_renderers == null) return;
            Paint(null);
            _model.localPosition = _rest;
        }
    }
}
