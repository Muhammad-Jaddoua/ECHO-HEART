using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Third-person movement on a CharacterController: camera-relative walking with acceleration,
    /// turning to face the move direction, gravity, and a jump with coyote time and input buffering
    /// so jumps at ledges feel fair. Other systems stop movement with <see cref="SetMovementLocked"/>
    /// and reposition the player with <see cref="Teleport"/> (retry, fall respawn).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Movement is relative to this. Defaults to the main camera.")]
        [SerializeField] private Transform _cameraTransform;

        [Header("Walking")]
        [SerializeField, Min(0f)] private float _moveSpeed = 6f;
        [Tooltip("Move speed multiplier while Sprint (Left Shift) is held.")]
        [SerializeField, Min(1f)] private float _sprintMultiplier = 1.6f;
        [SerializeField, Min(0f)] private float _acceleration = 40f;
        [SerializeField, Min(0f)] private float _deceleration = 50f;
        [Tooltip("Fraction of ground acceleration available in the air.")]
        [SerializeField, Range(0f, 1f)] private float _airControl = 0.6f;
        [SerializeField, Min(0f)] private float _turnSpeedDegrees = 720f;

        [Header("Jumping")]
        [SerializeField, Min(0f)] private float _jumpHeight = 1.6f;
        [SerializeField] private float _gravity = -30f;
        [Tooltip("Extra gravity multiplier while falling, for a snappier arc.")]
        [SerializeField, Min(1f)] private float _fallGravityMultiplier = 1.6f;
        [SerializeField] private float _maxFallSpeed = -40f;
        [Tooltip("Seconds after walking off a ledge during which a jump is still allowed.")]
        [SerializeField, Min(0f)] private float _coyoteSeconds = 0.12f;

        [Header("Rolling")]
        [SerializeField, Min(0f)] private float _rollSpeed = 13f;
        [SerializeField, Min(0.1f)] private float _rollSeconds = 0.42f;
        [Tooltip("Seconds after a roll before the next one can start.")]
        [SerializeField, Min(0f)] private float _rollCooldown = 0.25f;

        [Header("Swimming")]
        [SerializeField, Min(0f)] private float _swimSpeed = 3.8f;
        [SerializeField, Min(1f)] private float _swimSprintMultiplier = 1.7f;
        [Tooltip("How far below the water surface the feet float.")]
        [SerializeField, Min(0f)] private float _floatDepth = 0.48f;

        private CharacterController _controller;
        private float _waterSurface, _leavingWaterUntil;
        private Vector3 _rollDirection;
        private float _rollUntil, _nextRollAt, _rollExitSpeed;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _lastGroundedAt = float.NegativeInfinity;
        private bool _jumpedSinceGrounded;
        private bool _movementLocked;
        private float _facingHeldUntil;

        public bool IsGrounded { get; private set; }
        /// <summary>A roll owns the body: no jumping, attacking or inhaling until it ends.</summary>
        public bool IsRolling => Time.time < _rollUntil;
        public float RollSeconds => _rollSeconds;
        public bool IsSwimming { get; private set; }
        public bool IsSwimSprinting => IsSwimming && !_movementLocked && _input.SprintHeld
            && _horizontalVelocity.magnitude > _swimSpeed * 1.1f;

        /// <summary>Called by whatever knows where the water is. Swimming floats the body at the surface.</summary>
        public void SetSwimming(bool swimming, float surfaceHeight)
        {
            if (swimming && Time.time < _leavingWaterUntil) swimming = false;
            if (swimming && !IsSwimming) { _rollUntil = 0f; _verticalVelocity *= 0.35f; }
            IsSwimming = swimming;
            _waterSurface = surfaceHeight;
        }
        public Vector3 Velocity => _horizontalVelocity + Vector3.up * _verticalVelocity;
        /// <summary>Optional ground surface grip. One preserves the original movement response.</summary>
        public float GroundTraction { get; set; } = 1f;
        /// <summary>0..1 of max walk speed; drives walk animation.</summary>
        public float NormalizedSpeed => _moveSpeed > 0f ? _horizontalVelocity.magnitude / _moveSpeed : 0f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_cameraTransform == null && Camera.main != null) _cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            UpdateGrounded();
            TryStartRoll();
            UpdateHorizontal(dt);
            UpdateVertical(dt);

            CollisionFlags flags = _controller.Move((_horizontalVelocity + Vector3.up * _verticalVelocity) * dt);

            // Hitting a ceiling ends the jump instead of hovering against it.
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;
        }

        /// <summary>Stops walking/jumping input (death, menus). Gravity still applies.</summary>
        public void SetMovementLocked(bool locked)
        {
            _movementLocked = locked;
            if (locked) { _horizontalVelocity = Vector3.zero; _rollUntil = 0f; }
        }

        /// <summary>
        /// Turns the spirit instantly to a flat world direction (attacking or inhaling toward the camera aim).
        /// For <paramref name="holdSeconds"/> walking does not turn it back, so it can strafe while aiming.
        /// </summary>
        public void FaceDirection(Vector3 direction, float holdSeconds = 0f)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f || IsRolling) return;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
            _facingHeldUntil = Mathf.Max(_facingHeldUntil, Time.time + holdSeconds);
        }

        /// <summary>Moves the player instantly, clearing momentum. CharacterController must be off to set position.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            ResetMotion();
        }

        /// <summary>Clears momentum without moving. For flow code that repositions the player itself (respawn hooks).</summary>
        public void ResetMotion()
        {
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _jumpedSinceGrounded = false;
            _facingHeldUntil = 0f;
            _rollUntil = 0f;
            IsSwimming = false;
            _leavingWaterUntil = 0f;
        }

        // Rolls toward the held direction, or straight ahead when standing still.
        private void TryStartRoll()
        {
            if (_movementLocked || IsSwimming || !IsGrounded || IsRolling || Time.time < _nextRollAt || !_input.RollPressed) return;
            Vector3 wanted = CameraRelative(_input.Move);
            _rollDirection = wanted.sqrMagnitude > 0.01f ? wanted.normalized : transform.forward;
            _rollExitSpeed = wanted.sqrMagnitude > 0.01f ? _moveSpeed * (_input.SprintHeld ? _sprintMultiplier : 1f) : 0f;
            transform.rotation = Quaternion.LookRotation(_rollDirection, Vector3.up);
            _facingHeldUntil = 0f;
            _rollUntil = Time.time + _rollSeconds;
            _nextRollAt = _rollUntil + _rollCooldown;
        }

        private void UpdateGrounded()
        {
            // isGrounded reflects the previous Move; only treat it as grounded when not rising from a jump.
            IsGrounded = !IsSwimming && _controller.isGrounded && _verticalVelocity <= 0f;
            if (IsGrounded)
            {
                _lastGroundedAt = Time.time;
                _jumpedSinceGrounded = false;
            }
        }

        private void UpdateHorizontal(float dt)
        {
            if (IsRolling)
            {
                // Fast at first, easing into the run speed so momentum carries out of the roll.
                float left = Mathf.Clamp01((_rollUntil - Time.time) / _rollSeconds);
                float end = Mathf.Max(_rollExitSpeed, _moveSpeed * 0.5f);
                _horizontalVelocity = _rollDirection * Mathf.Lerp(end, _rollSpeed, Mathf.Sqrt(left));
                return;
            }
            float speed = _input.SprintHeld ? _moveSpeed * _sprintMultiplier : _moveSpeed;
            if (IsSwimming) speed = _input.SprintHeld ? _swimSpeed * _swimSprintMultiplier : _swimSpeed;
            Vector3 desired = _movementLocked ? Vector3.zero : CameraRelative(_input.Move) * speed;

            float rate = desired.sqrMagnitude > 0.0001f ? _acceleration : _deceleration;
            if (IsGrounded) rate *= Mathf.Clamp(GroundTraction, .08f, 1f);
            if (!IsGrounded) rate *= IsSwimming ? 0.4f : _airControl;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, desired, rate * dt);

            if (desired.sqrMagnitude > 0.0001f && Time.time >= _facingHeldUntil)
            {
                Quaternion target = Quaternion.LookRotation(desired, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeedDegrees * dt);
            }
        }

        private void UpdateVertical(float dt)
        {
            if (IsSwimming)
            {
                if (!_movementLocked && _input.ConsumeJump())
                {
                    // A kick out of the water, enough to get up onto a bank.
                    _verticalVelocity = Mathf.Sqrt(2f * _jumpHeight * -_gravity);
                    _leavingWaterUntil = Time.time + 0.35f;
                    IsSwimming = false;
                    _jumpedSinceGrounded = true;
                    return;
                }
                float lift = Mathf.Clamp((_waterSurface - _floatDepth - transform.position.y) * 5f, -2.5f, 3f);
                _verticalVelocity = Mathf.MoveTowards(_verticalVelocity, lift, 30f * dt);
                return;
            }

            bool canJump = !_movementLocked && !IsRolling && !_jumpedSinceGrounded && Time.time - _lastGroundedAt <= _coyoteSeconds;
            if (canJump && _input.ConsumeJump())
            {
                _verticalVelocity = Mathf.Sqrt(2f * _jumpHeight * -_gravity);
                _jumpedSinceGrounded = true;
                IsGrounded = false;
                return;
            }

            if (IsGrounded)
            {
                // Small constant push keeps the controller snapped to slopes and steps.
                _verticalVelocity = -2f;
                return;
            }

            float multiplier = _verticalVelocity < 0f ? _fallGravityMultiplier : 1f;
            _verticalVelocity = Mathf.Max(_maxFallSpeed, _verticalVelocity + _gravity * multiplier * dt);
        }

        private Vector3 CameraRelative(Vector2 input)
        {
            Transform basis = _cameraTransform != null ? _cameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(basis.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(basis.right, Vector3.up).normalized;
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }
    }
}
