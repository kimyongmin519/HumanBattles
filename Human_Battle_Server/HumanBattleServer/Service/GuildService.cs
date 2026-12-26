using System.Text;
using HumanBattleServer.Dtos;
using HumanBattleServer.Entities;
using HumanBattleServer.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MySqlConnector;

namespace HumanBattleServer.Service;

public class GuildService
{
    private readonly AppDbContext _db;
    private readonly IHubContext<ChatHub> _chatHub;
    private readonly ILogger<GuildService> _logger;
    private readonly int _capacity;

    public GuildService(AppDbContext db, IHubContext<ChatHub> chatHub,
        IOptions<GuildOptions> options, ILogger<GuildService> logger)
    {
        _db = db;
        _chatHub = chatHub;
        _logger = logger;
        _capacity = options.Value.Capacity;
    }

    public async Task<List<GuildListItem>> ListAsync(string? search, int page, int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.Guilds.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = NormalizeName(search);
            query = query.Where(guild => guild.NormalizedName.Contains(term));
        }

        var rows = await query.OrderBy(guild => guild.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(guild => new { guild.Id, guild.Name, guild.JoinMode, MemberCount = guild.Members.Count })
            .ToListAsync(ct);

        return rows.Select(guild => new GuildListItem
        {
            Id = guild.Id, Name = guild.Name, JoinMode = guild.JoinMode.ToString(),
            MemberCount = guild.MemberCount, Capacity = _capacity
        }).ToList();
    }

    public async Task<GuildResponse> GetMyGuildAsync(int userId, CancellationToken ct = default)
    {
        int? guildId = await _db.GuildMembers.AsNoTracking()
            .Where(member => member.UserId == userId)
            .Select(member => (int?)member.GuildId).SingleOrDefaultAsync(ct);
        if (guildId is null)
            throw Error(404, "NotInGuild", "가입한 길드가 없습니다.");
        return await LoadResponseAsync(guildId.Value, ct);
    }

    public async Task<GuildResponse> CreateAsync(int userId, CreateGuildRequest request,
        CancellationToken ct = default)
    {
        User user = await RequireUserAsync(userId, ct);
        await RequireNoMembershipAsync(userId, ct);
        string name = request.Name?.Trim() ?? "";
        string normalized = NormalizeName(name);
        if (name.Length is < 1 or > 50 || normalized.Length > 100 || name.Any(char.IsControl)
            || !Enum.IsDefined(request.JoinMode))
            throw Error(400, "InvalidGuild", "길드 이름 또는 가입 방식을 확인하세요.");
        if (await _db.Guilds.AnyAsync(guild => guild.NormalizedName == normalized, ct))
            throw Error(409, "NameTaken", "이미 사용 중인 길드 이름입니다.");

        await CancelPendingAsync(userId, ct);
        var guild = new Guild { Name = name, NormalizedName = normalized, JoinMode = request.JoinMode };
        guild.Members.Add(new GuildMember { User = user, Role = GuildRole.Master });
        _db.Guilds.Add(guild);
        Touch(user);
        await SaveAsync(ct);
        await NotifyAsync(guild.Id, userId, "created");
        return await LoadResponseAsync(guild.Id, ct);
    }

