using System;
using Echoheart.AI;
using Echoheart.Player;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// The barrier in front of the Sanctum. It opens once every listed boss is beaten and closes again on a new game
    /// (the bosses come back then too).
    ///
    ///   Sealed --(all bosses in the Defeated state)--> Open --(any boss restored by a new game)--> Sealed
    ///
    /// It reads each boss's state instead of counting Defeated events, so a retry or a new game can never leave the
    /// count out of step with the bosses.
    ///
    /// Optionally it also keeps a powerless player out: the barrier stays up while the player holds no ability and is
    /// outside the ring, so nobody walks into the final fight unable to hurt the boss. It never traps a player who is
    /// already inside.
    /// </summary>
    public sealed class RealmSeal : MonoBehaviour
    {
        [SerializeField] private BossBrain[] _bosses = Array.Empty<BossBrain>();
        [Tooltip("The barrier: switched off while the seal is open.")]
        [SerializeField] private GameObject _barrier;
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private string _heading = "THE SANCTUM OPENS";
        [SerializeField] private string _message = "Every guardian has fallen. The way to the centre is clear.";

        [Header("Power check (optional)")]
        [SerializeField] private PlayerAbilityHolder _player;
        [Tooltip("Radius of the barrier ring around this transform. Inside it the power check never blocks.")]
        [SerializeField, Min(1f)] private float _ringRadius = 17.5f;
        [Tooltip("How close to the ring the player must be to be told why it is closed.")]
        [SerializeField, Min(0f)] private float _warnDistance = 6f;
        [SerializeField] private string _powerHeading = "YOU NEED A POWER";
        [SerializeField] private string _powerMessage = "Inhale an enemy and copy its power before you face what waits inside.";

        private bool _open;
        private bool _barrierUp;
        private bool _warned;
        private int _shownForRun = -1;
        private int _run;
        private int _warnCount;

        public bool Open => _open;
        public int Beaten
        {
            get
            {
                int n = 0;
                foreach (BossBrain b in _bosses) if (b != null && b.Current == BossBrain.State.Defeated) n++;
                return n;
            }
        }

        private void Start()
        {
            Apply(false);
            SetBarrier(true);
        }

        private void Update()
        {
            bool open = _bosses.Length > 0 && Beaten == _bosses.Length;
            if (open != _open) Apply(open);

            bool powerless = false;
            if (open && _player != null && _player.Current == null)
            {
                Vector3 offset = _player.transform.position - transform.position;
                offset.y = 0f;
                float distance = offset.magnitude;
                powerless = distance > _ringRadius - 0.5f;
                // One reminder per approach: reset once the player walks away or picks up a power.
                bool near = powerless && distance < _ringRadius + _warnDistance;
                if (near && !_warned && _toast != null)
                {
                    _warned = true;
                    _toast.Show(new ToastNoticeV110("realm:power:" + _warnCount++, ToastKindV110.Objective, _powerHeading, _powerMessage));
                }
                if (distance > _ringRadius + _warnDistance * 2f) _warned = false;
            }
            else _warned = false;

            SetBarrier(!open || powerless);
        }

        private void SetBarrier(bool up)
        {
            if (_barrierUp == up && _barrier != null && _barrier.activeSelf == up) return;
            _barrierUp = up;
            if (_barrier != null) _barrier.SetActive(up);
        }

        private void Apply(bool open)
        {
            if (!open && _open) _run++; // closed again by a new game: the next opening is announced again
            _open = open;
            // Announce once per opening, not on every frame or scene load.
            if (open && _shownForRun != _run && _toast != null)
            {
                _shownForRun = _run;
                _toast.Show(new ToastNoticeV110("realm:seal:" + _run, ToastKindV110.Objective, _heading, _message));
            }
        }
    }
}
