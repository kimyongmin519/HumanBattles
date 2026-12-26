using KimLib.EventSystem;
using UnityEngine;

namespace UI.Popups
{
    public class PopupLayerUIController : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO popupChannel;
        [SerializeField] private GameObject darkBackground;
        private GameObject _currentPopup;

        private void OnEnable()
        {
            SetPopup(null);
            popupChannel.AddListener<PopupRequestEvent>(HandlePopupRequest);
        }

        private void OnDisable()
        {
            popupChannel.RemoveListener<PopupRequestEvent>(HandlePopupRequest);
            SetPopup(null);
        }

        private void HandlePopupRequest(PopupRequestEvent evt)
        {
            if (evt.IsOpen) SetPopup(evt.Popup);
            else if (_currentPopup == evt.Popup) SetPopup(null);
        }

        private void SetPopup(GameObject popup)
        {
            if (_currentPopup != null) _currentPopup.SetActive(false);
            _currentPopup = popup;
            darkBackground.SetActive(_currentPopup != null);
            if (_currentPopup != null)
            {
                _currentPopup.transform.SetAsLastSibling();
                _currentPopup.SetActive(true);
            }
        }
    }
}
