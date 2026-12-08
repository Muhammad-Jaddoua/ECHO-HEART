using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>
    /// The fire enemy's breath: for a short moment after the windup, a cone in front of it burns the target.
    /// One breath is one attack, so it damages at most once however long the target stays in it.
    /// </summary>
    public class FlameEnemyAttack : EnemyAttackBehaviour
    {
        [SerializeField] private Transform _muzzle;
        [Tooltip("Reach of the flame; keep the definition's attack range below it.")]
        [SerializeField, Min(0.5f)] private float _range = 5f;
        [SerializeField, Range(5f, 90f)] private float _coneHalfAngle = 25f;
        [Tooltip("How long the breath lasts; matches the visual effect.")]
        [SerializeField, Min(0.05f)] private float _seconds = 0.6f;
        [Tooltip("Aim this high above the target's feet.")]
        [SerializeField] private float _aimHeight = 1f;

        private Transform _target;
        private float _burnUntil;
        private int _attackId;
        private int _damage;

        public override void Execute(EnemyDefinition definition, Transform target)
        {
            _target = target;
            _damage = definition.Damage;
            _attackId = AttackIds.Next();
            _burnUntil = Time.time + _seconds;
        }

        public override void Cancel() => _burnUntil = 0f;

        private void OnDisable() => Cancel();

        private void Update()
        {
            if (Time.time >= _burnUntil || _target == null) return;

            Vector3 origin = _muzzle != null ? _muzzle.position : transform.position + Vector3.up;
            Vector3 point = _target.position + Vector3.up * _aimHeight;
            Vector3 flat = Vector3.ProjectOnPlane(point - origin, Vector3.up);
            if (flat.magnitude > _range || Mathf.Abs(point.y - origin.y) > 2f) return;
            if (flat.magnitude > 1.2f && Vector3.Angle(transform.forward, flat) > _coneHalfAngle) return;
            // Walls stop the flame, so cover works.
            if (Physics.Linecast(origin, point, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore)) return;

            IDamageable victim = _target.GetComponentInParent<IDamageable>();
            victim?.TryApplyDamage(new DamageInfo(_damage, point, flat.normalized, Team.Enemy, _attackId, gameObject));
        }
    }
}
