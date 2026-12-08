using System;
using Echoheart.Core;
using Echoheart.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Echoheart.World
{
    /// <summary>
    /// One puzzle piece that only a specific copied power can activate: a torch (Fire), a sealed stone (Sword)
    /// or a target (Bow). It is hit through the normal IDamageable path, so it must sit on the Enemy layer: that is
    /// the layer the Sword hit box and player projectiles query. The power is read from the attacker's held ability
    /// at the moment of the hit; any other power gives a "wrong power" wobble instead of progress.
    /// </summary>
    public sealed class ElementTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private AbilityType _requiredPower = AbilityType.Fire;
        [Tooltip("Hits with the right power before it activates (e.g. 3 for a sealed stone).")]
        [SerializeField, Min(1)] private int _hitsNeeded = 1;
        [Tooltip("Shakes on every hit and wrong-power hit. Leave empty for no shake.")]
        [SerializeField] private Transform _visual;
        [Tooltip("Turned on when activated (flame, lit target face).")]
        [SerializeField] private GameObject[] _showWhenDone = Array.Empty<GameObject>();
        [Tooltip("Turned off when activated (the sealed stone, the plain target face).")]
        [SerializeField] private GameObject[] _hideWhenDone = Array.Empty<GameObject>();

        [Header("Inspector hooks (sound, particles)")]
        [SerializeField] private UnityEvent _onHit;
        [SerializeField] private UnityEvent _onActivated;
        [SerializeField] private UnityEvent _onWrongPower;

        private const float ShakeSeconds = 0.25f;

        private int _hits;
        private int _lastAttackId;
        private float _shakeUntil;
        private Vector3 _visualHome;

        /// <summary>Raised once when the needed hits land.</summary>
        public event Action<ElementTarget> Activated;
        /// <summary>Raised when the wrong power (or none) hits it.</summary>
        public event Action<ElementTarget> WrongPowerUsed;

        // Enemy team so player attacks count and enemy attacks (which only query the Player layer) never do.
        public Team Team => Team.Enemy;
        public AbilityType RequiredPower => _requiredPower;
        public bool Done { get; private set; }
        /// <summary>False while a plate-gated target is lowered; hits are ignored.</summary>
        public bool Armed { get; set; } = true;

        private void Awake()
        {
            if (_visual != null) _visualHome = _visual.localPosition;
            ApplyVisuals();
        }

        public bool TryApplyDamage(in DamageInfo info)
        {
            if (Done || !Armed || info.SourceTeam == Team) return false;
            // One swing or one projectile counts once, even if the hit box overlaps us on several physics steps.
            if (info.AttackId != 0 && info.AttackId == _lastAttackId) return false;
            _lastAttackId = info.AttackId;

            Shake();
            if (HeldPower(info.Source) != _requiredPower)
            {
                _onWrongPower?.Invoke();
                WrongPowerUsed?.Invoke(this);
                return false;
            }

            _hits++;
            _onHit?.Invoke();
            if (_hits < _hitsNeeded) return true;

            // Done is set before anything is notified, so activation can never fire twice.
            Done = true;
            ApplyVisuals();
            _onActivated?.Invoke();
            Activated?.Invoke(this);
            return true;
        }

        /// <summary>Back to unlit / sealed / unhit. Called by the owning puzzle on a new game or a failed attempt.</summary>
        public void ResetState()
        {
            Done = false;
            _hits = 0;
            _lastAttackId = 0;
            _shakeUntil = 0f;
            if (_visual != null) _visual.localPosition = _visualHome;
            ApplyVisuals();
        }

        private void Update()
        {
            if (_visual == null || _shakeUntil <= 0f) return;
            float left = _shakeUntil - Time.time;
            if (left <= 0f)
            {
                _shakeUntil = 0f;
                _visual.localPosition = _visualHome;
                return;
            }
            float strength = 0.06f * (left / ShakeSeconds);
            _visual.localPosition = _visualHome + new Vector3(Mathf.Sin(Time.time * 90f), 0f, Mathf.Cos(Time.time * 77f)) * strength;
        }

        private void Shake() => _shakeUntil = Time.time + ShakeSeconds;

        private void ApplyVisuals()
        {
            foreach (GameObject go in _showWhenDone) if (go != null) go.SetActive(Done);
            foreach (GameObject go in _hideWhenDone) if (go != null) go.SetActive(!Done);
        }

        private static AbilityType HeldPower(GameObject source)
        {
            PlayerAbilityHolder holder = source != null ? source.GetComponentInParent<PlayerAbilityHolder>() : null;
            return holder != null && holder.Current != null ? holder.Current.Type : AbilityType.None;
        }
    }
}
