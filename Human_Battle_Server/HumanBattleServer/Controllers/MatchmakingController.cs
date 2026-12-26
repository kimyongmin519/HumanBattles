using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumanBattleServer.Controllers;

[ApiController]
[Authorize]
[Route("api/matchmaking")]
public class MatchmakingController : ControllerBase
{
    private readonly MatchmakingService _matchmakingService;

    public MatchmakingController(MatchmakingService matchmakingService) => _matchmakingService = matchmakingService;

    [HttpPost]
    public Task<IActionResult> Match(CancellationToken ct)
        => ExecuteAsync(userId => _matchmakingService.MatchAsync(userId, ct));

    private async Task<IActionResult> ExecuteAsync<T>(Func<int, Task<T>> operation)
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out int userId) || userId <= 0)
            return Unauthorized(new { message = "로그인 정보가 없습니다." });
        try
        {
            return Ok(await operation(userId));
        }
        catch (MatchmakingOperationException exception)
        {
            return StatusCode(exception.StatusCode, new { code = exception.Code, message = exception.Message });
        }
    }
}
