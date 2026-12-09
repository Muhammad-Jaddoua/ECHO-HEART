using UnityEngine;
using UnityEngine.EventSystems;

namespace Echoheart.UI
{
    public sealed class UiCancelMerged3 : MonoBehaviour, ICancelHandler
    {
        private FlowMenuMerged3 _menu;
        public void Bind(FlowMenuMerged3 menu) => _menu = menu;
        public void OnCancel(BaseEventData data) { if (_menu != null) _menu.Back(); data.Use(); }
    }
}
