using UnityEngine;
using UnityEngine.EventSystems;

namespace Echoheart.UI
{
    public sealed class UiCancelMerged2 : MonoBehaviour, ICancelHandler
    {
        private FlowMenuMerged2 _menu;
        public void Bind(FlowMenuMerged2 menu) => _menu = menu;
        public void OnCancel(BaseEventData data) { if (_menu != null) _menu.Back(); data.Use(); }
    }
}
