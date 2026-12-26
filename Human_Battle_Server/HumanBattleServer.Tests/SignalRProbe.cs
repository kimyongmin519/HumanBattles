using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HumanBattleServer.Tests;

// 추가 클라이언트 패키지 없이 실제 SignalR JSON/WebSocket 계약을 검사한다.
internal sealed class SignalRProbe : IAsyncDisposable
{
    private readonly ClientWebSocket _socket = new();
    private readonly Channel<JsonElement> _events = Channel.CreateUnbounded<JsonElement>();
    private readonly ConcurrentDictionary<string, TaskCompletionSource<JsonElement>> _calls = new();
    private readonly TaskCompletionSource _handshake = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _stop = new();
    private Task _reader = Task.CompletedTask;
    private int _nextId;

    public static async Task<SignalRProbe> ConnectAsync(Uri baseAddress, string token, bool queryToken = false)
    {
        var probe = new SignalRProbe();
        try
        {
            using var http = new HttpClient { BaseAddress = baseAddress };
            string negotiate = "hubs/chat/negotiate?negotiateVersion=1";
            if (queryToken)
                negotiate += "&access_token=" + Uri.EscapeDataString(token);
            else
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.PostAsync(negotiate, null);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            string connectionToken = json.RootElement.GetProperty("connectionToken").GetString()!;
            string url = $"ws://{baseAddress.Authority}/hubs/chat?id={Uri.EscapeDataString(connectionToken)}";
            if (queryToken)
                url += "&access_token=" + Uri.EscapeDataString(token);
            else
                probe._socket.Options.SetRequestHeader("Authorization", "Bearer " + token);
            await probe._socket.ConnectAsync(new Uri(url), CancellationToken.None);
            probe._reader = probe.ReadAsync();
            await probe.SendAsync(new { protocol = "json", version = 1 });
            await probe._handshake.Task.WaitAsync(TimeSpan.FromSeconds(10));
            return probe;
        }
        catch
        {
            await probe.DisposeAsync();
            throw;
        }
    }

    public async Task InvokeAsync(string target, object[] arguments, bool expectError = false)
    {
        string id = Interlocked.Increment(ref _nextId).ToString();
        var completion = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);
        _calls[id] = completion;
        await SendAsync(new { type = 1, invocationId = id, target, arguments });
        JsonElement result = await completion.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.AreEqual(expectError, result.TryGetProperty("error", out _), $"Hub method: {target}");
    }

    public async Task<JsonElement> WaitEventAsync(string target, Func<JsonElement, bool>? predicate = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            JsonElement message = await _events.Reader.ReadAsync(timeout.Token);
            if (message.GetProperty("target").GetString() != target)
                continue;
            JsonElement argument = message.GetProperty("arguments")[0];
            if (predicate is null || predicate(argument))
                return argument;
        }
    }

    public async Task AssertNoChatAsync(string text)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(350));
        try
        {
            while (true)
            {
                JsonElement message = await _events.Reader.ReadAsync(timeout.Token);
                if (message.GetProperty("target").GetString() == "ReceiveMessage")
                    Assert.AreNotEqual(text, message.GetProperty("arguments")[0].GetProperty("text").GetString());
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested) { }
    }

    private Task SendAsync(object message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message) + '\u001e');
        return _socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, _stop.Token);
    }

    private async Task ReadAsync()
    {
        var pending = new List<byte>();
        byte[] buffer = new byte[4096];
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                var result = await _socket.ReceiveAsync(new ArraySegment<byte>(buffer), _stop.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                    break;
                pending.AddRange(buffer.AsSpan(0, result.Count).ToArray());
                int separator;
                while ((separator = pending.IndexOf(0x1e)) >= 0)
                {
                    using var document = JsonDocument.Parse(pending.GetRange(0, separator).ToArray());
                    pending.RemoveRange(0, separator + 1);
                    JsonElement message = document.RootElement.Clone();
                    if (!message.TryGetProperty("type", out var type))
                    {
                        if (message.TryGetProperty("error", out _))
                            _handshake.TrySetException(new InvalidOperationException("SignalR handshake failed."));
                        else
                            _handshake.TrySetResult();
                    }
                    else if (type.GetInt32() == 3 && _calls.TryRemove(
                        message.GetProperty("invocationId").GetString()!, out var completion))
                        completion.TrySetResult(message);
                    else if (type.GetInt32() == 1)
                        await _events.Writer.WriteAsync(message, _stop.Token);
                }
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or WebSocketException)
        {
            if (!_stop.IsCancellationRequested)
                _events.Writer.TryComplete(exception);
        }
        finally
        {
            _events.Writer.TryComplete();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        _socket.Abort();
        await _reader;
        _socket.Dispose();
        _stop.Dispose();
    }
}
