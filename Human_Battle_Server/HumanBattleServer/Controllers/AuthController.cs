using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HumanBattleServer.Dtos;
using HumanBattleServer.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HumanBattleServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : Controller
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }
        
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            UserResponse? result = await _authService.RegisterAsync(request);

            if (result == null)
            {
                //409에러 헤더에 메세지 객체 Json으로 반환.
                return Conflict(new { message = "이미 사용중인 아이디입니다." });
            }
            
            //REST API 규격은 반환시, Location 해더에 새로 생성된 리소스의 URL를 포함해야합니다.
            //첫번째가 Location, 뒤에가 반환응답.
            return Created($"/api/users/{result.Id}", result);
        }
        
        [HttpPost("login")]  //Post /api/auth/login
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            LoginResponse? result = await _authService.LoginAsync(request);
            if (result is null)
            {
                return Unauthorized(new { message = "아이디 또는 비밀번호가 잘못되었습니다." });
            }
            return Ok(result);
        }

        [Authorize]  //인증된 사용자만 접근가능
        [HttpGet("me")]  //api/auth/me
        public async Task<IActionResult> Me()
        {
            //현재 로그인한 유저의 Id를 가져오기 - User : ClaimsPrincipal 로 Json Web Token(JWT)에서 Claims를 가져올 수 있음.
            string? userIdStr = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
            if (!int.TryParse(userIdStr, out int userId))
                return Unauthorized(new { message = "로그인 정보가 없습니다." });
            

            UserResponse? profile = await _authService.GetProfileAsync(userId);
            if (profile is null)
                return NotFound(new { message = "사용자를 찾을 수 없습니다." });

            return Ok(profile);
        }

    }
}