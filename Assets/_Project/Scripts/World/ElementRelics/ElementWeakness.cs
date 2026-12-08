using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Multiplies damage from one copied power (the Fire boss takes double from Bow, which becomes Ice). Every other
    /// power still does its normal damage, so any power can win. The first weak hit shows a hint once per life.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class ElementWeakness : MonoBehaviour, IResettable
    {
        [SerializeField] private AbilityType _weakTo = AbilityType.Bow;
        [SerializeField, Min(1)] private int _multiplier = 2;
        [Header("Optional hint on the first weak hit")]
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private string _heading = "WEAK POINT";
        [SerializeField] private string _message = "Your arrows hit twice as hard!";

        private Health _health;
        private bool _hintShown;

        private void Awake() => _health = GetComponent<Health>();

        private void OnEnable() => _health.AmountModifier = Modify;

        private void OnDisable()
        {
            if (_health != null && _health.AmountModifier == (System.Func<DamageInfo, int>)Modify) _health.AmountModifier = null;
        }

        private int Modify(DamageInfo info)
        {
            if (AttackerPower.Of(info.Source) != _weakTo) return info.Amount;
            if (!_hintShown && _toast != null)
            {
                _hintShown = true;
                _toast.Show(new ToastNoticeV110("weak:" + name, ToastKindV110.Objective, _heading, _message));
            }
            return info.Amount * _multiplier;
        }

        public void ResetFor(RetryScope scope) => _hintShown = false;
    }
}
