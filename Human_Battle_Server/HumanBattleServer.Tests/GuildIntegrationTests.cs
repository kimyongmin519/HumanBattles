using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;
using HumanBattleServer.Entities;
using HumanBattleServer.Service;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MySqlConnector;

namespace HumanBattleServer.Tests;

[TestClass]
[DoNotParallelize]
public partial class GuildIntegrationTests
{
    private sealed record Player(int Id, string Token);
    private static readonly ConcurrentQueue<string> ServerLog = new();
    private static readonly string DatabaseName = "hb_guild_test_" + Guid.NewGuid().ToString("N")[..20];
    private static DbContextOptions<AppDbContext> _dbOptions = null!;
    private static IConfiguration _tokenConfig = null!;
    private static HttpClient _http = null!;
    private static Process? _server;
    private static Uri _address = null!;

    [ClassInitialize]
    public static async Task Initialize(TestContext context)
    {
        string root = Environment.GetEnvironmentVariable("HUMANBATTLE_TEST_SERVER_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../HumanBattleServer"));
        var configuration = new ConfigurationBuilder().AddJsonFile(Path.Combine(root, "appsettings.json"), true)
            .AddJsonFile(Path.Combine(root, "appsettings.Development.json"), true)
            .AddUserSecrets(typeof(AppDbContext).Assembly, optional: true).AddEnvironmentVariables().Build();
        string original = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("테스트에 사용할 로컬 MySQL 연결 설정이 필요합니다.");
        var connection = new MySqlConnectionStringBuilder(original) { Database = DatabaseName };
        _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(connection.ConnectionString, new MySqlServerVersion(new Version(8, 0, 46))).Options;
        await using (var db = new AppDbContext(_dbOptions))
            await db.Database.MigrateAsync();

