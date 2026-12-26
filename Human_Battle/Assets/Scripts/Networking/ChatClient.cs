using Unity.Scripting.LifecycleManagement;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Networking.Dtos;
using UnityEngine;

namespace Networking
{
    [NoAutoStaticsCleanup]
    public class ChatClient : MonoBehaviour
    {
        public static ChatClient Instance { get; private set; }
        private readonly ConcurrentQueue<Action> _mainThread = new ConcurrentQueue<Action>();
        private readonly List<ChatMessage> _history = new List<ChatMessage>();
        private readonly SemaphoreSlim _lifecycle = new SemaphoreSlim(1, 1);
        private GuildChatConnection _connection;
        private CancellationTokenSource _session = new CancellationTokenSource();
        private Task<bool> _connectTask;
        private int _generation;
        private int? _guildId;
        private float _retryAt;
        private bool _stopped;

        public bool IsConnected => _connection != null && _connection.IsConnected;
        public IReadOnlyList<ChatMessage> History => _history.Where(message => message.GuildId == _guildId).ToArray();
        public event Action<ChatMessage> OnMessage;
        public event Action<string> OnGuildChanged;
        public event Action<bool> OnConnectionChanged;
        public event Action OnHistoryChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap() => EnsureInstance();

        public static ChatClient EnsureInstance()
        {
            ApiClient.EnsureInstance();
            if (Instance == null) new GameObject("ChatClient").AddComponent<ChatClient>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            ApiClient.Instance.TokenChanged += HandleTokenChanged;
        }

        private void Update()
        {
            while (_mainThread.TryDequeue(out Action action)) action();
            if (!_stopped && ApiClient.Instance.HasToken && !IsConnected
                && _connection?.IsReconnecting != true && Time.unscaledTime >= _retryAt)
            {
                _retryAt = Time.unscaledTime + 5f;
                _ = EnsureConnectedAsync();
            }
        }

        public Task<bool> EnsureConnectedAsync()
        {
            if (IsConnected) return Task.FromResult(true);
            if (_stopped || !ApiClient.Instance.HasToken) return Task.FromResult(false);
            if (_connection?.IsReconnecting == true) return Task.FromResult(false);
            if (_connectTask != null && !_connectTask.IsCompleted) return _connectTask;
            _connectTask = ConnectAsync(ApiClient.Instance.ServerUrl, ApiClient.Instance.Token, _generation, _session.Token);
            return _connectTask;
        }

        private async Task<bool> ConnectAsync(string serverUrl, string token, int generation, CancellationToken ct)
        {
            await _lifecycle.WaitAsync();
            try
            {
                if (generation != _generation || ct.IsCancellationRequested) return false;
                if (IsConnected) return true;
                if (_connection != null) await _connection.CloseAsync();
                var connection = new GuildChatConnection(serverUrl, token);
                _connection = connection;
                connection.MessageReceived += message => Enqueue(generation, () => Deliver(message));
                connection.GuildChanged += reason => Enqueue(generation, () => OnGuildChanged?.Invoke(reason));
                connection.ConnectionChanged += connected => Enqueue(generation, () =>
                {
                    if (!connected) _retryAt = Time.unscaledTime + 5f;
                    OnConnectionChanged?.Invoke(connected);
                });
                await connection.ConnectAsync(ct);
                return generation == _generation;
            }
            catch (Exception exception)
            {
                if (generation == _generation && !ct.IsCancellationRequested)
                {
                    _retryAt = Time.unscaledTime + 5f;
                    Debug.LogWarning($"[ChatClient] 연결 실패: {exception.GetType().Name}");
                    OnConnectionChanged?.Invoke(false);
                }
                return false;
            }
            finally { _lifecycle.Release(); }
        }

        public async Task SendMessageAsync(string text)
        {
            if (_guildId == null) throw new InvalidOperationException("길드에 가입해야 채팅할 수 있습니다.");
            int generation = _generation;
            int? guildId = _guildId;
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 500)
                throw new ArgumentException("메시지는 1~500자로 입력하세요.");
            if (!await EnsureConnectedAsync()) throw new InvalidOperationException("채팅 연결을 확인하세요.");
            if (generation != _generation || guildId != _guildId)
                throw new OperationCanceledException("계정 또는 길드가 변경되어 전송을 취소했습니다.");
            GuildChatConnection connection = _connection;
            if (connection == null || !connection.IsConnected)
                throw new InvalidOperationException("채팅 연결이 끊겼습니다. 다시 시도하세요.");
            await connection.SendMessageAsync(text.Trim(), _session.Token);
        }

        public async Task RefreshGroupsAsync()
        {
            if (!IsConnected) return;
            try { await _connection.RefreshGroupsAsync(_session.Token); }
            catch (Exception exception) { Debug.LogWarning($"[ChatClient] 그룹 갱신: {exception.GetType().Name}"); }
        }

        public void SetGuild(int? guildId)
        {
            if (_guildId == guildId) return;
            _guildId = guildId;
            _history.RemoveAll(message => message.GuildId != guildId);
            OnHistoryChanged?.Invoke();
        }

        private void Deliver(ChatMessage message)
        {
            if (message == null || message.Channel != "guild") return;
            _history.Add(message);
            if (_history.Count > 100) _history.RemoveAt(0);
            if (message.GuildId == _guildId) OnMessage?.Invoke(message);
        }

        private void Enqueue(int generation, Action action)
            => _mainThread.Enqueue(() => { if (generation == _generation) action(); });

        private void HandleTokenChanged(string token)
        {
            _stopped = string.IsNullOrEmpty(token);
            _ = ResetConnectionAsync();
        }

        public Task DisconnectAsync()
        {
            _stopped = true;
            return ResetConnectionAsync();
        }

        private async Task ResetConnectionAsync()
        {
            _generation++;
            _session.Cancel();
            _session.Dispose();
            _session = new CancellationTokenSource();
            GuildChatConnection old = _connection;
            _connection = null;
            _connectTask = null;
            _guildId = null;
            _history.Clear();
            _retryAt = 0;
            OnHistoryChanged?.Invoke();
            OnConnectionChanged?.Invoke(false);
            if (old == null) return;
            await _lifecycle.WaitAsync();
            try { await old.CloseAsync(); }
            catch (Exception exception) { Debug.LogWarning($"[ChatClient] 종료: {exception.GetType().Name}"); }
            finally { _lifecycle.Release(); }
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (ApiClient.Instance != null) ApiClient.Instance.TokenChanged -= HandleTokenChanged;
            OnConnectionChanged = null;
            OnHistoryChanged = null;
            OnGuildChanged = null;
            OnMessage = null;
            Instance = null;
            _ = DisconnectAsync();
        }
    }
}
