using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Dtos;
using HumanBattleServer.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HumanBattleServer.Controllers;

[ApiController]
[Authorize]
[Route("api/units/deck")]
public class UserDeckController : ControllerBase
{
    private readonly UserDeckService _deckService;

    public UserDeckController(UserDeckService deckService) => _deckService = deckService;

    [HttpGet]
    public Task<IActionResult> Get(CancellationToken ct)
        => ExecuteAsync(userId => _deckService.GetAsync(userId, ct));

    [HttpPut]
    public Task<IActionResult> Save(SaveDeckRequest request, CancellationToken ct)
        => ExecuteAsync(userId => _deckService.SaveAsync(userId, request.UnitDefinitionIds, ct));

    private async Task<IActionResult> ExecuteAsync(Func<int, Task<DeckResponse?>> operation)
    {
        if (!int.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out int userId) || userId <= 0)
            return Unauthorized(new { message = "로그인 정보가 없습니다." });
        try
        {
            DeckResponse? result = await operation(userId);
            return result is null ? NotFound(new { message = "사용자를 찾을 수 없습니다." }) : Ok(result);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { message = "덱이 다른 요청에서 변경되었습니다. 새로고침 후 다시 시도해주세요." });
        }
    }
}