        const string testKey = "local-guild-integration-test-only-key-not-for-production-123456789";
        _tokenConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = testKey, ["Jwt:Issuer"] = "guild-tests",
            ["Jwt:Audience"] = "guild-test-clients", ["Jwt:ExpiryMinutes"] = "30"
        }).Build();
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        _address = new Uri($"http://127.0.0.1:{port}/");
        string buildConfiguration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true,
            UseShellExecute = false, CreateNoWindow = true
        };
        start.ArgumentList.Add(Path.Combine(root, "bin", buildConfiguration, "net10.0", "HumanBattleServer.dll"));
        start.ArgumentList.Add("--urls");
        start.ArgumentList.Add(_address.ToString());
        start.Environment["ConnectionStrings__DefaultConnection"] = connection.ConnectionString;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        start.Environment["Guild__Capacity"] = "2";
        start.Environment["Logging__LogLevel__Default"] = "Warning";
        start.Environment.Remove("ASPNETCORE_HTTPS_PORT");
        foreach (var key in new[] { "Key", "Issuer", "Audience", "ExpiryMinutes" })
            start.Environment["Jwt__" + key] = _tokenConfig["Jwt:" + key];
        _server = new Process { StartInfo = start };
        _server.OutputDataReceived += (_, line) => { if (line.Data is not null) ServerLog.Enqueue(line.Data); };
        _server.ErrorDataReceived += (_, line) => { if (line.Data is not null) ServerLog.Enqueue(line.Data); };
        _server.Start();
        _server.BeginOutputReadLine();
        _server.BeginErrorReadLine();
        _http = new HttpClient { BaseAddress = _address, Timeout = TimeSpan.FromSeconds(15) };
        for (int attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync("");
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException) { }
            if (_server.HasExited)
                throw new InvalidOperationException("테스트 서버 시작 실패: " + string.Join("\n", ServerLog.TakeLast(10)));
            await Task.Delay(100);
        }
        Assert.Fail("테스트 서버 시작 시간 초과");
    }

    [ClassCleanup]
    public static async Task Cleanup()
    {
        if (_server is { HasExited: false })
        {
            _server.Kill(entireProcessTree: true);
            await _server.WaitForExitAsync();
        }
        _server?.Dispose();
        _http?.Dispose();
        if (_dbOptions is not null)
        {
            await using var db = new AppDbContext(_dbOptions);
            string actual = new MySqlConnectionStringBuilder(db.Database.GetConnectionString()
                ?? throw new InvalidOperationException("테스트 DB 연결이 없습니다.")).Database;
            Assert.AreEqual(DatabaseName, actual);
            Assert.IsTrue(actual.StartsWith("hb_guild_test_", StringComparison.Ordinal));
            await db.Database.EnsureDeletedAsync();
        }
    }

    [TestMethod]
    public async Task AuthenticationValidationAndMigrationPreserveDefinitions()
    {
        Player player = (await PlayersAsync(1))[0];
        await CallAsync(HttpMethod.Get, "api/guild", null, 401);
        await CallAsync(HttpMethod.Post, "hubs/chat/negotiate?negotiateVersion=1", null, 401);
        await CallAsync(HttpMethod.Get, "api/guild/me?access_token=" + Uri.EscapeDataString(player.Token), null, 401);
        await CallAsync(HttpMethod.Get, "api/guild/me", player, 404);
        await CallAsync(HttpMethod.Post, "api/guild", player, 400, new { name = "   ", joinMode = 1 });
        await CallAsync(HttpMethod.Post, "api/guild", player, 400, new { name = "잘못된모드", joinMode = 9 });
        await CallAsync(HttpMethod.Get, "api/guild?page=0", player, 400);
        await using var db = new AppDbContext(_dbOptions);
        Assert.AreEqual("복서", (await db.UnitDefinitions.FindAsync(1))!.Name);
        Assert.AreEqual("카우보이", (await db.UnitDefinitions.FindAsync(2))!.Name);
    }

    [TestMethod]
    public async Task ApprovalCancellationRejectionAndMasterPermissions()
    {
        Player[] p = await PlayersAsync(4);
        int guild = await CreateAsync(p[0], "승인");
        await CreateAsync(p[3], "다른길드");
        int request = (await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1], 200))
            .GetProperty("requestId").GetInt32();
        await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1], 409);
        Assert.AreEqual(1, (await CallAsync(HttpMethod.Get, "api/guild/requests/mine", p[1], 200)).GetArrayLength());
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", p[3], 404);
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", p[0], 200);
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", p[0], 409);
        await CallAsync(HttpMethod.Get, "api/guild/requests", p[1], 403);
        await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[2], 409);
        await CallAsync(HttpMethod.Post, "api/guild/leave", p[1], 200);
        await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[2], 200);
        await CallAsync(HttpMethod.Post, "api/guild/requests/mine/cancel", p[2], 200);
        await CallAsync(HttpMethod.Post, "api/guild/requests/mine/cancel", p[2], 404);
        int rejected = (await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[2], 200))
            .GetProperty("requestId").GetInt32();
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{rejected}/reject", p[0], 200);
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{rejected}/reject", p[0], 409);
        await using var db = new AppDbContext(_dbOptions);
        Assert.AreEqual(GuildJoinRequestStatus.Approved, (await db.GuildJoinRequests.FindAsync(request))!.Status);
        Assert.AreEqual(GuildJoinRequestStatus.Rejected, (await db.GuildJoinRequests.FindAsync(rejected))!.Status);
        Assert.IsTrue(await db.GuildJoinRequests.AnyAsync(r => r.UserId == p[2].Id
            && r.Status == GuildJoinRequestStatus.Canceled && r.DecidedAt != null));
    }

    [TestMethod]
    public async Task TransferAutomaticSuccessionAndLastMemberDeletion()
    {
        Player[] p = await PlayersAsync(3);
        string name = "운영_" + Guid.NewGuid().ToString("N")[..10];
        int guild = (await CallAsync(HttpMethod.Post, "api/guild", p[0], 201, new { name, joinMode = 0 }))
            .GetProperty("id").GetInt32();
        await CallAsync(HttpMethod.Post, "api/guild", p[2], 409, new { name = " " + name.ToLowerInvariant() + " ", joinMode = 0 });
        await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1], 200);
        await CallAsync(HttpMethod.Post, $"api/guild/members/{p[0].Id}/transfer", p[0], 400);
        await CallAsync(HttpMethod.Post, $"api/guild/members/{p[2].Id}/kick", p[0], 404);
        await CallAsync(HttpMethod.Post, $"api/guild/members/{p[1].Id}/transfer", p[0], 200);
        await CallAsync(HttpMethod.Post, $"api/guild/members/{p[1].Id}/kick", p[0], 403);
        await CallAsync(HttpMethod.Post, "api/guild/leave", p[1], 200);
        var current = await CallAsync(HttpMethod.Get, "api/guild/me", p[0], 200);
        Assert.AreEqual("Master", current.GetProperty("members")[0].GetProperty("role").GetString());
        await CallAsync(HttpMethod.Post, "api/guild/leave", p[0], 200);
        await CallAsync(HttpMethod.Get, "api/guild/me", p[0], 404);
        await using var db = new AppDbContext(_dbOptions);
        Assert.IsFalse(await db.Guilds.AnyAsync(g => g.Id == guild));
        Assert.IsFalse(await db.GuildMembers.AnyAsync(m => m.GuildId == guild));
    }

    [TestMethod]
    public async Task ConcurrentJoinsRespectCapacityAndSinglePendingRequest()
    {
        Player[] p = await PlayersAsync(6);
        int guild = await CreateAsync(p[0], "정원", auto: true);
        int[] statuses = await Task.WhenAll(
            StatusAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1]),
            StatusAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[2]));
        CollectionAssert.AreEquivalent(new[] { 200, 409 }, statuses, string.Join(",", statuses));
        int first = await CreateAsync(p[3], "신청A");
        int second = await CreateAsync(p[4], "신청B");
        statuses = await Task.WhenAll(
            StatusAsync(HttpMethod.Post, $"api/guild/{first}/join", p[5]),
            StatusAsync(HttpMethod.Post, $"api/guild/{second}/join", p[5]));
        CollectionAssert.AreEquivalent(new[] { 200, 409 }, statuses, string.Join(",", statuses));
        await using var db = new AppDbContext(_dbOptions);
        Assert.AreEqual(2, await db.GuildMembers.CountAsync(m => m.GuildId == guild));
        Assert.AreEqual(1, await db.GuildMembers.CountAsync(m => m.GuildId == guild && m.Role == GuildRole.Master));
        Assert.AreEqual(1, await db.GuildJoinRequests.CountAsync(r => r.UserId == p[5].Id
            && r.Status == GuildJoinRequestStatus.Pending));
    }

    [TestMethod]
    public async Task ConcurrentCreationAndApprovalCancellationPreserveMembership()
    {
        Player[] p = await PlayersAsync(3);
        int[] statuses = await Task.WhenAll(
            StatusAsync(HttpMethod.Post, "api/guild", p[0], new { name = "중복A_" + p[0].Id, joinMode = 1 }),
            StatusAsync(HttpMethod.Post, "api/guild", p[0], new { name = "중복B_" + p[0].Id, joinMode = 1 }));
        CollectionAssert.AreEquivalent(new[] { 201, 409 }, statuses);
        int guild = (await CallAsync(HttpMethod.Get, "api/guild/me", p[0], 200)).GetProperty("id").GetInt32();
        int request = (await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1], 200))
            .GetProperty("requestId").GetInt32();
        statuses = await Task.WhenAll(
            StatusAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", p[0]),
            StatusAsync(HttpMethod.Post, "api/guild/requests/mine/cancel", p[1]));
        Assert.AreEqual(1, statuses.Count(status => status == 200));
        Assert.IsTrue(statuses.All(status => status is 200 or 404 or 409));
        await using var db = new AppDbContext(_dbOptions);
        GuildJoinRequest row = (await db.GuildJoinRequests.FindAsync(request))!;
        Assert.AreEqual(row.Status == GuildJoinRequestStatus.Approved,
            await db.GuildMembers.AnyAsync(m => m.UserId == p[1].Id));
    }

    [TestMethod]
    public async Task JoiningOrCreatingCancelsPreviousPendingRequest()
    {
        Player[] p = await PlayersAsync(4);
        int approval = await CreateAsync(p[0], "대기");
        int auto = await CreateAsync(p[1], "자동", auto: true);
        await CallAsync(HttpMethod.Post, $"api/guild/{approval}/join", p[2], 200);
        var joined = await CallAsync(HttpMethod.Post, $"api/guild/{auto}/join", p[2], 200);
        Assert.AreEqual("Joined", joined.GetProperty("status").GetString());
        await CallAsync(HttpMethod.Post, $"api/guild/{approval}/join", p[3], 200);
        await CreateAsync(p[3], "생성취소");
        Assert.AreEqual(0, (await CallAsync(HttpMethod.Get, "api/guild/requests/mine", p[2], 200)).GetArrayLength());
        Assert.AreEqual(0, (await CallAsync(HttpMethod.Get, "api/guild/requests/mine", p[3], 200)).GetArrayLength());
    }

    [TestMethod]
    public async Task GuildChatUsesCurrentMembershipForAllConnectionsWithoutClientRefresh()
    {
        Player[] p = await PlayersAsync(4);
        int guild = await CreateAsync(p[0], "채팅A");
        int other = await CreateAsync(p[2], "채팅B", auto: true);
        await using var master = await SignalRProbe.ConnectAsync(_address, p[0].Token);
        await using var secondMasterConnection = await SignalRProbe.ConnectAsync(_address, p[0].Token);
        await using var applicant = await SignalRProbe.ConnectAsync(_address, p[1].Token, queryToken: true);
        await using var secondApplicantConnection = await SignalRProbe.ConnectAsync(_address, p[1].Token);
        await using var otherGuild = await SignalRProbe.ConnectAsync(_address, p[2].Token);
        await using var outsider = await SignalRProbe.ConnectAsync(_address, p[3].Token);
        await applicant.InvokeAsync("SendMessage", new object[] { "guild", "가입 전" }, expectError: true);
        int request = (await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", p[1], 200))
            .GetProperty("requestId").GetInt32();
        await CallAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", p[0], 200);
        await applicant.WaitEventAsync("GuildChanged", reason => reason.GetString() == "approved");
        await secondApplicantConnection.WaitEventAsync("GuildChanged", reason => reason.GetString() == "approved");
        await master.InvokeAsync("SendMessage", new object[] { "general", "전체 채팅 불가" }, expectError: true);
        await master.InvokeAsync("SendMessage", new object[] { "guild", "   " }, expectError: true);
        await master.InvokeAsync("SendMessage", new object[] { "guild", new string('가', 501) }, expectError: true);
        await master.InvokeAsync("SendMessage", new object[] { "guild", "우리 길드만" });
        foreach (var connection in new[] { master, secondMasterConnection, applicant, secondApplicantConnection })
        {
            var message = await connection.WaitEventAsync("ReceiveMessage", m => m.GetProperty("text").GetString() == "우리 길드만");
            Assert.AreEqual(guild, message.GetProperty("guildId").GetInt32());
            Assert.AreEqual(p[0].Id, message.GetProperty("senderId").GetInt32());
        }
        await otherGuild.AssertNoChatAsync("우리 길드만");
        await outsider.AssertNoChatAsync("우리 길드만");
        await applicant.InvokeAsync("RefreshGroups", Array.Empty<object>());
        await secondApplicantConnection.InvokeAsync("RefreshGroups", Array.Empty<object>());
        await CallAsync(HttpMethod.Post, $"api/guild/members/{p[1].Id}/kick", p[0], 200);
        await applicant.WaitEventAsync("GuildChanged", reason => reason.GetString() == "kicked");
        await secondApplicantConnection.WaitEventAsync("GuildChanged", reason => reason.GetString() == "kicked");
        // 강퇴 이후에는 RefreshGroups를 호출하지 않는다. 오래된 그룹에 있어도 수신하면 안 된다.
        await master.InvokeAsync("SendMessage", new object[] { "guild", "강퇴 후 비공개" });
        await master.WaitEventAsync("ReceiveMessage", m => m.GetProperty("text").GetString() == "강퇴 후 비공개");
        await applicant.AssertNoChatAsync("강퇴 후 비공개");
        await secondApplicantConnection.AssertNoChatAsync("강퇴 후 비공개");
        await applicant.InvokeAsync("SendMessage", new object[] { "guild", "강퇴 후 발신" }, expectError: true);
        await CallAsync(HttpMethod.Post, $"api/guild/{other}/join", p[1], 200);
        await otherGuild.InvokeAsync("SendMessage", new object[] { "guild", "새 길드" });
        await applicant.WaitEventAsync("ReceiveMessage", m => m.GetProperty("text").GetString() == "새 길드");
        await master.AssertNoChatAsync("새 길드");
        await CallAsync(HttpMethod.Post, "api/guild/leave", p[1], 200);
        await otherGuild.InvokeAsync("SendMessage", new object[] { "guild", "탈퇴 후 비공개" });
        await applicant.AssertNoChatAsync("탈퇴 후 비공개");
        await secondApplicantConnection.AssertNoChatAsync("탈퇴 후 비공개");
    }

    [TestMethod]
    public async Task ChatRateLimitAndReconnectKeepGuildIsolation()
    {
        Player player = (await PlayersAsync(1))[0];
        await CreateAsync(player, "속도");
        await using (var chat = await SignalRProbe.ConnectAsync(_address, player.Token))
        {
            for (int i = 0; i < 5; i++)
                await chat.InvokeAsync("SendMessage", new object[] { "guild", $"속도{i}" });
            await chat.InvokeAsync("SendMessage", new object[] { "guild", "제한" }, expectError: true);
        }
        await using var reconnected = await SignalRProbe.ConnectAsync(_address, player.Token);
        await reconnected.InvokeAsync("SendMessage", new object[] { "guild", "재연결" });
        await reconnected.WaitEventAsync("ReceiveMessage", m => m.GetProperty("text").GetString() == "재연결");
    }

#if UNITY_CLIENT_TRANSPORT_AVAILABLE
    [TestMethod]
    public async Task UnityClientTransportConnectsReceivesAndLosesPermissionAfterKick()
    {
        Player[] players = await PlayersAsync(2);
        int guild = await CreateAsync(players[0], "클라이언트");
        var master = new Networking.GuildChatConnection(_address.ToString(), players[0].Token);
        var member = new Networking.GuildChatConnection(_address.ToString(), players[1].Token);
        var approved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var kicked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var message = new TaskCompletionSource<Networking.Dtos.ChatMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
        member.GuildChanged += reason =>
        {
            if (reason == "approved") approved.TrySetResult();
            if (reason == "kicked") kicked.TrySetResult();
        };
        member.MessageReceived += received => message.TrySetResult(received);
        try
        {
            await master.ConnectAsync();
            await member.ConnectAsync();
            Assert.IsTrue(master.IsConnected);
            Assert.IsTrue(member.IsConnected);
            int request = (await CallAsync(HttpMethod.Post, $"api/guild/{guild}/join", players[1], 200))
                .GetProperty("requestId").GetInt32();
            await CallAsync(HttpMethod.Post, $"api/guild/requests/{request}/approve", players[0], 200);
            await approved.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await member.RefreshGroupsAsync();
            await master.SendMessageAsync("Unity 클라이언트 전송 확인");
            var received = await message.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.AreEqual("guild", received.Channel);
            Assert.AreEqual(guild, received.GuildId);
            Assert.AreEqual(players[0].Id, received.SenderId);
            Assert.AreEqual("Unity 클라이언트 전송 확인", received.Text);
            await CallAsync(HttpMethod.Post, $"api/guild/members/{players[1].Id}/kick", players[0], 200);
            await kicked.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Assert.ThrowsExceptionAsync<Microsoft.AspNetCore.SignalR.HubException>(
                () => member.SendMessageAsync("강퇴 후 전송 불가"));
        }
        finally
        {
            await master.CloseAsync();
            await member.CloseAsync();
        }
    }

#endif

    [TestMethod]
    public async Task DeckRequiresAuthenticationAndRejectsInvalidOrUnownedCards()
    {
        Player player = (await PlayersAsync(1))[0];
        await CallAsync(HttpMethod.Get, "api/units/deck", null, 401);
        await CallAsync(HttpMethod.Put, "api/units/deck", null, 401, new { unitDefinitionIds = new[] { 1 } });
        var empty = await CallAsync(HttpMethod.Get, "api/units/deck", player, 200);
        Assert.AreEqual(0, empty.GetProperty("unitDefinitionIds").GetArrayLength());
        foreach (int[] ids in new[] { new[] { 1 }, new[] { 9999 }, new[] { 0 }, new[] { -1 }, new[] { 1, 1 }, new[] { 1, 2, 3, 4 } })
            await CallAsync(HttpMethod.Put, "api/units/deck", player, 400, new { unitDefinitionIds = ids });
        await CallAsync(HttpMethod.Put, "api/units/deck", player, 400, new { unitDefinitionIds = (int[]?)null });
        var unchanged = await CallAsync(HttpMethod.Get, "api/units/deck", player, 200);
        Assert.AreEqual(0, unchanged.GetProperty("unitDefinitionIds").GetArrayLength());
    }

    [TestMethod]
    public async Task DeckPersistsOrderAllowsUnlockedZeroCountAndIsolatesAccounts()
    {
        Player player = await DeckPlayerAsync(1, 2, 3, 4);
        Player other = (await PlayersAsync(1))[0];
        var saved = await CallAsync(HttpMethod.Put, "api/units/deck", player, 200, new { unitDefinitionIds = new[] { 3, 1, 2 } });
        CollectionAssert.AreEqual(new[] { 3, 1, 2 }, saved.GetProperty("unitDefinitionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray());
        var loaded = await CallAsync(HttpMethod.Get, "api/units/deck", player, 200);
        CollectionAssert.AreEqual(new[] { 3, 1, 2 }, loaded.GetProperty("unitDefinitionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray());
        Assert.AreEqual(0, (await CallAsync(HttpMethod.Get, "api/units/deck", other, 200)).GetProperty("unitDefinitionIds").GetArrayLength());
        await CallAsync(HttpMethod.Put, "api/units/deck", other, 400, new { unitDefinitionIds = new[] { 1 } });
        await CallAsync(HttpMethod.Put, "api/units/deck", player, 200, new { unitDefinitionIds = new[] { 2, 3, 1 } });
        await CallAsync(HttpMethod.Put, "api/units/deck", player, 400, new { unitDefinitionIds = new[] { 1, 2, 3, 4 } });
        await CallAsync(HttpMethod.Put, "api/units/deck", player, 400, new { unitDefinitionIds = new[] { 1, 1 } });
        loaded = await CallAsync(HttpMethod.Get, "api/units/deck", player, 200);
        CollectionAssert.AreEqual(new[] { 2, 3, 1 }, loaded.GetProperty("unitDefinitionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray());
        await using (var db = new AppDbContext(_dbOptions))
        {
            var slots = await db.UserDeckSlots.Where(x => x.UserId == player.Id).OrderBy(x => x.Position).ToListAsync();
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, slots.Select(x => x.Position).ToArray());
        }
        await CallAsync(HttpMethod.Put, "api/units/deck", player, 200, new { unitDefinitionIds = Array.Empty<int>() });
        Assert.AreEqual(0, (await CallAsync(HttpMethod.Get, "api/units/deck", player, 200)).GetProperty("unitDefinitionIds").GetArrayLength());
    }

    [TestMethod]
    public async Task DeckConcurrentReplacementsRemainAtomic()
    {
        Player player = await DeckPlayerAsync(1, 2);
        int[] results = await Task.WhenAll(
            StatusAsync(HttpMethod.Put, "api/units/deck", player, new { unitDefinitionIds = new[] { 1, 2 } }),
            StatusAsync(HttpMethod.Put, "api/units/deck", player, new { unitDefinitionIds = new[] { 2, 1 } }));
        Assert.IsTrue(results.All(status => status is 200 or 409));
        Assert.IsTrue(results.Contains(200));
        int[] deck = (await CallAsync(HttpMethod.Get, "api/units/deck", player, 200))
            .GetProperty("unitDefinitionIds").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        Assert.IsTrue(deck.SequenceEqual(new[] { 1, 2 }) || deck.SequenceEqual(new[] { 2, 1 }));
    }

    [TestMethod]
    public void ClientUnitDeckEnforcesCapacityDuplicatesAndIndependentDrafts()
    {
        var deck = new Units.UnitDeck();
        Assert.IsTrue(deck.TryAdd(1));
        Assert.IsFalse(deck.TryAdd(1));
        Assert.IsFalse(deck.TryAdd(0));
        Assert.IsTrue(deck.TryAdd(2));
        Assert.IsTrue(deck.TryAdd(3));
        Assert.IsFalse(deck.TryAdd(4));
        var draft = new Units.UnitDeck(deck.UnitIds);
        draft.RemoveAt(1);
        Assert.IsTrue(draft.TryAdd(4));
        CollectionAssert.AreEqual(new[] { 1, 3, 4 }, draft.UnitIds.ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, deck.UnitIds.ToArray());
        Assert.ThrowsException<ArgumentException>(() => new Units.UnitDeck(new[] { 1, 1 }));
        Assert.ThrowsException<ArgumentException>(() => new Units.UnitDeck(new[] { 1, 2, 3, 4 }));
    }

    private static async Task<Player> DeckPlayerAsync(params int[] unitIds)
    {
        Player player = (await PlayersAsync(1))[0];
        await using var db = new AppDbContext(_dbOptions);
        foreach (int id in unitIds.Where(id => id > 2))
            if (!await db.UnitDefinitions.AnyAsync(x => x.Id == id))
                db.UnitDefinitions.Add(new UnitDefinition { Id = id, Name = "덱테스트" + id });
        await db.SaveChangesAsync();
        db.UserUnits.AddRange(unitIds.Select(id => new UserUnit { UserId = player.Id, UnitDefinitionId = id, Level = 1, CardCount = 0 }));
        await db.SaveChangesAsync();
        return player;
    }

    private static async Task<Player[]> PlayersAsync(int count)
    {
        await using var db = new AppDbContext(_dbOptions);
        var users = Enumerable.Range(0, count).Select(_ => new User
        {
            Username = "guildtest_" + Guid.NewGuid().ToString("N"), Nickname = "테스트유저", PasswordHash = "unused"
        }).ToArray();
        db.Users.AddRange(users);
        await db.SaveChangesAsync();
        var tokens = new TokenService(_tokenConfig);
        return users.Select(user => new Player(user.Id, tokens.CreateToken(user).token)).ToArray();
    }

    private static async Task<int> CreateAsync(Player player, string prefix, bool auto = false)
        => (await CallAsync(HttpMethod.Post, "api/guild", player, 201,
            new { name = prefix + "_" + Guid.NewGuid().ToString("N")[..10], joinMode = auto ? 0 : 1 }))
            .GetProperty("id").GetInt32();

    private static async Task<JsonElement> CallAsync(HttpMethod method, string path, Player? player,
        int status, object? body = null)
    {
        using var response = await SendAsync(method, path, player, body);
        Assert.AreEqual(status, (int)response.StatusCode, $"{method} {path.Split('?')[0]}");
        string text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
            return default;
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task<int> StatusAsync(HttpMethod method, string path, Player player, object? body = null)
    {
        using var response = await SendAsync(method, path, player, body);
        return (int)response.StatusCode;
    }

    private static Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, Player? player, object? body)
    {
        var request = new HttpRequestMessage(method, path);
        if (player is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", player.Token);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return SendAndDisposeRequestAsync(request);
    }

    private static async Task<HttpResponseMessage> SendAndDisposeRequestAsync(HttpRequestMessage request)
    {
        using (request)
            return await _http.SendAsync(request);
    }
}
