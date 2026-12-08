using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Picks the hero's animation from gameplay state. Reads only: gameplay timing never depends on it.
    /// Roll and swim are called by their mechanics through <see cref="PlayRoll"/> and <see cref="SetSwimming"/>.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        private const float Blend = 0.1f;

        [SerializeField] private Animator _animator;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerInhale _inhale;
        [SerializeField] private PlayerAbilityHolder _holder;
        [SerializeField] private Health _health;
        [SerializeField] private Transform _model;
        [SerializeField] private GameObject _swordProp;
        [SerializeField] private ParticleSystem _fireEffect;
        [SerializeField] private GameObject _inhaleVortex;
        [SerializeField] private TrailRenderer _swingTrail;
        [SerializeField, Min(0.1f)] private float _attackSeconds = 0.45f;
        [SerializeField, Min(0.1f)] private float _hitSeconds = 0.3f;
        [SerializeField] private float _swimTiltDegrees = 65f;

        private string _state;
        private float _lockedUntil;
        private bool _swimming;
        private Quaternion _modelRest;

        private void Awake() => _modelRest = _model.localRotation;

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _state = null;
            _lockedUntil = 0f;
        }

        private void OnDisable() => _health.Damaged -= HandleDamaged;

        private void Update()
        {
            if (_swordProp != null)
                _swordProp.SetActive(_holder.Current != null && _holder.Current.Type == AbilityType.Sword);

            bool flaming = _holder.IsFlaming && !_health.IsDead;
            bool sucking = _inhale.IsSucking && !_health.IsDead;

            Spray(_fireEffect, flaming);
            if (_inhaleVortex != null && _inhaleVortex.activeSelf != sucking) _inhaleVortex.SetActive(sucking);

            if (_swingTrail != null) _swingTrail.emitting = _state == "Sword" && Time.time < _lockedUntil;

            // Swimming has no clip in the pack, so the walk cycle is tipped forward.
            Quaternion tilt = _swimming ? Quaternion.Euler(_swimTiltDegrees, 0f, 0f) : Quaternion.identity;
            _model.localRotation = Quaternion.Slerp(_model.localRotation, tilt * _modelRest, 8f * Time.deltaTime);

            if (_health.IsDead)
            {
                Show("Death");
                _lockedUntil = 0f;
                return;
            }

            if (Time.time < _lockedUntil) return;

            if (_swimming) Show("Swim");
            else if (flaming) Show("Magic");
            else if (sucking) Show("Inhale");
            else if (!_motor.IsGrounded) Show("Air");
            else if (_motor.NormalizedSpeed > 0.5f) Show("Run");
            else if (_motor.NormalizedSpeed > 0.05f) Show("Walk");
            else Show("Idle");
        }

        /// <summary>Wired to the ability holder's attack event.</summary>
        public void OnAttack()
        {
            if (_holder.Current == null) return;
            OneShot(_holder.Current.Type == AbilityType.Sword ? "Sword" : "Bow", _attackSeconds);
        }

        public void PlayRoll(float duration) => OneShot("Roll", duration);

        public void SetSwimming(bool swimming) => _swimming = swimming;

        private void HandleDamaged(DamageInfo info)
        {
            if (_health.IsDead) return;
            // A hit interrupts anything and snaps straight into the recoil: a blend would stall in the hit freeze.
            _state = "Hit";
            _lockedUntil = Time.time + _hitSeconds;
            _animator.Play("Hit", 0, 0.2f);
        }

        private static void Spray(ParticleSystem effect, bool on)
        {
            if (effect == null) return;
            if (on && !effect.isEmitting) effect.Play(true);
            else if (!on && effect.isEmitting) effect.Stop(true);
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
