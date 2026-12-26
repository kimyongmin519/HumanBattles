using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Dtos;
using HumanBattleServer.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private const string GuildGroupKey = "guildGroup";
    private const string RecentMessagesKey = "recentMessages";
    private readonly AppDbContext _db;

    public ChatHub(AppDbContext db) => _db = db;

    public override async Task OnConnectedAsync()
    {
        GetUserId();
        await RefreshGroups();
        await base.OnConnectedAsync();
    }

    public async Task RefreshGroups()
    {
        int userId = GetUserId();
        int? guildId = await _db.GuildMembers.AsNoTracking().Where(member => member.UserId == userId)
            .Select(member => (int?)member.GuildId).SingleOrDefaultAsync(Context.ConnectionAborted);
        string? group = guildId is null ? null : $"guild:{guildId}";
        string? previous = Context.Items.TryGetValue(GuildGroupKey, out var value) ? value as string : null;
        if (previous == group)
            return;
        if (previous is not null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, previous, Context.ConnectionAborted);
        Context.Items.Remove(GuildGroupKey);
        if (group is not null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
            Context.Items[GuildGroupKey] = group;
        }
    }

    public async Task SendMessage(string channelCode, string text)
    {
        if (channelCode != "guild")
            throw new HubException("길드 채팅만 사용할 수 있습니다.");
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 500)
            throw new HubException("메시지는 1~500자로 입력하세요.");

        int userId = GetUserId();
        // 토큰/연결에 캐시한 소속 대신 현재 DB 소속과 닉네임을 사용한다.
        var sender = await _db.GuildMembers.AsNoTracking().Where(member => member.UserId == userId)
            .Select(member => new { member.GuildId, member.User.Nickname })
            .SingleOrDefaultAsync(Context.ConnectionAborted);
        if (sender is null)
            throw new HubException("길드에 가입해야 채팅할 수 있습니다.");

        CheckMessageRate();
        var memberIds = await _db.GuildMembers.AsNoTracking()
            .Where(member => member.GuildId == sender.GuildId)
            .Select(member => member.UserId).ToListAsync(Context.ConnectionAborted);
        // 오래된 그룹에 남아 있어도 탈퇴/강퇴된 사용자는 다음 메시지를 받을 수 없다.
        // 한 사용자의 여러 연결에도 전달하며 RefreshGroups를 강요하지 않는다.
        await Clients.Users(memberIds.Select(id => id.ToString()).ToList()).SendAsync("ReceiveMessage",
            new ChatMessage("guild", sender.Nickname, text.Trim(), sender.GuildId, userId, DateTime.UtcNow),
            Context.ConnectionAborted);
    }

    private int GetUserId()
    {
        if (!int.TryParse(Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub), out int userId) || userId <= 0)
            throw new HubException("로그인 정보가 없습니다.");
        return userId;
    }

    private void CheckMessageRate()
    {
        if (!Context.Items.TryGetValue(RecentMessagesKey, out var value) || value is not Queue<DateTime> recent)
        {
            recent = new Queue<DateTime>();
            Context.Items[RecentMessagesKey] = recent;
        }

        DateTime now = DateTime.UtcNow;
        while (recent.TryPeek(out DateTime first) && first <= now.AddSeconds(-5))
            recent.Dequeue();
        if (recent.Count >= 5)
            throw new HubException("메시지를 너무 빠르게 전송하고 있습니다. 잠시 후 다시 시도하세요.");
        recent.Enqueue(now);
    }
}
