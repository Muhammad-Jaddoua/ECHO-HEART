using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>Animator-driven look of a boss: each telegraph plays the clip of the attack it warns about.</summary>
    public class BossVisual : MonoBehaviour
    {
        private const float Blend = 0.15f;

        [SerializeField] private Animator _animator;
        [SerializeField] private BossBrain _brain;
        [SerializeField] private Health _health;
        [SerializeField, Min(0.1f)] private float _hitSeconds = 0.4f;

        private string _state;
        private float _lockedUntil;
        private Vector3 _lastPosition;

        private void OnEnable()
        {
            _health.Damaged += HandleDamaged;
            _state = null;
            _lockedUntil = 0f;
            _lastPosition = transform.position;
        }

        private void OnDisable() => _health.Damaged -= HandleDamaged;

        private void Update()
        {
            if (Time.deltaTime <= 0f) return;
            Vector3 step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;

            switch (_brain.Current)
            {
                case BossBrain.State.Defeated:
                    Show("Death");
                    break;
                case BossBrain.State.Telegraph:
                case BossBrain.State.Attack:
                    Show(_brain.CurrentAttack == BossBrain.AttackKind.Slam ? "Slam" : "Ranged");
                    break;
                default:
                    if (Time.time >= _lockedUntil)
                        Show(step.magnitude / Time.deltaTime > 0.2f ? "Move" : "Idle");
                    break;
            }
        }

        private void HandleDamaged(DamageInfo info)
        {
            // Never interrupt a telegraph: the player has to be able to read the warning.
            bool free = _brain.Current == BossBrain.State.Idle || _brain.Current == BossBrain.State.Recover;
            if (_health.IsDead || !free || Time.time < _lockedUntil) return;
            _state = "Hit";
            _lockedUntil = Time.time + _hitSeconds;
            _animator.CrossFadeInFixedTime("Hit", Blend, 0, 0f);
        }

        private void Show(string state)
        {
            if (_state == state) return;
            _state = state;
            _animator.CrossFadeInFixedTime(state, Blend);
        }
    }
}
