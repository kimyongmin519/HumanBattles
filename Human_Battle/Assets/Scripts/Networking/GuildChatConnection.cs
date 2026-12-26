#nullable disable
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Networking.Dtos;

namespace Networking
{
    // Unity 수명/스레드 처리와 분리한 SignalR 전송 계층.
    public sealed class GuildChatConnection
    {
        private readonly HubConnection _connection;
        public bool IsConnected => _connection.State == HubConnectionState.Connected;
        public bool IsReconnecting => _connection.State == HubConnectionState.Reconnecting;
        public event Action<ChatMessage> MessageReceived;
        public event Action<string> GuildChanged;
        public event Action<bool> ConnectionChanged;

        public GuildChatConnection(string serverUrl, string token)
        {
            _connection = new HubConnectionBuilder()
                .WithUrl(serverUrl.TrimEnd('/') + "/hubs/chat", options =>
                    options.AccessTokenProvider = () => Task.FromResult(token))
                .WithAutomaticReconnect()
                .Build();

            _connection.On<ChatMessage>("ReceiveMessage", message => MessageReceived?.Invoke(message));
            _connection.On<string>("GuildChanged", reason => GuildChanged?.Invoke(reason));
            _connection.Reconnecting += _ =>
            {
                ConnectionChanged?.Invoke(false);
                return Task.CompletedTask;
            };
            _connection.Reconnected += _ =>
            {
                ConnectionChanged?.Invoke(true);
                return Task.CompletedTask;
            };
            _connection.Closed += _ =>
            {
                ConnectionChanged?.Invoke(false);
                return Task.CompletedTask;
            };
        }

        public async Task ConnectAsync(CancellationToken ct = default)
        {
            await _connection.StartAsync(ct);
            ConnectionChanged?.Invoke(true);
        }

        public Task SendMessageAsync(string text, CancellationToken ct = default)
            => _connection.InvokeAsync("SendMessage", "guild", text, ct);

        public Task RefreshGroupsAsync(CancellationToken ct = default)
            => _connection.InvokeAsync("RefreshGroups", ct);

        public Task CloseAsync() => _connection.DisposeAsync().AsTask();
    }
}
