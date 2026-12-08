using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Names an area when the player walks into it. The toast queue drops repeats of the same key.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ZoneToast : MonoBehaviour
    {
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private string _heading;
        [SerializeField, TextArea] private string _message;

        private void Awake() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != Layers.Player || _toast == null || string.IsNullOrEmpty(_heading)) return;
            _toast.Show(new ToastNoticeV110("zone:" + name, ToastKindV110.Secret, _heading, _message));
        }
    }
}
