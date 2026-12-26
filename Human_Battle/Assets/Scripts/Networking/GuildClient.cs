using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Networking.Dtos;
using UnityEngine;

namespace Networking
{
    [NoAutoStaticsCleanup]
    public class GuildClient : MonoBehaviour
    {
        public static GuildClient Instance { get; private set; }
        public GuildResponse CurrentGuild { get; private set; }
        public IReadOnlyList<GuildJoinRequestItem> MyRequests { get; private set; } = Array.Empty<GuildJoinRequestItem>();
        public string LastError { get; private set; }
        public bool IsReady { get; private set; }
        public bool IsRefreshing => _refreshTask != null && !_refreshTask.IsCompleted;
        public bool AmIMaster => CurrentGuild?.Members.Any(member =>
            member.UserId == Session.CurrentUser?.Id && member.Role == "Master") == true;
        public event Action OnChanged;

        private Task _refreshTask;
        private bool _refreshAgain;
        private int _generation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            ChatClient.EnsureInstance();
            if (Instance == null) new GameObject("GuildClient").AddComponent<GuildClient>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApiClient.Instance.TokenChanged += HandleTokenChanged;
            ChatClient.Instance.OnGuildChanged += HandleGuildChanged;
            ChatClient.Instance.OnConnectionChanged += HandleConnectionChanged;
        }

        private void Start() { if (ApiClient.Instance.HasToken) _ = RefreshAsync(); }

        public Task RefreshAsync()
        {
            if (!ApiClient.Instance.HasToken) return Task.CompletedTask;
            if (IsRefreshing) { _refreshAgain = true; return _refreshTask; }
            _refreshTask = RefreshLoopAsync(_generation);
            return _refreshTask;
        }

        private async Task RefreshLoopAsync(int generation)
        {
            do
            {
                _refreshAgain = false;
                try
                {
                    if (Session.CurrentUser == null)
                    {
                        var profile = await AuthApi.MeAsync();
                        if (generation != _generation) return;
                        if (!profile.IsSuccess) { HandleError(profile.Error); return; }
                        Session.CurrentUser = profile.Data;
                    }

                    var result = await GuildApi.MeAsync();
                    if (generation != _generation) return;
                    if (!result.IsSuccess && !(result.StatusCode == 404 && result.Error?.Code == "NotInGuild"))
                    {
                        HandleError(result.Error);
                        return;
                    }

                    GuildResponse guild = result.IsSuccess ? result.Data : null;
                    IReadOnlyList<GuildJoinRequestItem> requests = Array.Empty<GuildJoinRequestItem>();
                    if (guild == null)
                    {
                        var pending = await GuildApi.MyRequestsAsync();
                        if (generation != _generation) return;
                        if (!pending.IsSuccess) { HandleError(pending.Error); return; }
                        requests = pending.Data ?? new List<GuildJoinRequestItem>();
                    }
                    CurrentGuild = guild;
                    MyRequests = requests;
                    LastError = null;
                    IsReady = true;
                    ChatClient.Instance.SetGuild(guild?.Id);
                    OnChanged?.Invoke();
                }
                catch (Exception exception)
                {
                    if (generation != _generation) return;
                    LastError = "길드 정보를 불러오지 못했습니다. 연결을 확인하고 새로고침하세요.";
                    Debug.LogWarning($"[GuildClient] 조회 실패: {exception.GetType().Name}");
                    OnChanged?.Invoke();
                }
            } while (_refreshAgain && generation == _generation && ApiClient.Instance.HasToken);
        }

        private void HandleError(ApiError error)
        {
            LastError = error?.ToUserMessage() ?? "길드 조회에 실패했습니다.";
            IsReady = false;
            if (error?.Status == 401) ApiClient.Instance.ClearToken();
            OnChanged?.Invoke();
        }

        private void HandleGuildChanged(string reason) => _ = RefreshAsync();
        private void HandleConnectionChanged(bool connected)
        {
            if (ApiClient.Instance.HasToken) _ = RefreshAsync();
        }

        private void HandleTokenChanged(string token)
        {
            _generation++;
            _refreshTask = null;
            _refreshAgain = false;
            CurrentGuild = null;
            MyRequests = Array.Empty<GuildJoinRequestItem>();
            LastError = null;
            IsReady = false;
            OnChanged?.Invoke();
            if (!string.IsNullOrEmpty(token)) _ = RefreshAsync();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            _generation++;
            OnChanged = null;
            if (ApiClient.Instance != null) ApiClient.Instance.TokenChanged -= HandleTokenChanged;
            if (ChatClient.Instance != null)
            {
                ChatClient.Instance.OnGuildChanged -= HandleGuildChanged;
                ChatClient.Instance.OnConnectionChanged -= HandleConnectionChanged;
            }
            Instance = null;
        }
    }
}
