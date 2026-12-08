using Echoheart.Player;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Springy stretch on take-off and squash on landing. Scales the visual only; collision is untouched.</summary>
    public sealed class SquashStretch : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.4f)] private float _jumpStretch = 0.18f;
        [SerializeField, Range(0f, 0.5f)] private float _landSquash = 0.28f;
        [Tooltip("Fall speed that gives the full landing squash.")]
        [SerializeField, Min(1f)] private float _hardLanding = 12f;
        [SerializeField, Min(1f)] private float _stiffness = 260f;
        [SerializeField, Min(0f)] private float _damping = 16f;

        private PlayerMotor _motor;
        private Transform _visual;
        private Vector3 _rest;
        private float _stretch, _speed, _fall;
        private bool _wasGrounded = true;

        /// <summary>Which character to animate. Its child called "Visual" is the part that squashes.</summary>
        public void Follow(PlayerMotor motor)
        {
            _motor = motor;
            _visual = motor.transform.Find("Visual");
            if (_visual != null) _rest = _visual.localScale;
        }

        private void LateUpdate()
        {
            if (_motor == null || _visual == null) return;
            float delta = Mathf.Min(Time.deltaTime, 0.033f);
            bool grounded = _motor.IsGrounded;
            if (_wasGrounded && !grounded && _motor.Velocity.y > 2f) _stretch = _jumpStretch;
            else if (!_wasGrounded && grounded && _fall > 3f) _stretch = -_landSquash * Mathf.Clamp01(_fall / _hardLanding);
            _wasGrounded = grounded;
            _fall = grounded ? 0f : -_motor.Velocity.y;

            _speed += (-_stiffness * _stretch - _damping * _speed) * delta;
            _stretch += _speed * delta;
            float wide = 1f - _stretch * 0.5f;
            _visual.localScale = Vector3.Scale(_rest, new Vector3(wide, 1f + _stretch, wide));
        }

        private void OnDisable()
        {
            if (_visual != null) _visual.localScale = _rest;
            _stretch = _speed = 0f;
        }
    }
}
