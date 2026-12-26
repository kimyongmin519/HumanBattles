using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Dtos;
using HumanBattleServer.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumanBattleServer.Controllers;

[ApiController]
[Route("api/units")]
[Authorize]
public class UserUnitsController : ControllerBase
{
    private readonly UserUnitService _userUnitService;
    private readonly IWebHostEnvironment _environment;

    public UserUnitsController(UserUnitService userUnitService, IWebHostEnvironment environment)
    {
        _userUnitService = userUnitService;
        _environment = environment;
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        string? userIdText = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdText, out int userId))
            return Unauthorized(new { message = "로그인 정보가 없습니다." });

        var units = await _userUnitService.GetByUserIdAsync(userId);

        return Ok(units);
    }
    
    [HttpGet("definitions")]
    public async Task<IActionResult> Definitions()
    {
        var definitions = await _userUnitService.GetDefinitionsAsync();

        return Ok(definitions);
    }
    
    [HttpPost("dev/grant")]
    public async Task<IActionResult> Grant([FromBody] GrantUnitCardsRequest request)
    {
        if (!_environment.IsDevelopment())
            return NotFound();

        string? userIdText = User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(userIdText, out int userId))
            return Unauthorized(new { message = "로그인 정보가 없습니다." });

        try
        {
            var unit = await _userUnitService.AddCardsAsync(
                userId,
                request.UnitDefinitionId,
                request.Amount);

            if (unit is null)
                return NotFound(new { message = "사용자를 찾을 수 없습니다." });

            return Ok(unit);
        }
        catch (ArgumentException)
        {
            return BadRequest(new { message = "등록되지 않은 유닛 종류입니다." });
        }
    }
}