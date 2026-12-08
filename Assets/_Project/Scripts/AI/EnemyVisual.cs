using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>Animator-driven look of a rigged enemy, following the brain's state.</summary>
    public class EnemyVisual : MonoBehaviour
    {
        private const float Blend = 0.1f;

        [SerializeField] private Animator _animator;
        [SerializeField] private EnemyBrain _brain;
        [SerializeField] private Health _health;
        [SerializeField, Min(0.1f)] private float _attackSeconds = 0.9f;
        [SerializeField, Min(0.1f)] private float _hitSeconds = 0.35f;

        [Header("Optional attack effect (e.g. flame breath)")]
        [SerializeField] private ParticleSystem _attackEffect;
        [SerializeField, Min(0f)] private float _effectDelay = 0.6f;
        [SerializeField, Min(0f)] private float _effectSeconds = 0.6f;
        [SerializeField] private TrailRenderer _swingTrail;

        private string _state;
        private float _lockedUntil;
        private float _effectFrom;
        private Vector3 _lastPosition;

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _state = null;
            _lockedUntil = 0f;
            _lastPosition = transform.position;
        }

        private void OnDisable()
        {
            _health.Damaged -= HandleDamaged;
            if (_attackEffect != null) _attackEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        // After Update, so an interrupted attack cuts the effect in the same frame.
        private void LateUpdate()
        {
            if (_swingTrail != null) _swingTrail.emitting = _state == "Attack" && Time.time < _lockedUntil;
            if (_attackEffect == null) return;
            bool active = _state == "Attack" && Time.time >= _effectFrom && Time.time < _effectFrom + _effectSeconds;
            if (active && !_attackEffect.isEmitting) _attackEffect.Play();
            else if (!active && _attackEffect.isEmitting) _attackEffect.Stop();
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;

            if (_brain.Current == EnemyBrain.State.Defeated) { Show("Death"); return; }
            if (_brain.Current == EnemyBrain.State.BeingInhaled) { Show("Hit"); return; }
            if (Time.time < _lockedUntil) return;

            Show(step.magnitude / Time.deltaTime > 0.3f ? "Move" : "Idle");
        }

        /// <summary>Wired to the brain's attack wind-up event.</summary>
        public void OnAttackWindup()
        {
            _effectFrom = Time.time + _effectDelay;
            OneShot("Attack", _attackSeconds);
        }

        private void HandleDamaged(DamageInfo info)
        {
            if (!_health.IsDead && Time.time >= _lockedUntil) OneShot("Hit", _hitSeconds);
        }

        private void OneShot(string state, float seconds)
        {
            _state = state;
            _lockedUntil = Time.time + seconds;
            _animator.CrossFadeInFixedTime(state, Blend, 0, 0f);
        }

        private void Show(string state)
        {
            if (_state == state) return;
            _state = state;
            _animator.CrossFadeInFixedTime(state, Blend);
        }
    }
}
