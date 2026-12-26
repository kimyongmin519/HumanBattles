using KimLib.EventSystem;
using UnityEngine;

namespace UI.Popups
{
    public class PopupRequestEvent : GameEvent
    {
        public GameObject Popup { get; }
        public bool IsOpen { get; }

        public PopupRequestEvent(GameObject popup, bool isOpen)
        {
            Popup = popup;
            IsOpen = isOpen;
        }
    }
}
