using System;
using CoreSystem.SceneManagement;
using Networking;
using Networking.Dtos;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class AuthUIController : MonoBehaviour
    {
        [Header("Login")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private TMP_InputField loginUsernameInput;
        [SerializeField] private TMP_InputField loginPasswordInput;
        [SerializeField] private Button loginButton;
        [SerializeField] private TMP_Text loginMessageText;

        [Header("Register")]
        [SerializeField] private GameObject registerPanel;
        [SerializeField] private TMP_InputField registerUsernameInput;
        [SerializeField] private TMP_InputField registerNicknameInput;
        [SerializeField] private TMP_InputField registerPasswordInput;
        [SerializeField] private Button registerButton;
        [SerializeField] private TMP_Text registerMessageText;

        private bool _isSubmitting;

        private void Start() => SetPanel(false);

        public void ShowLogin()
        {
            if (_isSubmitting) return;
            SetPanel(false);
        }

        public void ShowRegister()
        {
            if (_isSubmitting) return;
            SetPanel(true);
        }

        private void SetPanel(bool showRegister)
        {
            loginPanel.SetActive(!showRegister);
            registerPanel.SetActive(showRegister);

            loginMessageText.text = string.Empty;
            registerMessageText.text = string.Empty;
            loginPasswordInput.text = string.Empty;
            registerPasswordInput.text = string.Empty;
        }

        private void SetSubmitting(bool submitting)
        {
            _isSubmitting = submitting;
            loginButton.interactable = !submitting;
            registerButton.interactable = !submitting;
        }

        public async void Login()
        {
            if (_isSubmitting || SceneLoadManager.Instance.IsLoading) return;

            string username = loginUsernameInput.text;
            string password = loginPasswordInput.text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            {
                loginMessageText.text = "아이디와 비밀번호를 입력해주세요.";
                return;
            }

            SetSubmitting(true);
            loginMessageText.text = "로그인 중...";

            try
            {
                ApiResult<LoginResponse> result = await AuthApi.LoginAsync(username, password);
                if (this == null) return;

                if (!result.IsSuccess)
                {
                    loginMessageText.text = result.Error.ToUserMessage();
                    return;
                }

                Session.CurrentUser = result.Data.User;
                loginPasswordInput.text = string.Empty;
                loginMessageText.text = $"{Session.CurrentUser.Nickname}님, 환영합니다.";

                SceneLoadManager.Instance.LoadScene("LobbyScene");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                    loginMessageText.text = "로그인 요청 중 오류가 발생했습니다.";
            }
            finally
            {
                if (this != null)
                    SetSubmitting(false);
            }
        }

        public async void Register()
        {
            if (_isSubmitting || SceneLoadManager.Instance.IsLoading) return;

            string username = registerUsernameInput.text;
            string nickname = registerNicknameInput.text;
            string password = registerPasswordInput.text;

            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(nickname) || string.IsNullOrEmpty(password))
            {
                registerMessageText.text = "아이디, 닉네임, 비밀번호를 입력해주세요.";
                return;
            }

            SetSubmitting(true);
            registerMessageText.text = "회원가입 중...";

            try
            {
                ApiResult<UserResponse> result =
                    await AuthApi.RegisterAsync(username, nickname, password);
                if (this == null) return;

                if (!result.IsSuccess)
                {
                    registerMessageText.text = result.Error.ToUserMessage();
                    return;
                }

                SetPanel(false);
                loginUsernameInput.text = username;
                loginMessageText.text = "회원가입이 완료되었습니다. 로그인해주세요.";
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (this != null)
                    registerMessageText.text = "회원가입 요청 중 오류가 발생했습니다.";
            }
            finally
            {
                if (this != null)
                    SetSubmitting(false);
            }
        }
    }
}