    public async Task<GuildJoinResponse> JoinAsync(int userId, int guildId, CancellationToken ct = default)
    {
        User user = await RequireUserAsync(userId, ct);
        await RequireNoMembershipAsync(userId, ct);
        Guild guild = await _db.Guilds.SingleOrDefaultAsync(guild => guild.Id == guildId, ct)
            ?? throw Error(404, "GuildNotFound", "길드를 찾을 수 없습니다.");
        await RequireSpaceAsync(guild.Id, ct);

        GuildJoinRequest? joinRequest = null;
        if (guild.JoinMode == GuildJoinMode.Approval)
        {
            if (await _db.GuildJoinRequests.AnyAsync(request => request.UserId == userId
                && request.Status == GuildJoinRequestStatus.Pending, ct))
                throw Error(409, "AlreadyRequested", "이미 대기 중인 가입 신청이 있습니다.");
            joinRequest = new GuildJoinRequest { Guild = guild, User = user };
            _db.GuildJoinRequests.Add(joinRequest);
        }
        else
        {
            await CancelPendingAsync(userId, ct);
            _db.GuildMembers.Add(new GuildMember { Guild = guild, User = user });
        }

        Touch(user);
        Touch(guild);
        await SaveAsync(ct);
        await NotifyAsync(guildId, userId, joinRequest is null ? "joined" : "requested");
        return new GuildJoinResponse
        {
            Status = joinRequest is null ? "Joined" : "Pending",
            RequestId = joinRequest?.Id,
            Guild = joinRequest is null ? await LoadResponseAsync(guildId, ct) : null
        };
    }

    public async Task<List<GuildJoinRequestItem>> GetRequestsAsync(int userId, CancellationToken ct = default)
    {
        GuildMember me = await RequireMasterAsync(userId, ct);
        return await PendingRequests().Where(request => request.GuildId == me.GuildId).ToListAsync(ct);
    }

    public Task<List<GuildJoinRequestItem>> GetMyRequestsAsync(int userId, CancellationToken ct = default)
        => PendingRequests().Where(request => request.UserId == userId).ToListAsync(ct);

    public async Task<GuildResponse> ApproveAsync(int userId, int requestId, CancellationToken ct = default)
    {
        GuildMember me = await RequireMasterAsync(userId, ct);
        GuildJoinRequest request = await RequireRequestAsync(requestId, me.GuildId, ct);
        await RequireNoMembershipAsync(request.UserId, ct);
        await RequireSpaceAsync(me.GuildId, ct);
        _db.GuildMembers.Add(new GuildMember { Guild = me.Guild, User = request.User });
        Decide(request, GuildJoinRequestStatus.Approved);
        Touch(request.User);
        Touch(me.Guild);
        await SaveAsync(ct);
        await NotifyAsync(me.GuildId, request.UserId, "approved");
        return await LoadResponseAsync(me.GuildId, ct);
    }

    public async Task RejectAsync(int userId, int requestId, CancellationToken ct = default)
    {
        GuildMember me = await RequireMasterAsync(userId, ct);
        GuildJoinRequest request = await RequireRequestAsync(requestId, me.GuildId, ct);
        Decide(request, GuildJoinRequestStatus.Rejected);
        Touch(request.User);
        Touch(me.Guild);
        await SaveAsync(ct);
        await NotifyAsync(me.GuildId, request.UserId, "rejected");
    }

    public async Task CancelMyRequestAsync(int userId, CancellationToken ct = default)
    {
        User user = await RequireUserAsync(userId, ct);
        GuildJoinRequest request = await _db.GuildJoinRequests
            .SingleOrDefaultAsync(request => request.UserId == userId
                && request.Status == GuildJoinRequestStatus.Pending, ct)
            ?? throw Error(404, "RequestNotFound", "대기 중인 가입 신청이 없습니다.");
        Decide(request, GuildJoinRequestStatus.Canceled);
        Touch(user);
        await SaveAsync(ct);
        await NotifyAsync(request.GuildId, userId, "canceled");
    }

    public async Task LeaveAsync(int userId, CancellationToken ct = default)
    {
        GuildMember me = await RequireMemberAsync(userId, ct);
        if (me.Role == GuildRole.Master)
        {
            GuildMember? successor = await _db.GuildMembers
                .Where(member => member.GuildId == me.GuildId && member.UserId != userId)
                .OrderBy(member => member.JoinedAt).ThenBy(member => member.Id).FirstOrDefaultAsync(ct);
            if (successor is null)
                _db.Guilds.Remove(me.Guild);
            else
                successor.Role = GuildRole.Master;
        }

        _db.GuildMembers.Remove(me);
        Touch(me.User);
        Touch(me.Guild);
        await SaveAsync(ct);
        await NotifyAsync(me.GuildId, userId, "left");
    }

