using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// The portal in the lake that ends the run. Dormant until every Echo Heart piece is held; then it lights up and
    /// walking into it completes the game (the same completion the Heart uses).
    ///
    ///   Dormant --(all pieces)--> Awake --(player steps in, once)--> Entered (game complete)
    ///   any state --(new game: pieces back to 0)--> Dormant
    /// </summary>
    public sealed class EchoPortal : MonoBehaviour
    {
        private enum State { Dormant, Awake, Entered }

        [SerializeField] private EchoHeartPieces _pieces;
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private WorldToastV110 _toast;
        [Tooltip("Shown while dormant (dim runes).")]
        [SerializeField] private GameObject _dormantVisual;
        [Tooltip("Shown once awake (swirl, glow, light).")]
        [SerializeField] private GameObject _awakeVisual;
        [SerializeField] private Transform _swirl;
        [SerializeField, Min(.5f)] private float _enterRadius = 1.8f;
        [SerializeField, Min(0f)] private float _warnRadius = 5f;

        private State _state = State.Dormant;
        private bool _warned;
        private int _warnCount;

        private void Start() => Show(false);

        private void Update()
        {
            if (_pieces == null || _flow == null) return;
            bool whole = _pieces.Complete;
            if (_state == State.Entered && _flow.State != GameState.Complete) _state = State.Dormant; // a new run began
            if (_state == State.Dormant && whole) { _state = State.Awake; Show(true); }
            else if (_state == State.Awake && !whole) { _state = State.Dormant; Show(false); }

            if (_swirl != null && _state == State.Awake) _swirl.Rotate(0f, 0f, 90f * Time.deltaTime, Space.Self);
            if (_flow.State != GameState.Playing || _flow.Player == null) return;

            Vector3 offset = _flow.Player.Player.position - transform.position;
            float flat = new Vector2(offset.x, offset.z).magnitude;
            bool level = Mathf.Abs(offset.y) < 3f;

            if (_state == State.Awake && level && flat <= _enterRadius)
            {
                _state = State.Entered; // once: completion must not fire twice
                if (!_flow.CompleteFromHeart()) _state = State.Awake;
                return;
            }

            // Dormant: say what is missing, once per approach.
            if (_state == State.Dormant && level && flat <= _warnRadius && !_warned && _toast != null)
            {
                _warned = true;
                _toast.Show(new ToastNoticeV110("echo:portal:" + _warnCount++, ToastKindV110.Objective, "A SLEEPING PORTAL",
                    $"It needs the whole Echo Heart. Pieces: {_pieces.Count} / {_pieces.Total}."));
            }
            if (flat > _warnRadius * 2f) _warned = false;
        }

        private void Show(bool awake)
        {
            if (_dormantVisual != null) _dormantVisual.SetActive(!awake);
            if (_awakeVisual != null) _awakeVisual.SetActive(awake);
        }
    }
}
