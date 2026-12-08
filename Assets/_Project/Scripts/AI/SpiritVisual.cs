using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>
    /// Code-driven motion for the floating elemental placeholders, which have no rig:
    /// bob while idle, spin their shards, swell before a shot, shake when inhaled, shrink when defeated.
    /// </summary>
    public class SpiritVisual : MonoBehaviour
    {
        [SerializeField] private EnemyBrain _brain;
        [SerializeField] private Transform _body;
        [SerializeField] private Transform _orbit;
        [SerializeField] private float _bobHeight = 0.12f;
        [SerializeField] private float _bobSpeed = 2.5f;
        [SerializeField] private float _orbitDegreesPerSecond = 90f;
        [SerializeField, Min(0.1f)] private float _attackSeconds = 0.6f;

        private Vector3 _restPosition;
        private float _attackStarted = -10f;
        private float _deathScale = 1f;

        private void Awake() => _restPosition = _body.localPosition;

        private void OnEnable()
        {
            _attackStarted = -10f;
            _deathScale = 1f;
        }

        private void Update()
        {
            _orbit.Rotate(0f, _orbitDegreesPerSecond * Time.deltaTime, 0f, Space.Self);

            Vector3 offset = Vector3.up * (Mathf.Sin(Time.time * _bobSpeed) * _bobHeight);
            Vector3 scale = Vector3.one;

            float attack = (Time.time - _attackStarted) / _attackSeconds;
            if (attack >= 0f && attack < 1f)
            {
                float swell = Mathf.Sin(attack * Mathf.PI);
                scale = new Vector3(1f + 0.25f * swell, 1f - 0.15f * swell, 1f + 0.25f * swell);
            }

            if (_brain.Current == EnemyBrain.State.BeingInhaled)
                offset += Random.insideUnitSphere * 0.07f;

            if (_brain.Current == EnemyBrain.State.Defeated)
                _deathScale = Mathf.MoveTowards(_deathScale, 0f, 2f * Time.deltaTime);
            else
                _deathScale = 1f;

            _body.localPosition = _restPosition + offset;
            _body.localScale = scale * _deathScale;
        }

        /// <summary>Wired to the brain's attack wind-up event.</summary>
        public void OnAttackWindup() => _attackStarted = Time.time;
    }
}
