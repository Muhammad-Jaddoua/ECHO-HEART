using System;
using System.Collections.Generic;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Echoheart.Combat
{
    /// <summary>
    /// Shared hit points for player, enemies, and boss. Enforces the hit rules in one place:
    /// no friendly fire, short invulnerability after a hit, and each AttackId counts once.
    /// Other systems react through the C# events (code) or UnityEvents (inspector hooks for feedback).
    /// </summary>
    public class Health : MonoBehaviour, IDamageable
    {
        private const int RememberedAttackIds = 32;

        [SerializeField] private Team _team = Team.Enemy;
        [SerializeField, Min(1)] private int _maxHealth = 3;
        [Tooltip("Seconds after a hit during which further hits are ignored. Player ~0.6, enemies ~0.")]
        [SerializeField, Min(0f)] private float _invulnerabilitySeconds;

        [Header("Inspector hooks (feedback: flash, sound, VFX)")]
        [SerializeField] private UnityEvent _onDamaged;
        [SerializeField] private UnityEvent _onDied;

        private readonly Queue<int> _recentAttackOrder = new Queue<int>();
        private readonly HashSet<int> _recentAttackIds = new HashSet<int>();
        private float _invulnerableUntil;
        // Run rewards (e.g. all relics found) raise the cap without touching the authored base value.
        private int _bonusMax;

        public event Action<DamageInfo> Damaged;
        public event Action Died;
        /// <summary>(current, max) on every change, including resets.</summary>
        public event Action<int, int> Changed;

        public Team Team => _team;
        public int Current { get; private set; }
        public int Max => _maxHealth + _bonusMax;
        /// <summary>Extra max health currently granted; add to it so separate rewards stack.</summary>
        public int BonusMax => _bonusMax;
        public bool IsDead => Current <= 0;

        /// <summary>
        /// Optional per-hit adjustment (e.g. an elemental weakness doubling one power). Gets the hit, returns the
        /// damage to apply. Null means the hit's own amount.
        /// </summary>
        public Func<DamageInfo, int> AmountModifier { get; set; }

        private void Awake() => Current = Max;

        /// <summary>
        /// Sets extra max health on top of the authored value. Raising it also fills the new points, so a reward
        /// feels like a reward; lowering it (new game) only clamps. Ignored while dead.
        /// </summary>
        public void SetBonusMax(int bonus)
        {
            bonus = Mathf.Max(0, bonus);
            if (bonus == _bonusMax) return;
            int gained = bonus - _bonusMax;
            _bonusMax = bonus;
            if (!IsDead) Current = Mathf.Clamp(Current + Mathf.Max(0, gained), 0, Max);
            Changed?.Invoke(Current, Max);
        }

        public bool TryApplyDamage(in DamageInfo info)
        {
            if (IsDead || info.SourceTeam == _team || info.Amount <= 0) return false;
            if (Time.time < _invulnerableUntil) return false;
            if (!RememberAttack(info.AttackId)) return false;

            int amount = AmountModifier != null ? Mathf.Max(0, AmountModifier(info)) : info.Amount;
            Current = Mathf.Max(0, Current - amount);
            _invulnerableUntil = Time.time + _invulnerabilitySeconds;

            Damaged?.Invoke(info);
            // Null-safe: Health can be added from code (spawners, tests) where inspector UnityEvents were never created.
            _onDamaged?.Invoke();
            Changed?.Invoke(Current, Max);

            if (IsDead)
            {
                // Runs once: IsDead blocks every later hit until ResetHealth.
                Died?.Invoke();
                _onDied?.Invoke();
            }
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke(Current, Max);
        }

        /// <summary>Full health, clears hit memory. Call from retry/respawn.</summary>
        public void ResetHealth()
        {
            Current = Max;
            _invulnerableUntil = 0f;
            _recentAttackIds.Clear();
            _recentAttackOrder.Clear();
            Changed?.Invoke(Current, Max);
        }

        /// <returns>False if this attack already hit us.</returns>
        private bool RememberAttack(int attackId)
        {
            if (attackId == 0) return true; // 0 = untracked damage (e.g. fall damage)
            if (!_recentAttackIds.Add(attackId)) return false;

            _recentAttackOrder.Enqueue(attackId);
            if (_recentAttackOrder.Count > RememberedAttackIds)
                _recentAttackIds.Remove(_recentAttackOrder.Dequeue());
            return true;
        }
    }
}
