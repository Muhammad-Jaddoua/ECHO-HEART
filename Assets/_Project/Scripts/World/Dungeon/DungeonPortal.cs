using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// A doorway trigger that moves the player to another spot (the arch gate into the dungeon, and the way back
    /// out). The destination must sit outside every portal trigger, or the player would bounce straight back.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DungeonPortal : MonoBehaviour
    {
        [SerializeField] private SessionFlowV13 _flow;
        [SerializeField] private Transform _destination;
        [Header("Optional arrival message")]
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private string _heading;
        [SerializeField] private string _message;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != Layers.Player || _flow == null || _destination == null) return;
            // Retry/menus also teleport the player; only a walk-in during play should use the door.
            if (_flow.State != GameState.Playing) return;

            _flow.Player.Teleport(_destination.position, _destination.rotation);
            Physics.SyncTransforms();
            if (_toast != null && !string.IsNullOrEmpty(_heading))
                _toast.Show(new ToastNoticeV110("portal:" + name, ToastKindV110.Secret, _heading, _message));
        }
    }
}
