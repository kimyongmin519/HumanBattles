using KimLib.EventSystem;
using UnityEngine;

namespace UI.Popups
{
    public class PopupUIController : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO popupChannel;

        public void ShowPopup() => popupChannel.RaiseEvent(new PopupRequestEvent(gameObject, true));
        public void HidePopup() => popupChannel.RaiseEvent(new PopupRequestEvent(gameObject, false));
    }
}