    public async Task<GuildResponse> KickAsync(int userId, int targetUserId, CancellationToken ct = default)
    {
        GuildMember me = await RequireMasterAsync(userId, ct);
        RequireOtherUser(userId, targetUserId);
        GuildMember target = await RequireTargetAsync(me.GuildId, targetUserId, ct);
        _db.GuildMembers.Remove(target);
        Touch(target.User);
        Touch(me.Guild);
        await SaveAsync(ct);
        await NotifyAsync(me.GuildId, targetUserId, "kicked");
        return await LoadResponseAsync(me.GuildId, ct);
    }

    public async Task<GuildResponse> TransferMasterAsync(int userId, int targetUserId,
        CancellationToken ct = default)
    {
        GuildMember me = await RequireMasterAsync(userId, ct);
        RequireOtherUser(userId, targetUserId);
        GuildMember target = await RequireTargetAsync(me.GuildId, targetUserId, ct);
        me.Role = GuildRole.Member;
        target.Role = GuildRole.Master;
        Touch(me.Guild);
        await SaveAsync(ct);
        await NotifyAsync(me.GuildId, targetUserId, "transferred");
        return await LoadResponseAsync(me.GuildId, ct);
    }

    private IQueryable<GuildJoinRequestItem> PendingRequests()
        => _db.GuildJoinRequests.AsNoTracking()
            .Where(request => request.Status == GuildJoinRequestStatus.Pending)
            .OrderBy(request => request.RequestedAt).ThenBy(request => request.Id)
            .Select(request => new GuildJoinRequestItem
            {
                Id = request.Id, GuildId = request.GuildId, GuildName = request.Guild.Name,
                UserId = request.UserId, Nickname = request.User.Nickname, RequestedAt = request.RequestedAt
            });

    private async Task<GuildResponse> LoadResponseAsync(int guildId, CancellationToken ct)
    {
        Guild guild = await _db.Guilds.AsNoTracking().Include(guild => guild.Members)
            .ThenInclude(member => member.User).SingleOrDefaultAsync(guild => guild.Id == guildId, ct)
            ?? throw Error(404, "GuildNotFound", "길드를 찾을 수 없습니다.");
        return new GuildResponse
        {
            Id = guild.Id, Name = guild.Name, JoinMode = guild.JoinMode.ToString(), CreatedAt = guild.CreatedAt,
            Capacity = _capacity, MemberCount = guild.Members.Count,
            Members = guild.Members.OrderBy(member => member.Role).ThenBy(member => member.JoinedAt)
                .ThenBy(member => member.Id).Select(member => new GuildMemberResponse
                {
                    UserId = member.UserId, Nickname = member.User.Nickname,
                    Role = member.Role.ToString(), JoinedAt = member.JoinedAt
                }).ToList()
        };
    }

    private async Task<User> RequireUserAsync(int userId, CancellationToken ct)
        => await _db.Users.SingleOrDefaultAsync(user => user.Id == userId, ct)
            ?? throw Error(404, "UserNotFound", "사용자를 찾을 수 없습니다.");

    private async Task RequireNoMembershipAsync(int userId, CancellationToken ct)
    {
        if (await _db.GuildMembers.AnyAsync(member => member.UserId == userId, ct))
            throw Error(409, "AlreadyInGuild", "이미 길드에 가입되어 있습니다.");
    }

    private async Task RequireSpaceAsync(int guildId, CancellationToken ct)
    {
        if (await _db.GuildMembers.CountAsync(member => member.GuildId == guildId, ct) >= _capacity)
            throw Error(409, "GuildFull", "길드 정원이 가득 찼습니다.");
    }

    private async Task<GuildMember> RequireMemberAsync(int userId, CancellationToken ct)
        => await _db.GuildMembers.Include(member => member.Guild).Include(member => member.User)
            .SingleOrDefaultAsync(member => member.UserId == userId, ct)
            ?? throw Error(404, "NotInGuild", "가입한 길드가 없습니다.");

