using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Dtos;
using HumanBattleServer.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumanBattleServer.Controllers;

[ApiController]
[Authorize]
[Route("api/guild")]
public class GuildController : ControllerBase
{
    private readonly GuildService _guildService;

    public GuildController(GuildService guildService) => _guildService = guildService;

    [HttpGet]
    public Task<IActionResult> List([FromQuery, StringLength(50)] string? search,
        [FromQuery, Range(1, 1000000)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20, CancellationToken ct = default)
        => ExecuteAsync(_ => _guildService.ListAsync(search, page, pageSize, ct));

    [HttpGet("me")]
    public Task<IActionResult> Me(CancellationToken ct)
        => ExecuteAsync(userId => _guildService.GetMyGuildAsync(userId, ct));

    [HttpPost]
    public Task<IActionResult> Create(CreateGuildRequest request, CancellationToken ct)
        => ExecuteAsync(userId => _guildService.CreateAsync(userId, request, ct), created: true);

    [HttpPost("{guildId:int:min(1)}/join")]
    public Task<IActionResult> Join(int guildId, CancellationToken ct)
        => ExecuteAsync(userId => _guildService.JoinAsync(userId, guildId, ct));

    [HttpGet("requests")]
    public Task<IActionResult> Requests(CancellationToken ct)
        => ExecuteAsync(userId => _guildService.GetRequestsAsync(userId, ct));

    [HttpGet("requests/mine")]
    public Task<IActionResult> MyRequests(CancellationToken ct)
        => ExecuteAsync(userId => _guildService.GetMyRequestsAsync(userId, ct));

    [HttpPost("requests/{requestId:int:min(1)}/approve")]
    public Task<IActionResult> Approve(int requestId, CancellationToken ct)
        => ExecuteAsync(userId => _guildService.ApproveAsync(userId, requestId, ct));

    [HttpPost("requests/{requestId:int:min(1)}/reject")]
    public Task<IActionResult> Reject(int requestId, CancellationToken ct)
        => ExecuteCommandAsync(userId => _guildService.RejectAsync(userId, requestId, ct), "가입 신청을 거절했습니다.");

    [HttpPost("requests/mine/cancel")]
    public Task<IActionResult> Cancel(CancellationToken ct)
        => ExecuteCommandAsync(userId => _guildService.CancelMyRequestAsync(userId, ct), "가입 신청을 취소했습니다.");

    [HttpPost("leave")]
    public Task<IActionResult> Leave(CancellationToken ct)
        => ExecuteCommandAsync(userId => _guildService.LeaveAsync(userId, ct), "길드에서 탈퇴했습니다.");

    [HttpPost("members/{targetUserId:int:min(1)}/kick")]
    public Task<IActionResult> Kick(int targetUserId, CancellationToken ct)
        => ExecuteAsync(userId => _guildService.KickAsync(userId, targetUserId, ct));

    [HttpPost("members/{targetUserId:int:min(1)}/transfer")]
    public Task<IActionResult> Transfer(int targetUserId, CancellationToken ct)
        => ExecuteAsync(userId => _guildService.TransferMasterAsync(userId, targetUserId, ct));

    private async Task<IActionResult> ExecuteAsync<T>(Func<int, Task<T>> operation, bool created = false)
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out int userId) || userId <= 0)
            return Unauthorized(new { message = "로그인 정보가 없습니다." });
        try
        {
            T result = await operation(userId);
            return created ? Created("/api/guild/me", result) : Ok(result);
        }
        catch (GuildOperationException exception)
        {
            return StatusCode(exception.StatusCode, new { code = exception.Code, message = exception.Message });
        }
    }

    private Task<IActionResult> ExecuteCommandAsync(Func<int, Task> operation, string message)
        => ExecuteAsync(async userId =>
        {
            await operation(userId);
            return new { message };
        });
}
