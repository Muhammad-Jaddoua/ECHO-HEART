using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Finding every relic grants extra max health for the rest of the run and unlocks the secret ending
    /// (the completion screen reads <see cref="AllFound"/>). Granted once per run; a new game takes it back.
    /// </summary>
    public sealed class RelicRewards : MonoBehaviour, IResettable
    {
        [SerializeField] private Health _playerHealth;
        [SerializeField, Min(1)] private int _bonusHealth = 1;
        [SerializeField] private WorldToastV110 _toast;

        private bool _granted;

        public bool AllFound => _granted;

        private void OnEnable() => GameEvents.CollectiblesChanged += HandleCollectiblesChanged;

        private void OnDisable() => GameEvents.CollectiblesChanged -= HandleCollectiblesChanged;

        private void HandleCollectiblesChanged(int collected, int total)
        {
            if (_granted || total <= 0 || collected < total) return;
            _granted = true;
            // Added on top, so other rewards (Echo Heart pieces) keep their share of the bonus.
            if (_playerHealth != null) _playerHealth.SetBonusMax(_playerHealth.BonusMax + _bonusHealth);
            if (_toast != null)
                _toast.Show(new ToastNoticeV110("relics:all", ToastKindV110.Objective, "EVERY RELIC FOUND",
                    $"+{_bonusHealth} max health. Restore the Heart to see what the relics remember."));
        }

        public void ResetFor(RetryScope scope)
        {
            if (scope != RetryScope.NewGame) return;
            _granted = false;
            if (_playerHealth != null) _playerHealth.SetBonusMax(0);
        }
    }
}
