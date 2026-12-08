using System;
using Echoheart.AI;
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
    /// </summary>
    public sealed class RealmSeal : MonoBehaviour
    {
        [SerializeField] private BossBrain[] _bosses = Array.Empty<BossBrain>();
        [Tooltip("The barrier: switched off while the seal is open.")]
        [SerializeField] private GameObject _barrier;
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private string _heading = "THE SANCTUM OPENS";
        [SerializeField] private string _message = "Every guardian has fallen. The way to the centre is clear.";

        private bool _open;
        private int _shownForRun = -1;
        private int _run;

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

        private void Start() => Apply(false);

        private void Update()
        {
            bool open = _bosses.Length > 0 && Beaten == _bosses.Length;
            if (open == _open) return;
            Apply(open);
        }

        private void Apply(bool open)
        {
            if (!open && _open) _run++; // closed again by a new game: the next opening is announced again
            _open = open;
            if (_barrier != null) _barrier.SetActive(!open);
            // Announce once per opening, not on every frame or scene load.
            if (open && _shownForRun != _run && _toast != null)
            {
                _shownForRun = _run;
                _toast.Show(new ToastNoticeV110("realm:seal:" + _run, ToastKindV110.Objective, _heading, _message));
            }
        }
    }
}
