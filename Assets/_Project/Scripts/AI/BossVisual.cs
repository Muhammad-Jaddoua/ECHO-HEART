using Echoheart.Combat;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>Animator-driven look of a boss: each telegraph plays the clip of the attack it warns about.</summary>
    public class BossVisual : MonoBehaviour
    {
        private const float Blend = 0.15f;
        private const float SlamDrop = 0.82f; // telegraph progress where the raised fist starts to fall

        [SerializeField] private Animator _animator;
        [SerializeField] private BossBrain _brain;
        [SerializeField] private Health _health;
        [SerializeField, Min(0.1f)] private float _hitSeconds = 0.4f;
        [Header("Slam clip frames (normalized time)")]
        [SerializeField, Range(0f, 1f)] private float _slamApex = 0.37f;
        [SerializeField, Range(0f, 1f)] private float _slamImpact = 0.59f;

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
                    if (_brain.CurrentAttack == BossBrain.AttackKind.Slam) ShowSlam();
                    else Show("Ranged");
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

        // The clip is scrubbed, not played, so the fist reaches the ground on the exact frame the damage lands:
        // an eased raise, then a fast drop, and the impact pose is held while the attack is active.
        private void ShowSlam()
        {
            _state = "Slam";
            float progress = _brain.Current == BossBrain.State.Attack ? 1f : _brain.TelegraphProgress;
            float time;
            if (progress < SlamDrop) time = _slamApex * Mathf.SmoothStep(0f, 1f, progress / SlamDrop);
            else
            {
                float fall = (progress - SlamDrop) / (1f - SlamDrop);
                time = Mathf.Lerp(_slamApex, _slamImpact, fall * fall);
            }
            _animator.Play("Slam", 0, time);
        }

        private void Show(string state)
        {
            if (_state == state) return;
            _state = state;
            _animator.CrossFadeInFixedTime(state, Blend);
        }
    }
}