    private async Task<GuildMember> RequireMasterAsync(int userId, CancellationToken ct)
    {
        GuildMember member = await RequireMemberAsync(userId, ct);
        if (member.Role != GuildRole.Master)
            throw Error(403, "MasterRequired", "길드장만 실행할 수 있습니다.");
        return member;
    }

    private async Task<GuildMember> RequireTargetAsync(int guildId, int targetUserId, CancellationToken ct)
        => await _db.GuildMembers.Include(member => member.User)
            .SingleOrDefaultAsync(member => member.GuildId == guildId && member.UserId == targetUserId, ct)
            ?? throw Error(404, "TargetNotMember", "같은 길드의 멤버를 찾을 수 없습니다.");

    private async Task<GuildJoinRequest> RequireRequestAsync(int requestId, int guildId, CancellationToken ct)
    {
        GuildJoinRequest request = await _db.GuildJoinRequests.Include(request => request.User)
            .SingleOrDefaultAsync(request => request.Id == requestId && request.GuildId == guildId, ct)
            ?? throw Error(404, "RequestNotFound", "가입 신청을 찾을 수 없습니다.");
        if (request.Status != GuildJoinRequestStatus.Pending)
            throw Error(409, "RequestNotPending", "이미 처리된 가입 신청입니다.");
        return request;
    }

    private async Task CancelPendingAsync(int userId, CancellationToken ct)
    {
        var requests = await _db.GuildJoinRequests.Where(request => request.UserId == userId
            && request.Status == GuildJoinRequestStatus.Pending).ToListAsync(ct);
        foreach (GuildJoinRequest request in requests)
            Decide(request, GuildJoinRequestStatus.Canceled);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            // 소속/신청/길드의 Revision 변경을 한 번에 저장해 정원과 권한 경쟁을 검사한다.
            await _db.SaveChangesAsync(ct);
        }
        catch (Exception exception) when (IsConflict(exception))
        {
            throw Error(409, "GuildConflict", "중복 또는 동시 요청입니다. 새로 조회한 후 다시 시도하세요.");
        }
    }

    private static bool IsConflict(Exception exception)
    {
        // Pomelo가 교착 상태를 InvalidOperationException으로 감싸는 경우도 확인한다.
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException
                || current is MySqlException { Number: 1062 or 1205 or 1213 })
                return true;
        }
        return false;
    }

    private async Task NotifyAsync(int guildId, int extraUserId, string reason)
    {
        try
        {
            var recipients = await _db.GuildMembers.AsNoTracking()
                .Where(member => member.GuildId == guildId).Select(member => member.UserId).ToListAsync();
            recipients.Add(extraUserId);
            await _chatHub.Clients.Users(recipients.Distinct().Select(id => id.ToString()).ToList())
                .SendAsync("GuildChanged", reason);
        }
        catch (Exception exception)
        {
            // DB 저장은 이미 완료됐다. 알림 실패 때문에 사용자가 같은 명령을 재실행하지 않게 한다.
            _logger.LogWarning(exception, "길드 {GuildId} 변경 알림 실패 ({Reason})", guildId, reason);
        }
    }

    private static void RequireOtherUser(int userId, int targetUserId)
    {
        if (userId == targetUserId)
            throw Error(400, "CannotTargetSelf", "자신을 대상으로 지정할 수 없습니다.");
    }

    private static void Decide(GuildJoinRequest request, GuildJoinRequestStatus status)
    {
        request.Status = status;
        request.DecidedAt = DateTime.UtcNow;
    }

    private static string NormalizeName(string name) => name.Trim().Normalize(NormalizationForm.FormKC).ToUpperInvariant();
    private static void Touch(User user) => user.GuildRevision = Guid.NewGuid();
    private static void Touch(Guild guild) => guild.Revision = Guid.NewGuid();
    private static GuildOperationException Error(int status, string code, string message) => new(status, code, message);
}
