using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Picks the hero's animation from gameplay state. Reads only: gameplay timing never depends on it.
    /// Roll and swimming follow the motor.
    /// </summary>
    public class PlayerVisual : MonoBehaviour
    {
        private const float Blend = 0.1f;
        private const int Body = 0, Arms = 1; // animator layers; Arms is masked to the spine and above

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
        [SerializeField] private float _swimTiltDegrees = 70f;
        [Tooltip("Upright-ish lean while treading water.")]
        [SerializeField] private float _treadTiltDegrees = 12f;
        [Tooltip("Lifts and re-centres the model when it lies flat, so the head stays above water.")]
        [SerializeField] private Vector3 _swimLift = new Vector3(0f, 0.34f, -0.4f);

        private string _state;
        private string _arms, _oneShot;
        private float _armsWeight;
        private float _lockedUntil, _oneShotUntil;
        private bool _swimming, _rolling;
        private Vector3 _modelHome;
        private Quaternion _modelRest;

        private void Awake()
        {
            _modelRest = _model.localRotation;
            _modelHome = _model.localPosition;
        }

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _state = null;
            _arms = null;
            _lockedUntil = 0f;
            _oneShotUntil = 0f;
            SetArms(0f);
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

            if (_swingTrail != null) _swingTrail.emitting = _oneShot == "Sword" && Time.time < _oneShotUntil;

            // The pack has no swim clip: the body leans flat when moving and PlayerSwimPose adds the strokes.
            _swimming = _motor.IsSwimming;
            bool stroking = _swimming && _motor.NormalizedSpeed > 0.15f;
            float lean = stroking ? _swimTiltDegrees : _swimming ? _treadTiltDegrees : 0f;
            Vector3 home = _modelHome + (stroking ? _swimLift : Vector3.zero);
            _model.localRotation = Quaternion.Slerp(_model.localRotation, Quaternion.Euler(lean, 0f, 0f) * _modelRest, 7f * Time.deltaTime);
            _model.localPosition = Vector3.Lerp(_model.localPosition, home, 7f * Time.deltaTime);

            if (_health.IsDead)
            {
                Show("Death");
                _lockedUntil = 0f;
                _oneShotUntil = 0f;
                SetArms(0f);
                return;
            }

            if (_motor.IsRolling && !_rolling) PlayRoll(_motor.RollSeconds);
            _rolling = _motor.IsRolling;

            if (Time.time < _lockedUntil)
            {
                SetArms(0f); // a hit or roll takes the whole body
                return;
            }

            // The arms act while the legs keep doing whatever movement asks for.
            string action = Time.time < _oneShotUntil ? _oneShot : flaming ? "Magic" : sucking ? "Inhale" : null;
            if (action != null && action != _arms) _animator.CrossFadeInFixedTime(action, Blend, Arms);
            _arms = action;
            SetArms(Mathf.MoveTowards(_armsWeight, action != null ? 1f : 0f, Time.deltaTime / Blend));

            if (_swimming) Show("Swim");
            else if (!_motor.IsGrounded) Show("Air");
            else if (_motor.NormalizedSpeed > 0.05f) Show(Stride());
            else Show(action ?? "Idle"); // standing still, the whole body joins the action
        }

        // Forward, sideways or backward, judged by where the spirit walks compared with where it faces.
        private string Stride()
        {
            Vector3 local = transform.InverseTransformDirection(_motor.Velocity);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(angle) > 130f) return "WalkBack";
            if (angle > 55f) return "StrafeRight";
            if (angle < -55f) return "StrafeLeft";
            return _motor.NormalizedSpeed > 0.5f ? "Run" : "Walk";
        }

        private void SetArms(float weight)
        {
            _armsWeight = weight;
            if (_animator.layerCount > Arms) _animator.SetLayerWeight(Arms, weight);
        }

        /// <summary>Wired to the ability holder's attack event.</summary>
        public void OnAttack()
        {
            if (_holder.Current == null) return;
            _oneShot = _holder.Current.Type == AbilityType.Sword ? "Sword" : "Bow";
            _oneShotUntil = Time.time + _attackSeconds;
            _arms = _oneShot;
            _animator.CrossFadeInFixedTime(_oneShot, Blend, Arms, 0f);
            if (_motor.IsGrounded && _motor.NormalizedSpeed <= 0.05f)
            {
                _state = _oneShot;
                _animator.CrossFadeInFixedTime(_oneShot, Blend, Body, 0f);
            }
        }

        public void PlayRoll(float duration) => OneShot("Roll", duration);

        /// <summary>True while an attack or the inhale is using the arms.</summary>
        public bool ArmsBusy => _armsWeight > 0.05f;

        private void HandleDamaged(DamageInfo info)
        {
            if (_health.IsDead) return;
            // A hit interrupts anything and snaps straight into the recoil: a blend would stall in the hit freeze.
            _state = "Hit";
            _lockedUntil = Time.time + _hitSeconds;
            _animator.Play("Hit", Body, 0.2f);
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
            _animator.CrossFadeInFixedTime(state, Blend, Body, 0f);
        }

        private void Show(string state)
        {
            if (_state == state) return;
            _state = state;
            _animator.CrossFadeInFixedTime(state, Blend, Body);
        }
    }
}
