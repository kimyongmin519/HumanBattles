using HumanBattleServer.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;


namespace HumanBattleServer.Service;

public class TokenService
{
    private readonly IConfiguration _config; //환경설정 주입객체

    public TokenService(IConfiguration config)
    {
        _config = config;
    }

    // 토큰 생성서비스, 토큰과 만료일자를 함께 준다.
    public (string token, DateTime expiresAt) CreateToken(User user)
    {
        string? key = _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key is not configured.");
        string? issuer = _config["Jwt:Issuer"];
        string? audience = _config["Jwt:Audience"];
        int expiryMinutes = int.Parse(_config["Jwt:ExpiryMinutes"] ?? "120"); // 기본 만료시간 120분
        DateTime expiresAt = DateTime.UtcNow.AddMinutes(expiryMinutes);

        //토큰안에 담기는 주장(사실)들. 위조 불가능하게 서명할 것들
        Claim[]? claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),  //토큰의 주체 (소유) - JwtRegisteredClaimNames : 문자열대신쓰는 상수일뿐.
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username), //토큰의 소유자 이름
            new Claim("nickname", user.Nickname),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), //토큰의 고유아이디.
        };

        SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        SigningCredentials credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256); //서명 제작

        JwtSecurityToken jwt = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        string tokenString = new JwtSecurityTokenHandler().WriteToken(jwt);

        return (tokenString, expiresAt);
    }
}