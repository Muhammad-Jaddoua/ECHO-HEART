using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Echoheart.World
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Merged2Waygate : MonoBehaviour
    {
        private SessionFlowV13 _flow;
        private WorldToastV110 _toast;
        private Vector3 _destination;
        private string _arrival;
        private bool _nearby, _promptShown;
        private static float _lastArrival = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCooldown() => _lastArrival = float.NegativeInfinity;

        public void Bind(SessionFlowV13 flow, Vector3 destination, WorldToastV110 toast, string arrival)
        { _flow = flow; _destination = destination; _toast = toast; _arrival = arrival; }

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer == Layers.Player) _nearby = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.gameObject.layer != Layers.Player) return;
            _nearby = false;
            ClearPrompt();
        }

        private void ClearPrompt()
        {
            if (!_promptShown) return;
            _promptShown = false;
            GameEvents.RaisePromptChanged(string.Empty);
        }

        private void OnDisable() { _nearby = false; ClearPrompt(); }

        private void Update()
        {
            if (!_nearby || _flow == null || _flow.State != GameState.Playing || Time.unscaledTime - _lastArrival < 1.5f) return;
            if (!_promptShown) { _promptShown = true; GameEvents.RaisePromptChanged("E  Travel to " + _arrival); }
            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) return;
            _lastArrival = Time.unscaledTime;
            _nearby = false;
            ClearPrompt();
            _flow.Player.Teleport(_destination, Quaternion.Euler(0, 90, 0));
            if (_toast != null) _toast.Show(new ToastNoticeV110("merged2:travel:" + name, ToastKindV110.Secret, _arrival.ToUpperInvariant(), "All guardian routes are open. Choose your own order."));
        }
    }
}
