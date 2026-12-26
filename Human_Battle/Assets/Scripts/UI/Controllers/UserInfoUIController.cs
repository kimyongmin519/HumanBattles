using Networking;
using TMPro;
using UI.Popups;
using UnityEngine;

namespace UI
{
    public class UserInfoUIController : MonoBehaviour
    {
        [SerializeField] private PopupUIController userInfoPopup;
        [SerializeField] private TMP_Text nicknameText;
        [SerializeField] private TMP_Text profileNicknameText;
        private string _profileNickname;

        private void Start() => HideUserInfo();

        private void Update()
        {
            string nickname = Session.CurrentUser?.Nickname ?? string.Empty;
            if (_profileNickname == nickname) return;
            _profileNickname = nickname;
            profileNicknameText.text = $"프로필: {nickname}";
        }

        public void ShowUserInfo()
        {
            nicknameText.text = $"닉네임: {Session.CurrentUser?.Nickname ?? string.Empty}";
            userInfoPopup.ShowPopup();
        }

        public void HideUserInfo() => userInfoPopup.HidePopup();
    }
}
