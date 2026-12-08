using System;
using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;
using UnityEngine.Events;

namespace Echoheart.World
{
    /// <summary>
    /// Locks one of the island's hidden relics behind an element puzzle. The relic stays in the world and in the
    /// relic count (so the HUD still reads x / 16), but its mesh and pickup trigger are off until every target is
    /// activated with the right power.
    ///
    /// States: Idle -> (plate pressed, plate puzzles only) Window -> Solved. A plate window that runs out drops
    /// back to Idle with every target reset. Solved is final until a new game.
    /// </summary>
    public sealed class ElementRelicPuzzle : MonoBehaviour, IResettable
    {
        private enum State { Idle, Window, Solved }

        [SerializeField] private string _displayName = "Torch circle";
        [SerializeField] private HiddenRelicV12 _relic;
        [SerializeField] private ElementTarget[] _targets = Array.Empty<ElementTarget>();

        [Header("Plate (leave empty for always-active targets)")]
        [Tooltip("Stepping on this plate raises the targets for a limited time.")]
        [SerializeField] private ElementPlate _plate;
        [SerializeField, Min(1f)] private float _windowSeconds = 15f;
        [Tooltip("Moved up while the window is open; the targets should be its children.")]
        [SerializeField] private Transform _raisedRoot;
        [SerializeField, Min(0f)] private float _raiseHeight = 2.2f;

        [Header("Feedback")]
        [SerializeField] private WorldToastV110 _toast;
        [Tooltip("Shown when a target is hit with the wrong power.")]
        [SerializeField] private string _wrongPowerHint = "Only Fire can light these torches.";
        [SerializeField] private GameObject _revealVfx;
        [SerializeField] private UnityEvent _onSolved;

        private const float RaiseSpeed = 6f;
        private const float HintCooldown = 4f;

        private State _state = State.Idle;
        private float _windowEnds;
        private float _nextHintAt;
        private Vector3 _raisedHome;
        private Renderer[] _relicRenderers = Array.Empty<Renderer>();
        private Collider _relicTrigger;

        public bool Solved => _state == State.Solved;
        public float WindowSecondsLeft => _state == State.Window ? Mathf.Max(0f, _windowEnds - Time.time) : 0f;

        private void Awake()
        {
            if (_raisedRoot != null) _raisedHome = _raisedRoot.localPosition;
            if (_relic != null)
            {
                _relicRenderers = _relic.GetComponentsInChildren<Renderer>(true);
                _relicTrigger = _relic.GetComponent<Collider>();
            }
        }

        private void OnEnable()
        {
            foreach (ElementTarget target in _targets)
            {
                if (target == null) continue;
                target.Activated += HandleActivated;
                target.WrongPowerUsed += HandleWrongPower;
            }
            if (_plate != null) _plate.Pressed += HandlePlatePressed;
        }

        private void OnDisable()
        {
            foreach (ElementTarget target in _targets)
            {
                if (target == null) continue;
                target.Activated -= HandleActivated;
                target.WrongPowerUsed -= HandleWrongPower;
            }
            if (_plate != null) _plate.Pressed -= HandlePlatePressed;
        }

        private void Start()
        {
            if (_relic == null || _targets.Length == 0)
            {
                Debug.LogError($"{name}: element puzzle needs a relic and at least one target.", this);
                enabled = false;
                return;
            }
            EnterIdle();
            SetRelicRevealed(false);
        }

        private void Update()
        {
            // Raise/lower is a simple ease toward the goal so a window opening reads clearly from a distance.
            if (_raisedRoot != null)
            {
                Vector3 goal = _raisedHome + (_state == State.Window ? Vector3.up * _raiseHeight : Vector3.zero);
                _raisedRoot.localPosition = Vector3.MoveTowards(_raisedRoot.localPosition, goal, RaiseSpeed * Time.deltaTime);
            }

            if (_state == State.Window && Time.time >= _windowEnds)
            {
                Toast("element:" + name + ":fail", _displayName.ToUpperInvariant(), "Too slow. Step on the plate to try again.");
                EnterIdle();
            }
        }

        public void ResetFor(RetryScope scope)
        {
            // A solved puzzle stays solved through area retries, like the relics themselves.
            if (scope == RetryScope.NewGame)
            {
                EnterIdle();
                SetRelicRevealed(false);
            }
            else if (_state == State.Window)
            {
                EnterIdle();
            }
            if (_raisedRoot != null && _state != State.Window) _raisedRoot.localPosition = _raisedHome;
        }

        private void EnterIdle()
        {
            _state = State.Idle;
            bool armed = _plate == null;
            foreach (ElementTarget target in _targets)
            {
                if (target == null) continue;
                target.ResetState();
                target.Armed = armed;
            }
        }

        private void HandlePlatePressed()
        {
            if (_state != State.Idle) return;
            _state = State.Window;
            _windowEnds = Time.time + _windowSeconds;
            foreach (ElementTarget target in _targets) if (target != null) target.Armed = true;
            Toast("element:" + name + ":plate", _displayName.ToUpperInvariant(),
                $"Hit every target within {Mathf.RoundToInt(_windowSeconds)} seconds.");
        }

        private void HandleActivated(ElementTarget _)
        {
            if (_state == State.Solved) return;
            foreach (ElementTarget target in _targets) if (target != null && !target.Done) return;

            // State flips first: a second activation in the same frame cannot reveal twice.
            _state = State.Solved;
            SetRelicRevealed(true);
            if (_revealVfx != null) Instantiate(_revealVfx, _relic.transform.position, Quaternion.identity);
            Toast("element:" + name + ":solved", "RELIC REVEALED", _displayName + " answered your power.");
            _onSolved?.Invoke();
        }

        private void HandleWrongPower(ElementTarget target)
        {
            if (_state == State.Solved || Time.time < _nextHintAt) return;
            _nextHintAt = Time.time + HintCooldown;
            Toast("element:" + name + ":hint", _displayName.ToUpperInvariant(), _wrongPowerHint);
        }

        private void SetRelicRevealed(bool revealed)
        {
            foreach (Renderer r in _relicRenderers) if (r != null) r.enabled = revealed;
            // The relic glints and the pickup both key off this trigger, so a sealed relic is invisible to both.
            if (_relicTrigger != null) _relicTrigger.enabled = revealed;
        }

        private void Toast(string key, string heading, string message)
        {
            if (_toast != null) _toast.Show(new ToastNoticeV110(key, ToastKindV110.Secret, heading, message));
        }
    }
}
